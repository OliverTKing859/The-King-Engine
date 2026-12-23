using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;

namespace TKingEngine.Keeper;

/// <summary>
///     Syntax-based rewrite operations for the TKingEngine formatting hard rules
///     (TKE030–TKE044). Every operation works on Roslyn syntax structures only —
///     no text replacements, no regular expressions — and is deterministic, so
///     applying a fix twice never changes the code a second time (idempotence).
/// </summary>
/// <remarks>
///     Roslyn trivia model used throughout: the line break that follows a token lives in
///     that token's <i>trailing</i> trivia; the indentation of the next token lives in its
///     <i>leading</i> trivia; extra blank lines appear as leading <see cref="SyntaxKind.EndOfLineTrivia"/>
///     runs of the following token. All multi-token rewrites are collected and applied in a
///     single <see cref="SyntaxNode.ReplaceTokens"/> pass so token positions never go stale.
/// </remarks>
public static class TkeFormattingFixer
{
    // ════════════════════════════════════════════════════════════════════════════════
    // TKE030 — CLASS MEMBER ORDER
    // ════════════════════════════════════════════════════════════════════════════════

    /// <summary>Reorders the members of a type declaration into the documented hierarchy.</summary>
    /// <param name="node">A class or struct declaration.</param>
    /// <returns>The rewritten declaration, or the original node when no reordering is possible.</returns>
    public static SyntaxNode FixMemberOrder(SyntaxNode node)
    {
        SyntaxList<MemberDeclarationSyntax> members = node switch
        {
            ClassDeclarationSyntax classDeclaration => classDeclaration.Members,
            StructDeclarationSyntax structDeclaration => structDeclaration.Members,
            _ => default
        };

        if (members.Count == 0)
            return node;

        // ═══ Assign categories; uncategorized members (nested types, enums, records)
        // ═══ inherit the category of the preceding categorized member so they keep
        // ═══ their position relative to the surrounding members.
        List<(MemberDeclarationSyntax Member, int Category)> entries = [];
        int lastCategory = -1;

        foreach (MemberDeclarationSyntax member in members)
        {
            int category = CategorizeMember(member);
            if (category < 0)
                category = lastCategory < 0 ? 0 : lastCategory;
            else
                lastCategory = category;

            entries.Add((member, category));
        }

        List<MemberDeclarationSyntax> ordered = [.. entries.OrderBy(entry => entry.Category).Select(entry => entry.Member)];

        // ═══ Idempotence guard: an already ordered member list stays untouched.
        bool changed = false;

        for (int i = 0; i < members.Count; i++)
        {
            if (!ReferenceEquals(members[i], ordered[i]))
            {
                changed = true;
                break;
            }
        }

        if (!changed)
            return node;

        return node switch
        {
            ClassDeclarationSyntax classDeclaration => classDeclaration.WithMembers([.. ordered]),
            StructDeclarationSyntax structDeclaration => structDeclaration.WithMembers([.. ordered]),
            _ => node
        };
    }

    private static int CategorizeMember(MemberDeclarationSyntax member) => member switch
    {
        FieldDeclarationSyntax => 0,
        PropertyDeclarationSyntax or IndexerDeclarationSyntax => 1,
        EventFieldDeclarationSyntax or EventDeclarationSyntax => 2,
        ConstructorDeclarationSyntax => 3,
        MethodDeclarationSyntax method => IsPrivateMethod(method) ? 5 : 4,
        ConversionOperatorDeclarationSyntax or OperatorDeclarationSyntax => 4,
        _ => -1
    };

    private static bool IsPrivateMethod(MethodDeclarationSyntax method)
    {
        foreach (SyntaxToken modifier in method.Modifiers)
        {
            if (modifier.IsKind(SyntaxKind.PublicKeyword)
                || modifier.IsKind(SyntaxKind.ProtectedKeyword)
                || modifier.IsKind(SyntaxKind.InternalKeyword)
                || modifier.Text == "protected internal")
            {
                return false;
            }
        }

        return true;
    }

    // ════════════════════════════════════════════════════════════════════════════════
    // TKE031 — CLOSING PARENTHESIS
    // ════════════════════════════════════════════════════════════════════════════════

    /// <summary>
    ///     Moves a closing parenthesis onto its own line at the structural column of the
    ///     line that opens the list.
    /// </summary>
    public static SyntaxNode FixClosingParenthesis(SyntaxNode root, TextSpan span)
    {
        SyntaxToken closeParen = root.FindToken(span.Start);
        if (!closeParen.IsKind(SyntaxKind.CloseParenToken))
            return root;

        SyntaxNode? listParent = closeParen.Parent;

        if (listParent is not ArgumentListSyntax and not ParameterListSyntax)
            return root;

        SyntaxToken openParen = listParent switch
        {
            ArgumentListSyntax argumentList => argumentList.OpenParenToken,
            ParameterListSyntax parameterList => parameterList.OpenParenToken,
            _ => default
        };

        string text = root.SyntaxTree.ToString();
        int target = FirstNonWhitespaceColumn(text, openParen.SpanStart);
        string newline = GetNewline(text);

        List<(SyntaxToken Old, SyntaxToken New)> replacements = [];

        // ═══ The last item's line must end before the parenthesis.
        SyntaxToken lastToken = listParent switch
        {
            ArgumentListSyntax argumentList when argumentList.Arguments.Count > 0 =>
                argumentList.Arguments[^1].GetLastToken(),
            ParameterListSyntax parameterList when parameterList.Parameters.Count > 0 =>
                parameterList.Parameters[^1].GetLastToken(),
            _ => closeParen
        };

        if (lastToken.SpanStart != closeParen.SpanStart)
        {
            SyntaxTriviaList preserved = lastToken.TrailingTrivia
                .Where(trivia => !IsIgnorable(trivia))
                .ToSyntaxTriviaList();

            List<SyntaxTrivia> trailing = [.. preserved];
            trailing.Add(SyntaxFactory.EndOfLine(newline));

            replacements.Add((lastToken, lastToken.WithTrailingTrivia(MakeTriviaList(trailing))));
        }

        // ═══ The parenthesis stands on its own line at the structural column.
        SyntaxTriviaList keptLeading = closeParen.LeadingTrivia
            .Where(trivia => !IsIgnorable(trivia))
            .ToSyntaxTriviaList();

        List<SyntaxTrivia> newLeading = [.. keptLeading];

        if (newLeading.Count > 0)
            newLeading.Add(SyntaxFactory.EndOfLine(newline));

        if (target > 0)
            newLeading.Add(SyntaxFactory.Whitespace(new string(' ', target)));

        replacements.Add((closeParen, closeParen.WithLeadingTrivia(MakeTriviaList(newLeading))));

        return ReplaceTokens(root, replacements);
    }

