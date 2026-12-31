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

    /// <summary>
    ///     Reorders the members of the type declaration that contains the diagnostic
    ///     span. The result is grafted back into the root so callers always receive a
    ///     full syntax tree (returning the type node alone would drop usings, namespace
    ///     and everything around the type).
    /// </summary>
    /// <param name="root">The syntax tree root.</param>
    /// <param name="span">The diagnostic span; it lands on the offending member.</param>
    /// <returns>The rewritten root, or the original root when no reordering is possible.</returns>
    public static SyntaxNode FixMemberOrder(SyntaxNode root, TextSpan span)
    {
        SyntaxNode found = root.FindNode(span);

        SyntaxNode? typeDeclaration = found switch
        {
            ClassDeclarationSyntax or StructDeclarationSyntax => found,
            _ => (SyntaxNode?)found.FirstAncestorOrSelf<ClassDeclarationSyntax>()
                ?? found.FirstAncestorOrSelf<StructDeclarationSyntax>()
        };

        if (typeDeclaration is null)
            return root;

        SyntaxList<MemberDeclarationSyntax> members = typeDeclaration switch
        {
            ClassDeclarationSyntax classDeclaration => classDeclaration.Members,
            StructDeclarationSyntax structDeclaration => structDeclaration.Members,
            _ => default
        };

        if (members.Count == 0)
            return root;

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
            return root;

        SyntaxNode updated = typeDeclaration switch
        {
            ClassDeclarationSyntax classDeclaration => classDeclaration.WithMembers([.. ordered]),
            StructDeclarationSyntax structDeclaration => structDeclaration.WithMembers([.. ordered]),
            _ => typeDeclaration
        };

        return root.ReplaceNode(typeDeclaration, updated);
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
        int structuralColumn = FirstNonWhitespaceColumn(text, openParen.SpanStart);

        // ═══ The parenthesis target mirrors the analyzer: the first item's column when
        // ═══ the first item occupies its own line (the common multiline list); otherwise
        // ═══ the structural column of the line that opens the list.
        SyntaxToken firstItemToken = listParent switch
        {
            ArgumentListSyntax argumentList when argumentList.Arguments.Count > 0 =>
                argumentList.Arguments[0].GetFirstToken(),
            ParameterListSyntax parameterList when parameterList.Parameters.Count > 0 =>
                parameterList.Parameters[0].GetFirstToken(),
            _ => openParen
        };

        int target = IsPositionOnOwnLine(text, firstItemToken.SpanStart)
            ? GetColumn(text, firstItemToken.SpanStart)
            : structuralColumn;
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
                .Where(trivia => IsLayoutTrivia(trivia))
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

        // ═══ Parameters that share a line cannot be aligned safely: every padding
        // ═══ insertion shifts the following parameters to the right and inflates the
        // ═══ target column without bound (runaway). Such lists need manual splitting.
        for (int i = 1; i < list.Parameters.Count; i++)
        {
            int previousLine = root.SyntaxTree.GetLineSpan(list.Parameters[i - 1].Identifier.Span).StartLinePosition.Line;
            int currentLine = root.SyntaxTree.GetLineSpan(list.Parameters[i].Identifier.Span).StartLinePosition.Line;

            if (previousLine == currentLine)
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
            SyntaxToken typeLast = candidate.Type.GetLastToken();
            int prefixEndColumn = GetColumn(text, typeLast.Span.End);
            int gap = targetColumn - prefixEndColumn;

            if (gap < 1)
                continue;

            // ═══ Same-line trivia lives in the previous token's trailing trivia; the
            // ═══ identifier's own leading trivia must stay empty.
            if (typeLast.TrailingTrivia.Any(trivia => !IsIgnorable(trivia)))
                continue;

            if (identifier.LeadingTrivia.Any(trivia => !IsIgnorable(trivia)))
                continue;

            replacements.Add((typeLast, typeLast.WithTrailingTrivia(Whitespace(gap))));
            replacements.Add((identifier, identifier.WithLeadingTrivia((SyntaxTriviaList)default)));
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

        // ═══ Tree shape: FieldDeclaration → VariableDeclaration → VariableDeclarator.
        VariableDeclarationSyntax? declaration = declarator?.Parent as VariableDeclarationSyntax;

        if (declaration?.Parent is not FieldDeclarationSyntax field)
            return root;

        List<FieldDeclarationSyntax> block = GetFieldBlock(field);
        string text = root.SyntaxTree.ToString();
        SyntaxTree tree = root.SyntaxTree;

        List<(SyntaxToken, SyntaxToken)> replacements = [];

        // ═══ Type column: pad the last modifier so all types start in one column.
        // ═══ All measurements are columns within the line, never absolute positions.
        int targetModifierEndColumn = 0;

        foreach (FieldDeclarationSyntax candidate in block)
        {
            if (candidate.Modifiers.Count > 0)
                targetModifierEndColumn = Math.Max(targetModifierEndColumn, GetColumn(text, candidate.Modifiers[^1].Span.End));
        }

        // ═══ Per-field modifier padding delta relative to the current spacing.
        Dictionary<FieldDeclarationSyntax, int> modifierDeltas = [];

        if (targetModifierEndColumn > 0)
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

                int lastModifierEndColumn = GetColumn(text, lastModifier.Span.End);
                int desiredGap = targetModifierEndColumn + 1 - lastModifierEndColumn;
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
            int prefixEndColumn = GetEffectivePrefixEndColumn(
                text,
                tree,
                candidate,
                targetModifierEndColumn,
                fieldPad
                );

            foreach (VariableDeclaratorSyntax variable in candidate.Declaration.Variables)
            {
                targetIdentifierColumn = Math.Max(targetIdentifierColumn, prefixEndColumn + 1);
                prefixEndColumn = GetColumn(text, variable.Identifier.Span.End) + fieldPad;
            }
        }

        foreach (FieldDeclarationSyntax candidate in block)
        {
            int fieldPad = modifierDeltas.GetValueOrDefault(candidate);
            int prefixEndColumn = GetEffectivePrefixEndColumn(
                text,
                tree,
                candidate,
                targetModifierEndColumn,
                fieldPad
                );
            SeparatedSyntaxList<VariableDeclaratorSyntax> variables = candidate.Declaration.Variables;

            for (int v = 0; v < variables.Count; v++)
            {
                VariableDeclaratorSyntax variable = variables[v];
                SyntaxToken identifier = variable.Identifier;
                int gap = targetIdentifierColumn - prefixEndColumn;

                if (gap >= 1)
                {
                    // ═══ The spacing lives in the preceding token's trailing trivia
                    // ═══ (type or separating comma), not in the identifier's leading.
                    SyntaxToken preceding = v == 0
                        ? candidate.Declaration.Type.GetLastToken()
                        : variables.GetSeparator(v - 1);

                    if (!preceding.TrailingTrivia.Any(trivia => !IsIgnorable(trivia))
                        && !identifier.LeadingTrivia.Any(trivia => !IsIgnorable(trivia)))
                    {
                        replacements.Add((preceding, preceding.WithTrailingTrivia(Whitespace(gap))));
                        replacements.Add((identifier, identifier.WithLeadingTrivia((SyntaxTriviaList)default)));
                    }
                }

                prefixEndColumn = GetColumn(text, identifier.Span.End) + fieldPad;
            }
        }

        return ReplaceTokens(root, replacements);
    }

    // ════════════════════════════════════════════════════════════════════════════════
    // TKE034 — ASSIGNMENT ALIGNMENT
    // ════════════════════════════════════════════════════════════════════════════════

    /// <summary>Aligns the assignment operators of consecutive assignments in one block.</summary>
    public static SyntaxNode FixAssignmentAlignment(SyntaxNode root, TextSpan span)
    {
        SyntaxToken operatorToken = root.FindToken(span.Start);

        // ═══ The diagnostic lands either on the "=" token or on the first binary
        // ═══ operator ("??") of the right-hand side; both lead to the same block fix.
        AssignmentExpressionSyntax? assignment = operatorToken.Parent switch
        {
            AssignmentExpressionSyntax direct => direct,
            BinaryExpressionSyntax binary when binary.Parent is AssignmentExpressionSyntax owner => owner,
            _ => null
        };

        if (assignment is null)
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

        // ═══ Assignments that share a line cannot be aligned safely: every padding
        // ═══ insertion shifts the following assignments to the right and inflates the
        // ═══ target column without bound (runaway). Such lines need manual splitting.
        for (int i = 1; i < block.Count; i++)
        {
            int previousLine = root.SyntaxTree.GetLineSpan(block[i - 1].Left.GetLastToken().Span).EndLinePosition.Line;
            int currentLine = root.SyntaxTree.GetLineSpan(block[i].Left.GetFirstToken().Span).StartLinePosition.Line;

            if (previousLine == currentLine)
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
            SyntaxToken leftLast = candidate.Left.GetLastToken();
            int prefixEndColumn = GetColumn(text, leftLast.Span.End);
            int gap = targetEqualsColumn - prefixEndColumn;

            if (gap < 1)
                continue;

            // ═══ The spacing before "=" lives in the left operand's trailing trivia.
            if (equalsToken.LeadingTrivia.Any(trivia => !IsIgnorable(trivia)))
                continue;

            if (leftLast.TrailingTrivia.Any(trivia => !IsIgnorable(trivia)))
                continue;

            replacements.Add((leftLast, leftLast.WithTrailingTrivia(Whitespace(gap))));
            replacements.Add((equalsToken, equalsToken
                .WithLeadingTrivia((SyntaxTriviaList)default)
                .WithTrailingTrivia(SyntaxFactory.Space))
            );
        }

        // ═══ The first binary operator of the right-hand side shares one column.
        // ═══ An operator that wraps onto a later line leaves the alignment group
        // ═══ (trailing-space alignment cannot move it).
        List<BinaryExpressionSyntax> binaries = [];

        foreach (AssignmentExpressionSyntax candidate in block)
        {
            if (candidate.Right is not BinaryExpressionSyntax binary)
                continue;

            int operatorLine = root.SyntaxTree.GetLineSpan(binary.OperatorToken.Span).StartLinePosition.Line;
            int equalsLine = root.SyntaxTree.GetLineSpan(candidate.OperatorToken.Span).StartLinePosition.Line;

            if (operatorLine == equalsLine)
                binaries.Add(binary);
        }

        if (binaries.Count >= 2)
        {
            bool allSingleLine = binaries.All(binary =>
            {
                    int leftStartLine = root.SyntaxTree.GetLineSpan(binary.Left.Span).StartLinePosition.Line;
                    int leftEndLine = root.SyntaxTree.GetLineSpan(binary.Left.Span).EndLinePosition.Line;

                    return leftStartLine == leftEndLine;
            }
            );

            if (allSingleLine)
            {
                int targetBinaryColumn = 0;

                foreach (BinaryExpressionSyntax binary in binaries)
                    targetBinaryColumn = Math.Max(targetBinaryColumn, GetColumn(text, binary.Left.Span.End));

                targetBinaryColumn += 1;

                foreach (BinaryExpressionSyntax binary in binaries)
                {
                    SyntaxToken binaryOperator = binary.OperatorToken;
                    SyntaxToken binaryLeftLast = binary.Left.GetLastToken();
                    int prefixEndColumn = GetColumn(text, binaryLeftLast.Span.End);
                    int gap = targetBinaryColumn - prefixEndColumn;

                    if (gap < 1)
                        continue;

                    // ═══ The spacing before the binary operator lives in the left
                    // ═══ operand's trailing trivia.
                    if (binaryOperator.LeadingTrivia.Any(trivia => !IsIgnorable(trivia)))
                        continue;

                    if (binaryLeftLast.TrailingTrivia.Any(trivia => !IsIgnorable(trivia)))
                        continue;

                    replacements.Add((binaryLeftLast, binaryLeftLast.WithTrailingTrivia(Whitespace(gap))));
                    replacements.Add((binaryOperator, binaryOperator.WithLeadingTrivia((SyntaxTriviaList)default)));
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

        // ═══ Mirror the analyzer boundary: a blank line directly after an argument
        // ═══ that ends in a closed block (`)`, `}`, `]`) is intentional and stays.
        SyntaxToken previousLast = list.Arguments[index - 1].GetLastToken();

        if (previousLast.IsKind(SyntaxKind.CloseParenToken)
            || previousLast.IsKind(SyntaxKind.CloseBraceToken)
            || previousLast.IsKind(SyntaxKind.CloseBracketToken))
        {
            return root;
        }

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
        SyntaxNode? found = root.FindNode(span);

        // ═══ An argument or collection-element wrapper shares the creation's span;
        // ═══ unwrap to the expression.
        found = found switch
        {
            ArgumentSyntax argument => argument.Expression,
            ExpressionElementSyntax element => element.Expression,
            _ => found
        };

        ObjectCreationExpressionSyntax? creation = found as ObjectCreationExpressionSyntax;

        if (creation?.ArgumentList is null || creation.ArgumentList.Arguments.Count == 0)
            return root;

        string text = root.SyntaxTree.ToString();
        int target = FirstNonWhitespaceColumn(text, creation.SpanStart);

        return SplitArguments(
            root,
            creation.ArgumentList,
            target
            );
    }

    /// <summary>
    ///     Splits an invocation, object creation or parameter list that carries three or
    ///     more items on a single line across multiple lines.
    /// </summary>
    public static SyntaxNode FixMultilineThreshold(SyntaxNode root, TextSpan span)
    {
        SyntaxNode node = root.FindNode(span);

        // ═══ An argument wrapper or a collection-expression element shares the
        // ═══ expression's span; unwrap to the expression itself.
        node = node switch
        {
            ArgumentSyntax argument => argument.Expression,
            ExpressionElementSyntax element => element.Expression,
            _ => node
        };

        switch (node)
        {
            case InvocationExpressionSyntax invocation when invocation.ArgumentList is not null:
                return SplitArguments(
                    root,
                    invocation.ArgumentList,
                    FirstNonWhitespaceColumn(root.SyntaxTree.ToString(), invocation.SpanStart)
                    );

            case ObjectCreationExpressionSyntax creation when creation.ArgumentList is not null:
                return SplitArguments(
                    root,
                    creation.ArgumentList,
                    FirstNonWhitespaceColumn(root.SyntaxTree.ToString(), creation.SpanStart)
                    );

            case ParameterListSyntax parameterList:
                return SplitDeclarationParameters(root, parameterList);

            default:
                return root;
        }
    }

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

    // ════════════════════════════════════════════════════════════════════════════════
    // TKE044 — STATEMENT INDENTATION
    // ════════════════════════════════════════════════════════════════════════════════

    /// <summary>Reindents the first token of a statement to the expected column.</summary>
    public static SyntaxNode FixIndentation(
        SyntaxNode root,
        TextSpan   span,
        int        expectedColumn
        )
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

        // ═══ Phase 9: a statement glued to the preceding token (for example the
        // ═══ return inside "if (x)return y;") moves onto its own line.
        string text = root.SyntaxTree.ToString();
        int lineStart = GetLineStart(text, token.SpanStart);
        bool sameLine = !string.IsNullOrWhiteSpace(text.Substring(lineStart, token.SpanStart - lineStart));

        List<SyntaxTrivia> newTrivia = [];

        if (lastLineBreak >= 0)
            newTrivia.AddRange(leading.Take(lastLineBreak + 1));
        else if (sameLine)
                newTrivia.Add(SyntaxFactory.EndOfLine(GetNewline(text)));

        newTrivia.AddRange(leading.Skip(lastLineBreak + 1).Where(trivia => !IsIgnorable(trivia)));

        if (expectedColumn > 0)
            newTrivia.Add(Whitespace(expectedColumn));

        bool changed = !(newTrivia.Count == leading.Count && SequenceEqual(newTrivia, leading));

        if (!changed)
            return root;

        List<(SyntaxToken, SyntaxToken)> replacements = [];

        // ═══ When the statement moves onto its own line, the preceding token must not
        // ═══ keep trailing whitespace (for example the space in "if (x) return;").
        if (sameLine && lastLineBreak < 0)
        {
            SyntaxToken[] tokens = [.. root.DescendantTokens()];
            int tokenIndex = Array.FindIndex(tokens, candidate => candidate.SpanStart == token.SpanStart);

            if (tokenIndex > 0)
            {
                SyntaxToken previous = tokens[tokenIndex - 1];
                SyntaxTriviaList cleaned = StripTrailingWhitespace(previous.TrailingTrivia);

                if (cleaned.Count != previous.TrailingTrivia.Count)
                    replacements.Add((previous, previous.WithTrailingTrivia(cleaned)));
            }
        }

        replacements.Add((token, token.WithLeadingTrivia(MakeTriviaList(newTrivia))));

        return ReplaceTokens(root, replacements);
    }

    // ════════════════════════════════════════════════════════════════════════════════
    // TKE045 — BLOCK BRACES
    // ════════════════════════════════════════════════════════════════════════════════

    /// <summary>
    ///     Moves a block brace onto its own line at the owning construct's column.
    /// </summary>
    public static SyntaxNode FixBlockBraces(SyntaxNode root, TextSpan span)
    {
        SyntaxToken brace = root.FindToken(span.Start);

        if (!brace.IsKind(SyntaxKind.OpenBraceToken) && !brace.IsKind(SyntaxKind.CloseBraceToken))
            return root;

        if (brace.Parent is not BlockSyntax block)
            return root;

        int? ownerColumn = CodeArchitectureAnalyzer.GetBraceOwnerColumn(block);
        if (ownerColumn is null)
            return root;

        string text = root.SyntaxTree.ToString();
        int lineStart = GetLineStart(text, brace.SpanStart);
        bool onOwnLine = string.IsNullOrWhiteSpace(text.Substring(lineStart, brace.SpanStart - lineStart));
        int braceColumn = GetColumn(text, brace.SpanStart);

        if (onOwnLine && braceColumn == ownerColumn.Value)
            return root;

        SyntaxToken[] tokens = [.. root.DescendantTokens()];
        int index = Array.FindIndex(tokens, token => token.SpanStart == brace.SpanStart);

        if (index < 0)
            return root;

        List<(SyntaxToken, SyntaxToken)> replacements = [];

        // ═══ The preceding token's line must end where the brace begins.
        if (!onOwnLine && index > 0)
        {
            SyntaxToken previous = tokens[index - 1];
            SyntaxTriviaList kept = previous.TrailingTrivia
                .Where(trivia => IsLayoutTrivia(trivia))
                .ToSyntaxTriviaList();

            List<SyntaxTrivia> trailing = [.. kept];
            trailing.Add(SyntaxFactory.EndOfLine(GetNewline(text)));

            replacements.Add((previous, previous.WithTrailingTrivia(MakeTriviaList(trailing))));
        }

        // ═══ The brace stands at the owning construct's column.
        replacements.Add((brace, brace.WithLeadingTrivia(Whitespace(ownerColumn.Value))));

        return ReplaceTokens(root, replacements);
    }

    // ════════════════════════════════════════════════════════════════════════════════
    // TKE047 — MULTILINE BASE LIST
    // ════════════════════════════════════════════════════════════════════════════════

    /// <summary>
    ///     Splits a single-line base list that carries three or more base types across
    ///     multiple lines, one base type per line at the declaration indent plus four.
    /// </summary>
    public static SyntaxNode FixMultilineBaseList(SyntaxNode root, TextSpan span)
    {
        SyntaxNode node = root.FindNode(span);

        TypeDeclarationSyntax? declaration = node as TypeDeclarationSyntax
            ?? node.FirstAncestorOrSelf<TypeDeclarationSyntax>();

        if (declaration?.BaseList is not BaseListSyntax baseList)
            return root;

        if (baseList.Types.Count < 3)
            return root;

        string text = root.SyntaxTree.ToString();
        SyntaxToken lastTypeToken = baseList.Types[^1].GetLastToken();
        SyntaxToken firstTypeToken = baseList.Types[0].GetFirstToken();

        // ═══ A base list that already spans multiple lines stays untouched.
        int firstTypeLine = root.SyntaxTree.GetLineSpan(firstTypeToken.Span).StartLinePosition.Line;
        int lastTypeLine = root.SyntaxTree.GetLineSpan(lastTypeToken.Span).StartLinePosition.Line;

        if (firstTypeLine != lastTypeLine)
            return root;

        string newline = GetNewline(text);
        int baseIndent = GetColumn(text, declaration.GetFirstToken().SpanStart) + 4;

        // ═══ The base list's colon is the first colon token of the declaration.
        SyntaxToken colonToken = declaration.DescendantTokens().First(t => t.IsKind(SyntaxKind.ColonToken));

        List<(SyntaxToken, SyntaxToken)> replacements = [];

        // ═══ The colon ends the declaration line; the first base type starts below it.
        replacements.Add((colonToken, colonToken.WithTrailingTrivia(SyntaxFactory.EndOfLine(newline))));

        SeparatedSyntaxList<BaseTypeSyntax> types = baseList.Types;

        for (int i = 0; i < types.Count; i++)
        {
            SyntaxToken first = types[i].GetFirstToken();

            // ═══ Each base type stands on its own line at the base indent.
            replacements.Add((first, first.WithLeadingTrivia(Whitespace(baseIndent))));

            if (i < types.Count - 1)
            {
                SyntaxToken separator = types.GetSeparator(i);

                // ═══ The separating comma ends the line; the next type starts below it.
                replacements.Add((separator, separator.WithTrailingTrivia(SyntaxFactory.EndOfLine(newline))));
            }
        }

        return ReplaceTokens(root, replacements);
    }

    // ════════════════════════════════════════════════════════════════════════════════
    // TKE046 — USING ORDER
    // ════════════════════════════════════════════════════════════════════════════════

    /// <summary>
    ///     Reorders the using block into the canonical TKE046 form: groups in the
    ///     order System, Microsoft, third-party, engine layers (API to Root), aliases;
    ///     alphabetical within groups; exactly one blank line between groups.
    /// </summary>
    public static SyntaxNode FixUsingOrder(SyntaxNode root, TextSpan span)
    {
        SyntaxToken token = root.FindToken(span.Start);

        UsingDirectiveSyntax? directive = token.Parent as UsingDirectiveSyntax
            ?? token.Parent?.FirstAncestorOrSelf<UsingDirectiveSyntax>();

        if (directive is null)
            return root;

        SyntaxNode owner = directive.Ancestors()
            .First(ancestor => ancestor is CompilationUnitSyntax or NamespaceDeclarationSyntax);

        SyntaxList<UsingDirectiveSyntax> usings = owner switch
        {
            CompilationUnitSyntax compilationUnit => compilationUnit.Usings,
            NamespaceDeclarationSyntax namespaceDeclaration => namespaceDeclaration.Usings,
            _ => default
        };

        if (usings.Count < 2)
            return root;

        string text = root.SyntaxTree.ToString();
        string newline = GetNewline(text);
        int indent = GetColumn(text, usings[0].SpanStart);

        List<(UsingDirectiveSyntax Directive, int Order, string Group, string Key)> classified = [];

        foreach (UsingDirectiveSyntax entry in usings)
        {
            (int Order, string Group, string Key) classification =
                CodeArchitectureAnalyzer.ClassifyUsingDirective(entry);

            classified.Add((entry, classification.Order, classification.Group, classification.Key));
        }

        classified.Sort((left, right) =>
        {
            int comparison = left.Order.CompareTo(right.Order);

            if (comparison != 0)
                return comparison;

            comparison = string.CompareOrdinal(left.Group, right.Group);

            if (comparison != 0)
                return comparison;

            return string.CompareOrdinal(left.Key, right.Key);
        }
        );

        List<UsingDirectiveSyntax> ordered = [];

        for (int i = 0; i < classified.Count; i++)
        {
            UsingDirectiveSyntax current = classified[i].Directive;
            SyntaxToken usingKeyword = current.UsingKeyword;

            // ═══ Comments stay attached to their own directive.
            SyntaxTriviaList comments = usingKeyword.LeadingTrivia
                .Where(trivia => !IsIgnorable(trivia) && !trivia.IsKind(SyntaxKind.EndOfLineTrivia))
                .ToSyntaxTriviaList();

            SyntaxTriviaList leading;

            if (i == 0)
            {
                // ═══ The first directive opens the block: no leading line break,
                // ═══ its comments and the shared indentation remain.
                List<SyntaxTrivia> items = [.. comments];
                items.Add(SyntaxFactory.Whitespace(new string(' ', indent)));
                leading = MakeTriviaList(items);
            }

            else
            {
                bool startsNewGroup = classified[i].Order != classified[i - 1].Order
                    || classified[i].Group != classified[i - 1].Group;

                List<SyntaxTrivia> items = [.. comments];
                items.Add(SyntaxFactory.EndOfLine(newline));

                if (startsNewGroup)
                    items.Add(SyntaxFactory.EndOfLine(newline));

                items.Add(SyntaxFactory.Whitespace(new string(' ', indent)));
                leading = MakeTriviaList(items);
            }

            SyntaxToken updatedKeyword = usingKeyword.WithLeadingTrivia(leading);
            SyntaxToken updatedSemicolon = current.SemicolonToken;

            // ═══ Only the last directive keeps its trailing trivia (the line break
            // ═══ after the block); the others hand their break to the next leading.
            if (i < classified.Count - 1)
                updatedSemicolon = updatedSemicolon.WithTrailingTrivia((SyntaxTriviaList)default);

            ordered.Add(current.WithUsingKeyword(updatedKeyword).WithSemicolonToken(updatedSemicolon));
        }

        SyntaxList<UsingDirectiveSyntax> newList = SyntaxFactory.List(ordered);

        SyntaxNode updatedOwner = owner switch
        {
            CompilationUnitSyntax compilationUnit => compilationUnit.WithUsings(newList),
            NamespaceDeclarationSyntax namespaceDeclaration => namespaceDeclaration.WithUsings(newList),
            _ => owner
        };

        if (ReferenceEquals(updatedOwner, owner))
            return root;

        // ═══ The owner may be a namespace declaration nested inside the root; graft
        // ═══ the update back so callers always receive a full syntax tree.
        return ReferenceEquals(owner, root)
            ? updatedOwner
            : root.ReplaceNode(owner, updatedOwner);
    }

    private static int CategorizeMember(MemberDeclarationSyntax member) => member switch
    {
        FieldDeclarationSyntax => 0,
        PropertyDeclarationSyntax property => IsPrivateComputedProperty(property) ? 5 : 1,
        IndexerDeclarationSyntax => 1,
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

    private static bool IsPrivateComputedProperty(PropertyDeclarationSyntax property)
    {
        // ═══ An expression-bodied property is always a get-only computed accessor;
        // ═══ a setter cannot be attached to the "=>" form.
        if (property.ExpressionBody is null)
            return false;

        foreach (SyntaxToken modifier in property.Modifiers)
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

    private static int GetEffectivePrefixEndColumn(
        string                 text,
        SyntaxTree             tree,
        FieldDeclarationSyntax field,
        int                    targetModifierEndColumn,
        int                    fieldPad
        )
    {
        VariableDeclarationSyntax declaration = field.Declaration;
        FileLinePositionSpan typeSpan = tree.GetLineSpan(declaration.Type.Span);

        bool singleLineType = typeSpan.StartLinePosition.Line == typeSpan.EndLinePosition.Line;

        if (field.Modifiers.Count > 0 && singleLineType)
        {
            // ═══ The type starts one column behind the widest padded modifier.
            int typeWidth = declaration.Type.Span.Length;

            return targetModifierEndColumn + 1 + typeWidth + fieldPad;
        }

        return GetColumn(text, declaration.Type.Span.End) + fieldPad;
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

        return SplitParameters(
            root,
            parameterList,
            target,
            keepParenthesisTrailing: hasBlockBody
            );
    }

    // ═══ Argument-list splitter used by TKE039 and TKE041.
    private static SyntaxNode SplitArguments(
        SyntaxNode         root,
        ArgumentListSyntax argumentList,
        int                target
        )
    {
        string newline = GetNewline(root.SyntaxTree.ToString());
        List<(SyntaxToken, SyntaxToken)> replacements = [];

        // ═══ Open parenthesis: the first argument starts on the next line.
        SyntaxTriviaList keptOpen = argumentList.OpenParenToken.TrailingTrivia
            .Where(trivia => IsLayoutTrivia(trivia))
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
                .Where(trivia => IsLayoutTrivia(trivia))
                .ToSyntaxTriviaList();

            List<SyntaxTrivia> leading = [Whitespace(target + 4)];
            leading.AddRange(keptLeading);

            if (keptLeading.Count > 0)
                leading.Add(SyntaxFactory.Space);

            SyntaxToken newFirst = first.WithLeadingTrivia(MakeTriviaList(leading));

            if (i == arguments.Count - 1)
            {
                SyntaxToken last = argument.GetLastToken();

                SyntaxTriviaList keptTrailing = last.TrailingTrivia
                    .Where(trivia => IsLayoutTrivia(trivia))
                    .ToSyntaxTriviaList();

                List<SyntaxTrivia> trailing = [.. keptTrailing];
                trailing.Add(SyntaxFactory.EndOfLine(newline));

                if (last.SpanStart != first.SpanStart)
                    replacements.Add((last, last.WithTrailingTrivia(MakeTriviaList(trailing))));
                else
                    newFirst = newFirst.WithTrailingTrivia(MakeTriviaList(trailing));
            }

            replacements.Add((first, newFirst));

            if (i < arguments.Count - 1)
            {
                SyntaxToken separator = arguments.GetSeparator(i);
                SyntaxTriviaList keptSeparator = separator.TrailingTrivia
                    .Where(trivia => IsLayoutTrivia(trivia))
                    .ToSyntaxTriviaList();

                List<SyntaxTrivia> separatorTrivia = [.. keptSeparator];
                separatorTrivia.Add(SyntaxFactory.EndOfLine(newline));

                replacements.Add((separator, separator.WithTrailingTrivia(MakeTriviaList(separatorTrivia))));
            }
        }

        AddCloseParenthesisReplacement(
            replacements,
            argumentList.CloseParenToken,
            target
            );

        return ReplaceTokens(root, replacements);
    }

    // ═══ Parameter-list splitter used by TKE041 declarations.
    private static SyntaxNode SplitParameters(
        SyntaxNode          root,
        ParameterListSyntax parameterList,
        int                 target,
        bool                keepParenthesisTrailing
        )
    {
        string newline = GetNewline(root.SyntaxTree.ToString());
        List<(SyntaxToken, SyntaxToken)> replacements = [];

        replacements.Add((parameterList.OpenParenToken, parameterList.OpenParenToken.WithTrailingTrivia(
            MakeTriviaList([SyntaxFactory.EndOfLine(newline)])
            ))
        );

        SeparatedSyntaxList<ParameterSyntax> parameters = parameterList.Parameters;

        for (int i = 0; i < parameters.Count; i++)
        {
            ParameterSyntax parameter = parameters[i];

            SyntaxToken first = parameter.GetFirstToken();
            SyntaxTriviaList keptLeading = first.LeadingTrivia
                .Where(trivia => IsLayoutTrivia(trivia))
                .ToSyntaxTriviaList();

            List<SyntaxTrivia> leading = [Whitespace(target + 4)];
            leading.AddRange(keptLeading);

            if (keptLeading.Count > 0)
                leading.Add(SyntaxFactory.Space);

            SyntaxToken newFirst = first.WithLeadingTrivia(MakeTriviaList(leading));

            if (i == parameters.Count - 1)
            {
                SyntaxToken last = parameter.GetLastToken();

                SyntaxTriviaList keptTrailing = last.TrailingTrivia
                    .Where(trivia => IsLayoutTrivia(trivia))
                    .ToSyntaxTriviaList();

                List<SyntaxTrivia> trailing = [.. keptTrailing];
                trailing.Add(SyntaxFactory.EndOfLine(newline));

                if (last.SpanStart != first.SpanStart)
                    replacements.Add((last, last.WithTrailingTrivia(MakeTriviaList(trailing))));
                else
                    newFirst = newFirst.WithTrailingTrivia(MakeTriviaList(trailing));
            }

            replacements.Add((first, newFirst));

            if (i < parameters.Count - 1)
            {
                SyntaxToken separator = parameters.GetSeparator(i);

                replacements.Add((separator, separator.WithTrailingTrivia(
                    MakeTriviaList([SyntaxFactory.EndOfLine(newline)])
                    ))
                );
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
                .Where(trivia => IsLayoutTrivia(trivia))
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
        SyntaxToken                      closeParen,
        int                              target
        )
    {
        // ═══ The parenthesis stands on its own line at the structural column; its
        // ═══ trailing trivia (for example the semicolon) stays untouched.
        replacements.Add((closeParen, closeParen.WithLeadingTrivia(LeadingFor(target))));
    }

    private static SyntaxTrivia LeadingFor(int column)
        => column > 0 ? Whitespace(column) : default;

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

    private static SyntaxTriviaList StripTrailingWhitespace(SyntaxTriviaList trivia)
    {
        List<SyntaxTrivia> list = [.. trivia];

        while (list.Count > 0 && list[^1].IsKind(SyntaxKind.WhitespaceTrivia))
            list.RemoveAt(list.Count - 1);

        SyntaxTriviaList result = default;

        foreach (SyntaxTrivia item in list)
            result = result.Add(item);

        return result;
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
        AssignmentExpressionSyntax   reference
        )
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
    // ═══ positions never go stale between replacements. The map is keyed by
    // ═══ position AND token kind: zero-width placeholder tokens (such as the
    // ═══ OmittedArraySizeExpressionToken inside "string[]") share their position
    // ═══ with the real bracket token and must never receive a replacement.
    private static SyntaxNode ReplaceTokens(SyntaxNode root, List<(SyntaxToken Old, SyntaxToken New)> replacements)
    {
        if (replacements.Count == 0)
            return root;

        TokenReplacer replacer = new();

        foreach ((SyntaxToken oldToken, SyntaxToken newToken) in replacements)
            replacer.Map[(oldToken.SpanStart, oldToken.Kind())] = newToken;

        return replacer.Visit(root);
    }

    private sealed class TokenReplacer : CSharpSyntaxRewriter
    {
        public Dictionary<(int Start, SyntaxKind Kind), SyntaxToken> Map { get; } = [];

        public override SyntaxToken VisitToken(SyntaxToken token)
            => Map.TryGetValue((token.SpanStart, token.Kind()), out SyntaxToken replacement)
                ? replacement
                : base.VisitToken(token);
    }

    // ═══ Trivia that carries no layout information for the fixes.
    private static bool IsIgnorable(SyntaxTrivia trivia)
        => trivia.IsDirective
            || trivia.IsKind(SyntaxKind.DisabledTextTrivia)
            || trivia.IsKind(SyntaxKind.WhitespaceTrivia);

    // ═══ Trivia that stays in place while the fix rebuilds the surrounding line
    // ═══ structure: comments are kept, line breaks and whitespace are managed by
    // ═══ the fix itself.
    private static bool IsLayoutTrivia(SyntaxTrivia trivia)
        => !IsIgnorable(trivia) && !trivia.IsKind(SyntaxKind.EndOfLineTrivia);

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

    private static bool IsPositionOnOwnLine(string text, int position)
    {
        int lineStart = GetLineStart(text, position);

        return string.IsNullOrWhiteSpace(text[lineStart..position]);
    }

    private static int FirstNonWhitespaceColumn(string text, int position)
    {
        int lineStart = GetLineStart(text, position);
        int index = lineStart;

        while (index < position && char.IsWhiteSpace(text[index]))
            index++;

        return index - lineStart;
    }
}