    // ════════════════════════════════════════════════════════════════════════════════
    // TKE032 — PARAMETER ALIGNMENT
    // ════════════════════════════════════════════════════════════════════════════════

    /// <summary>Aligns the parameter names of a multi-line parameter list vertically.</summary>
    public static SyntaxNode FixParameterAlignment(SyntaxNode root, TextSpan span)
    {
        SyntaxToken identifierToken = root.FindToken(span.Start);
        ParameterSyntax parameter = identifierToken.Parent as ParameterSyntax;

        if (parameter is null || parameter.Parent is not ParameterListSyntax list)
            return root;

        if (list.Parent is LambdaExpressionSyntax or AnonymousMethodExpressionSyntax)
            return root;

        if (list.Parameters.Count < 2)
            return root;

        string text = root.SyntaxTree.ToString();

        // ═══ Every parameter must occupy a single line for a safe alignment.
        foreach (ParameterSyntax candidate in list.Parameters)
        {
            if (candidate.AttributeLists.Count > 0)
                return root;

            int typeEndLine = root.SyntaxTree.GetLineSpan(candidate.Type.GetLastToken().Span).EndLinePosition.Line;
            int identifierLine = root.SyntaxTree.GetLineSpan(candidate.Identifier.Span).StartLinePosition.Line;

            if (typeEndLine != identifierLine)
                return root;
        }

        int targetColumn = 0;

        foreach (ParameterSyntax candidate in list.Parameters)
            targetColumn = Math.Max(targetColumn, GetColumn(text, candidate.Type.GetLastToken().Span.End));

        targetColumn += 1;

        List<(SyntaxToken, SyntaxToken)> replacements = [];

        foreach (ParameterSyntax candidate in list.Parameters)
        {
            SyntaxToken identifier = candidate.Identifier;
            int prefixEndColumn = GetColumn(text, candidate.Type.GetLastToken().Span.End);
            int gap = targetColumn - prefixEndColumn;

            if (gap < 1)
                continue;

            if (identifier.LeadingTrivia.Any(trivia => !IsIgnorable(trivia)))
                continue;

            replacements.Add((identifier, identifier.WithLeadingTrivia(Whitespace(gap))));
        }

        return ReplaceTokens(root, replacements);
    }

    // ════════════════════════════════════════════════════════════════════════════════
    // TKE033 — FIELD ALIGNMENT
    // ════════════════════════════════════════════════════════════════════════════════

    /// <summary>Aligns the types and identifiers of a logical field declaration block.</summary>
    public static SyntaxNode FixFieldAlignment(SyntaxNode root, TextSpan span)
    {
        SyntaxToken identifierToken = root.FindToken(span.Start);
        VariableDeclaratorSyntax declarator = identifierToken.Parent as VariableDeclaratorSyntax;

        if (declarator?.Parent is not FieldDeclarationSyntax field)
            return root;

        List<FieldDeclarationSyntax> block = GetFieldBlock(field);
        string text = root.SyntaxTree.ToString();

        List<(SyntaxToken, SyntaxToken)> replacements = [];

        // ═══ Type column: pad the last modifier so all types start in one column.
        int targetModifierEnd = 0;

        foreach (FieldDeclarationSyntax candidate in block)
        {
            if (candidate.Modifiers.Count > 0)
                targetModifierEnd = Math.Max(targetModifierEnd, candidate.Modifiers[^1].Span.End);
        }

        // ═══ Per-field modifier padding delta relative to the current spacing.
        Dictionary<FieldDeclarationSyntax, int> modifierDeltas = [];

        if (targetModifierEnd > 0)
        {
            foreach (FieldDeclarationSyntax candidate in block)
            {
                if (candidate.Modifiers.Count == 0)
                    continue;

                SyntaxToken lastModifier = candidate.Modifiers[^1];

                if (lastModifier.TrailingTrivia.Any(trivia => !IsIgnorable(trivia)))
                {
                    modifierDeltas[candidate] = 0;
                    continue;
                }

                int desiredGap = targetModifierEnd - lastModifier.Span.End + 1;
                int currentGap = lastModifier.TrailingTrivia.ToString().Length;

                if (desiredGap < 1 || desiredGap == currentGap)
                {
                    modifierDeltas[candidate] = 0;
                    continue;
                }

                modifierDeltas[candidate] = desiredGap - currentGap;

                replacements.Add((lastModifier, lastModifier.WithTrailingTrivia(Whitespace(desiredGap))));
            }
        }

        // ═══ Identifier column: all identifiers of the block share one column.
        int targetIdentifierColumn = 0;

        foreach (FieldDeclarationSyntax candidate in block)
        {
            int fieldPad = modifierDeltas.GetValueOrDefault(candidate);
            int prefixEndColumn = GetEffectivePrefixEndColumn(text, candidate, fieldPad);

            foreach (VariableDeclaratorSyntax variable in candidate.Declaration.Variables)
            {
                targetIdentifierColumn = Math.Max(targetIdentifierColumn, prefixEndColumn + 1);
                prefixEndColumn = GetColumn(text, variable.Identifier.Span.End) + fieldPad;
            }
        }

        foreach (FieldDeclarationSyntax candidate in block)
        {
            int fieldPad = modifierDeltas.GetValueOrDefault(candidate);
            int prefixEndColumn = GetEffectivePrefixEndColumn(text, candidate, fieldPad);

            foreach (VariableDeclaratorSyntax variable in candidate.Declaration.Variables)
            {
                SyntaxToken identifier = variable.Identifier;
                int gap = targetIdentifierColumn - prefixEndColumn;

                if (gap >= 1 && !identifier.LeadingTrivia.Any(trivia => !IsIgnorable(trivia)))
                    replacements.Add((identifier, identifier.WithLeadingTrivia(Whitespace(gap))));

                prefixEndColumn = GetColumn(text, identifier.Span.End) + fieldPad;
            }
        }

        return ReplaceTokens(root, replacements);
    }

    private static int GetEffectivePrefixEndColumn(string text, FieldDeclarationSyntax field, int fieldPad)
    {
        VariableDeclarationSyntax declaration = field.Declaration;

        if (field.Modifiers.Count > 0 && declaration.Type.GetLastToken().Span.End - declaration.Type.SpanStart == declaration.Type.Span.Length)
        {
            // ═══ Type starts after the padded modifier column; width from the original text.
            int typeWidth = declaration.Type.Span.Length;
            int modifierEnd = field.Modifiers[^1].Span.End;
            int desiredTypeStart = modifierEnd + 1;
            return desiredTypeStart + typeWidth + fieldPad;
        }

        return GetColumn(text, declaration.Type.Span.End) + fieldPad;
    }

    // ════════════════════════════════════════════════════════════════════════════════
    // TKE034 — ASSIGNMENT ALIGNMENT
    // ════════════════════════════════════════════════════════════════════════════════

    /// <summary>Aligns the assignment operators of consecutive assignments in one block.</summary>
    public static SyntaxNode FixAssignmentAlignment(SyntaxNode root, TextSpan span)
    {
        SyntaxToken operatorToken = root.FindToken(span.Start);
        AssignmentExpressionSyntax assignment = operatorToken.Parent as AssignmentExpressionSyntax;

        if (assignment is null || operatorToken.Kind() != SyntaxKind.EqualsToken)
            return root;

        ConstructorDeclarationSyntax? constructor = assignment.Ancestors().OfType<ConstructorDeclarationSyntax>().FirstOrDefault();
        if (constructor?.Body is null)
            return root;

        List<AssignmentExpressionSyntax> block = GetAssignmentBlock(constructor, assignment);
        if (block.Count < 2)
            return root;

        string text = root.SyntaxTree.ToString();

        // ═══ Each assignment must be on a single line for a safe alignment.
        foreach (AssignmentExpressionSyntax candidate in block)
        {
            int leftEndLine = root.SyntaxTree.GetLineSpan(candidate.Left.GetLastToken().Span).EndLinePosition.Line;
            int operatorLine = root.SyntaxTree.GetLineSpan(candidate.OperatorToken.Span).StartLinePosition.Line;

            if (leftEndLine != operatorLine)
                return root;
        }

        List<(SyntaxToken, SyntaxToken)> replacements = [];

        // ═══ The "=" operators share one column.
        int targetEqualsColumn = 0;

        foreach (AssignmentExpressionSyntax candidate in block)
            targetEqualsColumn = Math.Max(targetEqualsColumn, GetColumn(text, candidate.Left.GetLastToken().Span.End));

        targetEqualsColumn += 1;

        foreach (AssignmentExpressionSyntax candidate in block)
        {
            SyntaxToken equalsToken = candidate.OperatorToken;
            int prefixEndColumn = GetColumn(text, candidate.Left.GetLastToken().Span.End);
            int gap = targetEqualsColumn - prefixEndColumn;

            if (gap >= 1 && !equalsToken.LeadingTrivia.Any(trivia => !IsIgnorable(trivia)))
            {
                SyntaxToken updated = equalsToken
                    .WithLeadingTrivia(Whitespace(gap))
                    .WithTrailingTrivia(SyntaxFactory.Space);

                replacements.Add((equalsToken, updated));
            }
        }

        // ═══ The first binary operator of the right-hand side shares one column.
        List<BinaryExpressionSyntax> binaries = [];

        foreach (AssignmentExpressionSyntax candidate in block)
        {
            if (candidate.Right is BinaryExpressionSyntax binary)
                binaries.Add(binary);
        }

        if (binaries.Count >= 2)
        {
            bool allSingleLine = binaries.All(binary =>
            {
                int leftStartLine = root.SyntaxTree.GetLineSpan(binary.Left.Span).StartLinePosition.Line;
                int leftEndLine = root.SyntaxTree.GetLineSpan(binary.Left.Span).EndLinePosition.Line;
                return leftStartLine == leftEndLine;
            });

            if (allSingleLine)
            {
                int targetBinaryColumn = 0;

                foreach (BinaryExpressionSyntax binary in binaries)
                    targetBinaryColumn = Math.Max(targetBinaryColumn, GetColumn(text, binary.Left.Span.End));

                targetBinaryColumn += 1;

                foreach (BinaryExpressionSyntax binary in binaries)
                {
                    SyntaxToken binaryOperator = binary.OperatorToken;
                    int prefixEndColumn = GetColumn(text, binary.Left.Span.End);
                    int gap = targetBinaryColumn - prefixEndColumn;

                    if (gap >= 1 && !binaryOperator.LeadingTrivia.Any(trivia => !IsIgnorable(trivia)))
                        replacements.Add((binaryOperator, binaryOperator.WithLeadingTrivia(Whitespace(gap))));
                }
            }
        }

        return ReplaceTokens(root, replacements);
    }

    // ════════════════════════════════════════════════════════════════════════════════
    // TKE035 — CONSECUTIVE BLANK LINES
    // ════════════════════════════════════════════════════════════════════════════════

    /// <summary>Collapses a run of consecutive blank lines into a single blank line.</summary>
    public static SyntaxNode FixCollapseBlankLines(SyntaxNode root, TextSpan span)
    {
        SyntaxToken token = root.FindToken(span.Start);
        SyntaxTriviaList leading = token.LeadingTrivia;

        bool hasRun = false;
        int run = 0;

        foreach (SyntaxTrivia trivia in leading)
        {
            if (trivia.IsKind(SyntaxKind.EndOfLineTrivia))
            {
                run++;
                hasRun |= run >= 2;
            }
            else
            {
                run = 0;
            }
        }

        if (!hasRun)
            return root;

        List<SyntaxTrivia> collapsed = [];
        run = 0;

        foreach (SyntaxTrivia trivia in leading)
        {
            if (trivia.IsKind(SyntaxKind.EndOfLineTrivia))
            {
                run++;
                if (run <= 1)
                    collapsed.Add(trivia);
            }
            else
            {
                run = 0;
                collapsed.Add(trivia);
            }
        }

        SyntaxToken updated = token.WithLeadingTrivia(MakeTriviaList(collapsed));
        return root.ReplaceToken(token, updated);
    }

    // ════════════════════════════════════════════════════════════════════════════════
    // TKE036 / TKE037 / TKE040 — BLANK LINE INSERTION
    // ════════════════════════════════════════════════════════════════════════════════

    /// <summary>Inserts a blank line before the token at the given span.</summary>
    public static SyntaxNode FixBlankLineBefore(SyntaxNode root, TextSpan span)
    {
        SyntaxToken token = root.FindToken(span.Start);
        string newline = GetNewline(root.SyntaxTree.ToString());

        // ═══ The line break that precedes the token lives in the previous token's
        // ═══ trailing trivia; adding one more break in front of this token's leading
        // ═══ trivia creates the blank line while the indentation stays untouched.
        List<SyntaxTrivia> newLeading = [SyntaxFactory.EndOfLine(newline)];
        newLeading.AddRange(token.LeadingTrivia);

        SyntaxToken updated = token.WithLeadingTrivia(MakeTriviaList(newLeading));
        return root.ReplaceToken(token, updated);
    }

    // ════════════════════════════════════════════════════════════════════════════════
    // TKE038 — ARGUMENT LIST INTEGRITY
    // ════════════════════════════════════════════════════════════════════════════════

    /// <summary>Removes the blank line that splits an argument list into pseudo-groups.</summary>
    public static SyntaxNode FixArgumentListBlanks(SyntaxNode root, TextSpan span)
    {
        SyntaxToken token = root.FindToken(span.Start);

        // ═══ Walk up to the enclosing argument.
        ArgumentSyntax? argument = null;
        SyntaxNode? current = token.Parent;

        while (current is not null)
        {
            if (current is ArgumentSyntax found)
            {
                argument = found;
                break;
            }

            current = current.Parent;
        }

        if (argument?.Parent is not ArgumentListSyntax list)
            return root;

        int index = list.Arguments.IndexOf(argument);
        if (index <= 0)
            return root;

        SyntaxToken separator = list.Arguments.GetSeparator(index - 1);
        SyntaxToken argumentFirst = argument.GetFirstToken();

        // ═══ The boundary between comma and argument carries the blank line: the first
        // ═══ line break sits in the comma's trailing trivia, the remaining breaks in
        // ═══ the argument's leading trivia. Exactly one break must remain.
        int separatorRun = CountLeadingEndOfLines(separator.TrailingTrivia);
        int argumentRun = CountLeadingEndOfLines(argumentFirst.LeadingTrivia);
        int total = separatorRun + argumentRun;

        if (total <= 1)
            return root;

        int dropFromArgument = Math.Min(argumentRun, total - 1);
        int dropFromSeparator = (total - 1) - dropFromArgument;

        List<(SyntaxToken, SyntaxToken)> replacements = [];

        if (dropFromArgument > 0)
        {
            SyntaxTriviaList reduced = argumentFirst.LeadingTrivia.Skip(dropFromArgument).ToSyntaxTriviaList();
            replacements.Add((argumentFirst, argumentFirst.WithLeadingTrivia(reduced)));
        }

        if (dropFromSeparator > 0 && separatorRun == separator.TrailingTrivia.Count)
        {
            SyntaxTriviaList reduced = separator.TrailingTrivia
                .Take(separator.TrailingTrivia.Count - dropFromSeparator)
                .ToSyntaxTriviaList();

            replacements.Add((separator, separator.WithTrailingTrivia(reduced)));
        }

        return ReplaceTokens(root, replacements);
    }

    // ════════════════════════════════════════════════════════════════════════════════
    // TKE039 / TKE041 — MULTILINE SPLITTING
    // ════════════════════════════════════════════════════════════════════════════════

    /// <summary>
    ///     Splits a single-line exception creation across multiple lines (the exception
    ///     rule applies from a single string argument).
    /// </summary>
    public static SyntaxNode FixExceptionMultiLine(SyntaxNode root, TextSpan span)
    {
        ObjectCreationExpressionSyntax? creation = root.FindNode(span) as ObjectCreationExpressionSyntax;

        if (creation?.ArgumentList is null || creation.ArgumentList.Arguments.Count == 0)
            return root;

        string text = root.SyntaxTree.ToString();
        int target = FirstNonWhitespaceColumn(text, creation.SpanStart);

        return SplitArguments(root, creation.ArgumentList, target);
    }

    /// <summary>
    ///     Splits an invocation, object creation or parameter list that carries three or
    ///     more items on a single line across multiple lines.
    /// </summary>
    public static SyntaxNode FixMultilineThreshold(SyntaxNode root, TextSpan span)
    {
        SyntaxNode node = root.FindNode(span);

        switch (node)
        {
            case InvocationExpressionSyntax invocation when invocation.ArgumentList is not null:
                return SplitArguments(
                    root,
                    invocation.ArgumentList,
                    FirstNonWhitespaceColumn(root.SyntaxTree.ToString(), invocation.SpanStart));

            case ObjectCreationExpressionSyntax creation when creation.ArgumentList is not null:
                return SplitArguments(
                    root,
                    creation.ArgumentList,
                    FirstNonWhitespaceColumn(root.SyntaxTree.ToString(), creation.SpanStart));

            case ParameterListSyntax parameterList:
                return SplitDeclarationParameters(root, parameterList);

            default:
                return root;
        }
    }

    private static SyntaxNode SplitDeclarationParameters(SyntaxNode root, ParameterListSyntax parameterList)
    {
        int target = FirstNonWhitespaceColumn(root.SyntaxTree.ToString(), parameterList.OpenParenToken.SpanStart);

        // ═══ A block-bodied declaration additionally moves its opening brace onto its
        // ═══ own line at the structural column.
        bool hasBlockBody = parameterList.Parent switch
        {
            MethodDeclarationSyntax method => method.Body is not null,
            ConstructorDeclarationSyntax constructor => constructor.Body is not null,
            LocalFunctionStatementSyntax local => local.Body is not null,
            _ => false
        };

        return SplitParameters(root, parameterList, target, keepParenthesisTrailing: hasBlockBody);
    }

    // ═══ Argument-list splitter used by TKE039 and TKE041.
    private static SyntaxNode SplitArguments(SyntaxNode root, ArgumentListSyntax argumentList, int target)
    {
        string newline = GetNewline(root.SyntaxTree.ToString());
        List<(SyntaxToken, SyntaxToken)> replacements = [];

        // ═══ Open parenthesis: the first argument starts on the next line.
        SyntaxTriviaList keptOpen = argumentList.OpenParenToken.TrailingTrivia
            .Where(trivia => !IsIgnorable(trivia))
            .ToSyntaxTriviaList();

        List<SyntaxTrivia> openTrivia = [.. keptOpen];
        openTrivia.Add(SyntaxFactory.EndOfLine(newline));

        replacements.Add((argumentList.OpenParenToken, argumentList.OpenParenToken.WithTrailingTrivia(MakeTriviaList(openTrivia))));

        SeparatedSyntaxList<ArgumentSyntax> arguments = argumentList.Arguments;

        for (int i = 0; i < arguments.Count; i++)
        {
            ArgumentSyntax argument = arguments[i];

            SyntaxToken first = argument.GetFirstToken();
            SyntaxTriviaList keptLeading = first.LeadingTrivia
                .Where(trivia => !IsIgnorable(trivia))
                .ToSyntaxTriviaList();

            List<SyntaxTrivia> leading = [Whitespace(target + 4)];
            leading.AddRange(keptLeading);

            if (keptLeading.Count > 0)
                leading.Add(SyntaxFactory.Space);

            replacements.Add((first, first.WithLeadingTrivia(MakeTriviaList(leading))));

            if (i == arguments.Count - 1)
            {
                SyntaxToken last = argument.GetLastToken();

                if (last.SpanStart != first.SpanStart)
                {
                    SyntaxTriviaList keptTrailing = last.TrailingTrivia
                        .Where(trivia => !IsIgnorable(trivia))
                        .ToSyntaxTriviaList();

                    List<SyntaxTrivia> trailing = [.. keptTrailing];
                    trailing.Add(SyntaxFactory.EndOfLine(newline));

                    replacements.Add((last, last.WithTrailingTrivia(MakeTriviaList(trailing))));
                }
            }

            if (i < arguments.Count - 1)
            {
                SyntaxToken separator = arguments.GetSeparator(i);
                SyntaxTriviaList keptSeparator = separator.TrailingTrivia
                    .Where(trivia => !IsIgnorable(trivia))
                    .ToSyntaxTriviaList();

                List<SyntaxTrivia> separatorTrivia = [.. keptSeparator];
                separatorTrivia.Add(SyntaxFactory.EndOfLine(newline));

                replacements.Add((separator, separator.WithTrailingTrivia(MakeTriviaList(separatorTrivia))));
            }
        }

        AddCloseParenthesisReplacement(replacements, argumentList.CloseParenToken, target);

        return ReplaceTokens(root, replacements);
    }

    // ═══ Parameter-list splitter used by TKE041 declarations.
    private static SyntaxNode SplitParameters(
        SyntaxNode root,
        ParameterListSyntax parameterList,
        int target,
        bool keepParenthesisTrailing)
    {
        string newline = GetNewline(root.SyntaxTree.ToString());
        List<(SyntaxToken, SyntaxToken)> replacements = [];

        replacements.Add((parameterList.OpenParenToken, parameterList.OpenParenToken.WithTrailingTrivia(
            MakeTriviaList([SyntaxFactory.EndOfLine(newline)]))));

        SeparatedSyntaxList<ParameterSyntax> parameters = parameterList.Parameters;

        for (int i = 0; i < parameters.Count; i++)
        {
            ParameterSyntax parameter = parameters[i];

            SyntaxToken first = parameter.GetFirstToken();
            SyntaxTriviaList keptLeading = first.LeadingTrivia
                .Where(trivia => !IsIgnorable(trivia))
                .ToSyntaxTriviaList();

            List<SyntaxTrivia> leading = [Whitespace(target + 4)];
            leading.AddRange(keptLeading);

            if (keptLeading.Count > 0)
                leading.Add(SyntaxFactory.Space);

            replacements.Add((first, first.WithLeadingTrivia(MakeTriviaList(leading))));

            if (i == parameters.Count - 1)
            {
                SyntaxToken last = parameter.GetLastToken();

                if (last.SpanStart != first.SpanStart)
                {
                    SyntaxTriviaList keptTrailing = last.TrailingTrivia
                        .Where(trivia => !IsIgnorable(trivia))
                        .ToSyntaxTriviaList();

                    List<SyntaxTrivia> trailing = [.. keptTrailing];
                    trailing.Add(SyntaxFactory.EndOfLine(newline));

                    replacements.Add((last, last.WithTrailingTrivia(MakeTriviaList(trailing))));
                }
            }

            if (i < parameters.Count - 1)
            {
                SyntaxToken separator = parameters.GetSeparator(i);

                replacements.Add((separator, separator.WithTrailingTrivia(
                    MakeTriviaList([SyntaxFactory.EndOfLine(newline)]))));
            }
        }

        // ═══ The closing parenthesis stands on its own line at the structural column.
        // ═══ For block-bodied declarations the line break in front of the opening
        // ═══ brace moves into the parenthesis' trailing trivia.
        SyntaxToken closeParen = parameterList.CloseParenToken;
        SyntaxToken updatedCloseParen = closeParen.WithLeadingTrivia(LeadingFor(target));

        if (keepParenthesisTrailing)
        {
            SyntaxTriviaList keptTrailing = closeParen.TrailingTrivia
                .Where(trivia => !IsIgnorable(trivia))
                .ToSyntaxTriviaList();

            List<SyntaxTrivia> trailing = [.. keptTrailing];
            trailing.Add(SyntaxFactory.EndOfLine(newline));

            updatedCloseParen = updatedCloseParen.WithTrailingTrivia(MakeTriviaList(trailing));
        }

        replacements.Add((closeParen, updatedCloseParen));

        // ═══ The opening brace of a block body stands on its own line at the target column.
        if (keepParenthesisTrailing && parameterList.Parent is MethodDeclarationSyntax or ConstructorDeclarationSyntax or LocalFunctionStatementSyntax)
        {
            SyntaxNode declaration = parameterList.Parent;
            SyntaxToken? openBrace = declaration switch
            {
                MethodDeclarationSyntax method => method.Body?.OpenBraceToken,
                ConstructorDeclarationSyntax constructor => constructor.Body?.OpenBraceToken,
                LocalFunctionStatementSyntax local => local.Body?.OpenBraceToken,
                _ => null
            };

            if (openBrace is SyntaxToken brace)
                replacements.Add((brace, brace.WithLeadingTrivia(Whitespace(target))));
        }

        return ReplaceTokens(root, replacements);
    }

    private static void AddCloseParenthesisReplacement(
        List<(SyntaxToken, SyntaxToken)> replacements,
        SyntaxToken closeParen,
        int target)
    {
        // ═══ The parenthesis stands on its own line at the structural column; its
        // ═══ trailing trivia (for example the semicolon) stays untouched.
        replacements.Add((closeParen, closeParen.WithLeadingTrivia(LeadingFor(target))));
    }

    private static SyntaxTrivia LeadingFor(int column)
        => column > 0 ? Whitespace(column) : default;

    // ════════════════════════════════════════════════════════════════════════════════
    // TKE042 — COMMA SPACING
    // ════════════════════════════════════════════════════════════════════════════════

    /// <summary>Normalizes the whitespace around the comma at the given span.</summary>
    public static SyntaxNode FixCommaSpacing(SyntaxNode root, TextSpan span)
    {
        SyntaxToken comma = root.FindToken(span.Start);
        if (!comma.IsKind(SyntaxKind.CommaToken))
            return root;

        SyntaxToken[] tokens = [.. root.DescendantTokens()];
        int index = Array.FindIndex(tokens, token => token.SpanStart == comma.SpanStart);

        if (index <= 0)
            return root;

        SyntaxToken previous = tokens[index - 1];
        SyntaxToken next = index + 1 < tokens.Length ? tokens[index + 1] : default;

        List<(SyntaxToken, SyntaxToken)> replacements = [];
        bool changed = false;

        // ═══ Remove spaces before the comma when no line break is involved.
        string before = previous.TrailingTrivia.ToString() + comma.LeadingTrivia.ToString();

        bool fixBefore = before.Length > 0
            && !before.Contains('\n')
            && (before[^1] == ' ' || before[^1] == '\t');

        SyntaxToken currentComma = comma;

        if (fixBefore)
        {
            SyntaxTriviaList keptBefore = comma.LeadingTrivia
                .Where(trivia => !IsIgnorable(trivia))
                .ToSyntaxTriviaList();

            replacements.Add((previous, previous.WithTrailingTrivia((SyntaxTriviaList)default)));
            currentComma = currentComma.WithLeadingTrivia(keptBefore);
            changed = true;
        }

        // ═══ Exactly one space after the comma on the same line.
        if (!next.IsKind(SyntaxKind.None))
        {
            string after = currentComma.TrailingTrivia.ToString() + next.LeadingTrivia.ToString();
            bool needsSingleSpace = after.Length == 0 || (after.Trim().Length == 0 && after != " ");

            if (needsSingleSpace && next.Text is not (")" or "]" or "}" or ">"))
            {
                if (!next.LeadingTrivia.Any(trivia => !IsIgnorable(trivia)))
                {
                    replacements.Add((next, next.WithLeadingTrivia((SyntaxTriviaList)default)));
                    currentComma = currentComma.WithTrailingTrivia(SyntaxFactory.Space);
                    changed = true;
                }
            }
        }

        if (changed)
            replacements.Add((comma, currentComma));

        return ReplaceTokens(root, replacements);
    }

    // ════════════════════════════════════════════════════════════════════════════════
    // TKE043 — SENTENCE SPACING
    // ════════════════════════════════════════════════════════════════════════════════

    /// <summary>Inserts the missing space behind a sentence period inside a comment.</summary>
    public static SyntaxNode FixCommentSpacing(SyntaxNode root, TextSpan span)
    {
        SyntaxToken token = root.FindToken(span.Start);

        (SyntaxTriviaList triviaList, int triviaIndex, int relativePosition)? target =
            FindTriviaContaining(token, span.Start);

        if (target is null)
            return root;

        SyntaxTriviaList triviaList = target.Value.Item1;
        int triviaIndex = target.Value.Item2;
        int relativePosition = target.Value.Item3;
        SyntaxTrivia trivia = triviaList[triviaIndex];
        string commentText = trivia.ToString();

        if (relativePosition + 1 >= commentText.Length)
            return root;

        string newText = commentText.Insert(relativePosition + 1, " ");
        SyntaxTriviaList parsed = SyntaxFactory.ParseLeadingTrivia(newText);

        if (parsed.Count != 1)
            return root;

        List<SyntaxTrivia> replaced = [];

        for (int i = 0; i < triviaList.Count; i++)
            replaced.Add(i == triviaIndex ? parsed[0] : triviaList[i]);

        SyntaxToken updated = triviaList == token.LeadingTrivia
            ? token.WithLeadingTrivia(MakeTriviaList(replaced))
            : token.WithTrailingTrivia(MakeTriviaList(replaced));

        return root.ReplaceToken(token, updated);
    }

    private static (SyntaxTriviaList, int, int)? FindTriviaContaining(SyntaxToken token, int position)
    {
        SyntaxTriviaList leading = token.LeadingTrivia;

        for (int i = 0; i < leading.Count; i++)
        {
            if (position >= leading[i].SpanStart && position < leading[i].SpanStart + leading[i].FullSpan.Length)
                return (leading, i, position - leading[i].SpanStart);
        }

        SyntaxTriviaList trailing = token.TrailingTrivia;

        for (int i = 0; i < trailing.Count; i++)
        {
            if (position >= trailing[i].SpanStart && position < trailing[i].SpanStart + trailing[i].FullSpan.Length)
                return (trailing, i, position - trailing[i].SpanStart);
        }

        return null;
    }

    // ════════════════════════════════════════════════════════════════════════════════
    // TKE044 — STATEMENT INDENTATION
    // ════════════════════════════════════════════════════════════════════════════════

    /// <summary>Reindents the first token of a statement to the expected column.</summary>
    public static SyntaxNode FixIndentation(SyntaxNode root, TextSpan span, int expectedColumn)
    {
        SyntaxToken token = root.FindToken(span.Start);
        SyntaxTriviaList leading = token.LeadingTrivia;

        if (leading.Any(trivia => trivia.IsDirective))
            return root;

        // ═══ The indentation lives in the leading trivia; a comment block above the
        // ═══ statement stays untouched, everything behind the last line break is
        // ═══ replaced by the expected column.
        int lastLineBreak = -1;

        for (int i = 0; i < leading.Count; i++)
        {
            if (leading[i].IsKind(SyntaxKind.EndOfLineTrivia))
                lastLineBreak = i;
        }

        List<SyntaxTrivia> newTrivia = [];

        if (lastLineBreak >= 0)
            newTrivia.AddRange(leading.Take(lastLineBreak + 1));

        newTrivia.AddRange(leading.Skip(lastLineBreak + 1).Where(trivia => !IsIgnorable(trivia)));

        if (expectedColumn > 0)
            newTrivia.Add(Whitespace(expectedColumn));

        if (newTrivia.Count == leading.Count && SequenceEqual(newTrivia, leading))
            return root;

        SyntaxToken updated = token.WithLeadingTrivia(MakeTriviaList(newTrivia));
        return root.ReplaceToken(token, updated);
    }

    private static bool SequenceEqual(List<SyntaxTrivia> left, SyntaxTriviaList right)
    {
        if (left.Count != right.Count)
            return false;

        for (int i = 0; i < left.Count; i++)
        {
            if (!left[i].Equals(right[i]))
                return false;
        }

        return true;
    }

    // ════════════════════════════════════════════════════════════════════════════════
    // SHARED HELPERS
    // ════════════════════════════════════════════════════════════════════════════════

    private static List<FieldDeclarationSyntax> GetFieldBlock(FieldDeclarationSyntax field)
    {
        SyntaxList<MemberDeclarationSyntax> siblings = field.Parent switch
        {
            ClassDeclarationSyntax classDeclaration => classDeclaration.Members,
            StructDeclarationSyntax structDeclaration => structDeclaration.Members,
            _ => default
        };

        int index = siblings.IndexOf(field);
        if (index < 0)
            return [field];

        int blockStart = index;
        int blockEnd = index;

        for (int i = index; i > 0 && siblings[i - 1] is FieldDeclarationSyntax previous; i--)
        {
            if (HasBlankLineBetween(previous, (FieldDeclarationSyntax)siblings[i]))
                break;

            blockStart = i - 1;
        }

        for (int i = index; i < siblings.Count - 1 && siblings[i + 1] is FieldDeclarationSyntax next; i++)
        {
            if (HasBlankLineBetween((FieldDeclarationSyntax)siblings[i], next))
                break;

            blockEnd = i + 1;
        }

        List<FieldDeclarationSyntax> block = [];

        for (int i = blockStart; i <= blockEnd; i++)
            block.Add((FieldDeclarationSyntax)siblings[i]);

        return block;
    }

    private static List<AssignmentExpressionSyntax> GetAssignmentBlock(
        ConstructorDeclarationSyntax constructor,
        AssignmentExpressionSyntax reference)
    {
        List<AssignmentExpressionSyntax> current = [];

        if (constructor.Body is null)
            return [];

        foreach (StatementSyntax statement in constructor.Body.Statements)
        {
            bool isAssignment = statement is ExpressionStatementSyntax expressionStatement
                && expressionStatement.Expression is AssignmentExpressionSyntax assignment
                && assignment.IsKind(SyntaxKind.SimpleAssignmentExpression);

            if (isAssignment)
            {
                AssignmentExpressionSyntax assignmentExpression = (AssignmentExpressionSyntax)((ExpressionStatementSyntax)statement).Expression;

                if (current.Count > 0 && HasBlankLineBetween(current[^1], assignmentExpression))
                {
                    if (current.Contains(reference))
                        return current;

                    current = [];
                }

                current.Add(assignmentExpression);
            }
            else if (current.Count > 0)
            {
                if (current.Contains(reference))
                    return current;

                current = [];
            }
        }

        return current.Contains(reference) ? current : [];
    }

    private static bool HasBlankLineBetween(SyntaxNode previous, SyntaxNode next)
    {
        int previousEndLine = previous.SyntaxTree.GetLineSpan(previous.Span).EndLinePosition.Line;
        int nextStartLine = next.SyntaxTree.GetLineSpan(next.Span).StartLinePosition.Line;
        return nextStartLine - previousEndLine >= 2;
    }

    // ═══ Applies all token replacements of one fix in a single rewriter pass so
    // ═══ positions never go stale between replacements.
    private static SyntaxNode ReplaceTokens(SyntaxNode root, List<(SyntaxToken Old, SyntaxToken New)> replacements)
    {
        if (replacements.Count == 0)
            return root;

        TokenReplacer replacer = new();

        foreach ((SyntaxToken oldToken, SyntaxToken newToken) in replacements)
            replacer.Map[oldToken.SpanStart] = newToken;

        return replacer.Visit(root);
    }

    private sealed class TokenReplacer : CSharpSyntaxRewriter
    {
        public Dictionary<int, SyntaxToken> Map { get; } = [];

        public override SyntaxToken VisitToken(SyntaxToken token)
            => Map.TryGetValue(token.SpanStart, out SyntaxToken replacement)
                ? replacement
                : base.VisitToken(token);
    }

    // ═══ Trivia that carries no layout information for the fixes.
    private static bool IsIgnorable(SyntaxTrivia trivia)
        => trivia.IsDirective
            || trivia.IsKind(SyntaxKind.DisabledTextTrivia)
            || trivia.IsKind(SyntaxKind.WhitespaceTrivia);

    private static SyntaxTrivia Whitespace(int count)
        => count > 0 ? SyntaxFactory.Whitespace(new string(' ', count)) : default;

    private static SyntaxTriviaList MakeTriviaList(List<SyntaxTrivia> trivia)
    {
        SyntaxTriviaList list = default;

        foreach (SyntaxTrivia item in trivia)
            list = list.Add(item);

        return list;
    }

    private static int CountLeadingEndOfLines(SyntaxTriviaList trivia)
    {
        int count = 0;

        foreach (SyntaxTrivia item in trivia)
        {
            if (!item.IsKind(SyntaxKind.EndOfLineTrivia))
                break;

            count++;
        }

        return count;
    }

    private static string GetNewline(string text)
        => text.Contains("\r\n", StringComparison.Ordinal) ? "\r\n" : "\n";

    private static int GetLineStart(string text, int position)
    {
        if (position <= 0)
            return 0;

        int lineBreak = text.LastIndexOf('\n', position - 1);
        return lineBreak + 1;
    }

    private static int GetColumn(string text, int position) => position - GetLineStart(text, position);

    private static int FirstNonWhitespaceColumn(string text, int position)
    {
        int lineStart = GetLineStart(text, position);
        int index = lineStart;

        while (index < position && char.IsWhiteSpace(text[index]))
            index++;

        return index - lineStart;
    }
}