using System.Collections.Immutable;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Text;

namespace TKingEngine.Keeper;

/// <summary>
///     Enforces the documented TKingEngine class architecture and formatting hard rules
///     ("Code Architektur" and "Code Formatierung"). All diagnostics use <see cref="DiagnosticSeverity.Warning"/>
///     so they surface in the Error List and editor without ever blocking the build.
/// </summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class CodeArchitectureAnalyzer : DiagnosticAnalyzer
{
    // ════════════════════════════════════════════════════════════════════════════════
    // CONSTANTS
    // ════════════════════════════════════════════════════════════════════════════════
    public const string MemberOrderRuleId         = "TKE030";
    public const string ClosingParenthesisRuleId  = "TKE031";
    public const string ParameterAlignmentRuleId  = "TKE032";
    public const string FieldAlignmentRuleId      = "TKE033";
    public const string AssignmentAlignmentRuleId = "TKE034";
    public const string BlankLineRuleId           = "TKE035";
    public const string GuardClauseSeparationRuleId   = "TKE036";
    public const string GroupingSeparationRuleId      = "TKE037";
    public const string ArgumentListIntegrityRuleId   = "TKE038";
    public const string ExceptionFormattingRuleId     = "TKE039";
    public const string ReturnSpacingRuleId             = "TKE040";
    public const string MultilineThresholdRuleId        = "TKE041";
    public const string CommaSpacingRuleId              = "TKE042";
    public const string SentenceSpacingRuleId           = "TKE043";
    public const string IndentationRuleId               = "TKE044";
    public const string BlockBraceRuleId                = "TKE045";
    public const string UsingOrderRuleId                = "TKE046";
    public const string MultilineBaseListRuleId         = "TKE047";
    public const string BlankLineBeforeDocCommentRuleId = "TKE048";
    public const string NestedTypeSeparationRuleId      = "TKE049";
    public const string TopLevelTypeSeparationRuleId    = "TKE050";

    private const string Category = "Architecture.CodeStructure";

    // ═══ TKE046 — engine layer order (spec: "TKE. API - TKE. Root", each layer its own
    // ═══ group). Unknown TKingEngine projects fall behind all known layers (order 95).
    private static readonly Dictionary<string, int> EngineLayerOrder = new(StringComparer.Ordinal)
    {
        ["API"]            = 10,
        ["Mathematics"]    = 20,
        ["Internal"]       = 30,
        ["Composition"]    = 40,
        ["Graphics"]       = 50,
        ["Core"]           = 60,
        ["Infrastructure"] = 70,
        ["Modules"]        = 80,
        ["Root"]           = 90,
    };

    private static readonly DiagnosticDescriptor MemberOrder = new(
        MemberOrderRuleId,
        "Class members must follow the documented hierarchy",
        "Member '{0}' violates the documented class hierarchy: '{1}' declared after '{2}'",
        Category,
        DiagnosticSeverity.Warning,
        isEnabledByDefault: true
        );

    private static readonly DiagnosticDescriptor ClosingParenthesis = new(
        ClosingParenthesisRuleId,
        "Closing parenthesis of a multi-line list must stand on its own line, aligned with the first parameter or indented four spaces to its left",
        "Closing parenthesis must be on its own line, aligned with the first parameter/argument or indented four spaces to its left",
        Category,
        DiagnosticSeverity.Warning,
        isEnabledByDefault: true
        );

    private static readonly DiagnosticDescriptor ParameterAlignment = new(
        ParameterAlignmentRuleId,
        "Parameters of a multi-line parameter list must be vertically aligned",
        "Parameter '{0}' is not vertically aligned with the first parameter",
        Category,
        DiagnosticSeverity.Warning,
        isEnabledByDefault: true
        );

    private static readonly DiagnosticDescriptor FieldAlignment = new(
        FieldAlignmentRuleId,
        "Fields of one declaration block must be vertically aligned",
        "Field '{0}' is not vertically aligned with the fields of its declaration block",
        Category,
        DiagnosticSeverity.Warning,
        isEnabledByDefault: true
        );

    private static readonly DiagnosticDescriptor AssignmentAlignment = new(
        AssignmentAlignmentRuleId,
        "Consecutive constructor assignments must be vertically aligned",
        "Assignment to '{0}' is not vertically aligned with the surrounding assignments",
        Category,
        DiagnosticSeverity.Warning,
        isEnabledByDefault: true
        );

    private static readonly DiagnosticDescriptor ConsecutiveBlankLines = new(
        BlankLineRuleId,
        "Multiple consecutive blank lines must not be used",
        "Remove the consecutive blank lines; a single blank line separates logical steps",
        Category,
        DiagnosticSeverity.Warning,
        isEnabledByDefault: true
        );

    private static readonly DiagnosticDescriptor GuardClauseSeparation = new(
        GuardClauseSeparationRuleId,
        "Guard clause must be separated from the following statement",
        "Missing blank line between guard clause and the following statement",
        Category,
        DiagnosticSeverity.Warning,
        isEnabledByDefault: true
        );

    private static readonly DiagnosticDescriptor GroupingSeparation = new(
        GroupingSeparationRuleId,
        "Grouped blocks must be separated by a blank line",
        "Missing blank line between '{0}' and '{1}'",
        Category,
        DiagnosticSeverity.Warning,
        isEnabledByDefault: true
        );

    private static readonly DiagnosticDescriptor ArgumentListIntegrity = new(
        ArgumentListIntegrityRuleId,
        "An argument list is a closed syntactic unit and must not contain blank lines between its arguments",
        "Remove the blank line between '{0}' and the following argument; argument lists must not be split into groups",
        Category,
        DiagnosticSeverity.Warning,
        isEnabledByDefault: true
        );

    private static readonly DiagnosticDescriptor ExceptionFormatting = new(
        ExceptionFormattingRuleId,
        "Exceptions with a string argument must be formatted across multiple lines",
        "Exception with a string message must be written across multiple lines",
        Category,
        DiagnosticSeverity.Warning,
        isEnabledByDefault: true
        );

    private static readonly DiagnosticDescriptor ReturnSpacing = new(
        ReturnSpacingRuleId,
        "A blank line must precede a return statement",
        "Missing blank line before the return statement",
        Category,
        DiagnosticSeverity.Warning,
        isEnabledByDefault: true
        );

    private static readonly DiagnosticDescriptor MultilineThreshold = new(
        MultilineThresholdRuleId,
        "Invocations with three or more arguments and declarations with three or more parameters must be formatted across multiple lines",
        "'{0}' has {1} arguments/parameters on a single line; from three items on the list must be split across multiple lines",
        Category,
        DiagnosticSeverity.Warning,
        isEnabledByDefault: true
        );

    private static readonly DiagnosticDescriptor CommaSpacing = new(
        CommaSpacingRuleId,
        "Exactly one space must follow a comma, and no space may precede it",
        "Comma spacing violation: use exactly one space after the comma and none before it",
        Category,
        DiagnosticSeverity.Warning,
        isEnabledByDefault: true
        );

    private static readonly DiagnosticDescriptor SentenceSpacing = new(
        SentenceSpacingRuleId,
        "A space must follow a sentence period inside comments",
        "Missing space after the sentence period in this comment",
        Category,
        DiagnosticSeverity.Warning,
        isEnabledByDefault: true
        );

    private static readonly DiagnosticDescriptor Indentation = new(
        IndentationRuleId,
        "Statement indentation must match the syntactic nesting depth",
        "Statement '{0}' is indented at column {1} but the syntax nesting expects column {2}",
        Category,
        DiagnosticSeverity.Warning,
        isEnabledByDefault: true
        );

    private static readonly DiagnosticDescriptor BlockBraces = new(
        BlockBraceRuleId,
        "Block braces must stand on their own line at the owning construct's column",
        "Block brace does not stand on its own line at the owning construct's column",
        Category,
        DiagnosticSeverity.Warning,
        isEnabledByDefault: true
        );

    private static readonly DiagnosticDescriptor UsingOrder = new(
        UsingOrderRuleId,
        "Using directives must follow the group order (System, Microsoft, third-party, engine layers API to Root), be alphabetical within their group, and groups must be separated by exactly one blank line",
        "Using directive '{0}' violates the using order rule: {1}",
        Category,
        DiagnosticSeverity.Warning,
        isEnabledByDefault: true
        );

    private static readonly DiagnosticDescriptor MultilineBaseList = new(
        MultilineBaseListRuleId,
        "Type declarations with three or more base types must list each base type on its own line",
        "'{0}' lists {1} base types on a single line; from three items on the base list must be split across multiple lines",
        Category,
        DiagnosticSeverity.Warning,
        isEnabledByDefault: true
        );

    private static readonly DiagnosticDescriptor BlankLineBeforeDocComment = new(
        BlankLineBeforeDocCommentRuleId,
        "A member's XML documentation must be separated from the previous member by a blank line",
        "This member's XML documentation directly follows the previous member; a blank line must separate them",
        Category,
        DiagnosticSeverity.Warning,
        isEnabledByDefault: true
        );

    private static readonly DiagnosticDescriptor NestedTypeSeparation = new(
        NestedTypeSeparationRuleId,
        "Nested classes and structs are independent units and must live in their own file",
        "Nested type '{0}' is an independent unit; extract it from '{1}' into its own file",
        Category,
        DiagnosticSeverity.Warning,
        isEnabledByDefault: true
        );

    private static readonly DiagnosticDescriptor TopLevelTypeSeparation = new(
        TopLevelTypeSeparationRuleId,
        "A source file declares exactly one top-level type",
        "Top-level type '{0}' must live in its own file; '{1}' already occupies this file",
        Category,
        DiagnosticSeverity.Warning,
        isEnabledByDefault: true
        );

    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics
        => ImmutableArray.Create(
            MemberOrder,
            ClosingParenthesis,
            ParameterAlignment,
            FieldAlignment,
            AssignmentAlignment,
            ConsecutiveBlankLines,
            GuardClauseSeparation,
            GroupingSeparation,
            ArgumentListIntegrity,
            ExceptionFormatting,
            ReturnSpacing,
            MultilineThreshold,
            CommaSpacing,
            SentenceSpacing,
            Indentation,
            BlockBraces,
            UsingOrder,
            MultilineBaseList,
            BlankLineBeforeDocComment,
            NestedTypeSeparation,
            TopLevelTypeSeparation
            );

    // ════════════════════════════════════════════════════════════════════════════════
    // INITIALIZE
    // ════════════════════════════════════════════════════════════════════════════════
    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();

        context.RegisterSyntaxNodeAction(
            AnalyzeMemberOrder,
            SyntaxKind.ClassDeclaration,
            SyntaxKind.StructDeclaration
            );

        context.RegisterSyntaxNodeAction(AnalyzeParameterList, SyntaxKind.ParameterList);
        context.RegisterSyntaxNodeAction(AnalyzeArgumentList, SyntaxKind.ArgumentList);
        context.RegisterSyntaxNodeAction(AnalyzeFieldBlock, SyntaxKind.FieldDeclaration);
        context.RegisterSyntaxNodeAction(AnalyzeConstructorAssignments, SyntaxKind.ConstructorDeclaration);
        context.RegisterSyntaxNodeAction(AnalyzeConsecutiveBlankLines, SyntaxKind.Block);
        context.RegisterSyntaxNodeAction(AnalyzeGuardClauseSeparation, SyntaxKind.IfStatement);
        context.RegisterSyntaxNodeAction(
            AnalyzeGroupingSeparation,
            SyntaxKind.IfStatement,
            SyntaxKind.TryStatement
            );
        context.RegisterSyntaxNodeAction(AnalyzeArgumentListIntegrity, SyntaxKind.ArgumentList);
        context.RegisterSyntaxNodeAction(AnalyzeExceptionFormatting, SyntaxKind.ObjectCreationExpression);
        context.RegisterSyntaxNodeAction(AnalyzeReturnSpacing, SyntaxKind.ReturnStatement);
        context.RegisterSyntaxNodeAction(
            AnalyzeMultilineThreshold,
            SyntaxKind.InvocationExpression,
            SyntaxKind.ObjectCreationExpression,
            SyntaxKind.ParameterList
            );
        context.RegisterSyntaxTreeAction(AnalyzeCommaSpacing);
        context.RegisterSyntaxTreeAction(AnalyzeSentenceSpacing);
        context.RegisterSyntaxNodeAction(AnalyzeStatementIndentation, SyntaxKind.Block);
        context.RegisterSyntaxNodeAction(AnalyzeBlockBraces, SyntaxKind.Block);
        context.RegisterSyntaxNodeAction(
            AnalyzeUsingOrder,
            SyntaxKind.CompilationUnit,
            SyntaxKind.NamespaceDeclaration
            );
        context.RegisterSyntaxNodeAction(
            AnalyzeMultilineBaseList,
            SyntaxKind.ClassDeclaration,
            SyntaxKind.StructDeclaration,
            SyntaxKind.InterfaceDeclaration,
            SyntaxKind.RecordDeclaration,
            SyntaxKind.RecordStructDeclaration
            );
        context.RegisterSyntaxNodeAction(
            AnalyzeBlankLineBeforeDocComment,
            SyntaxKind.ClassDeclaration,
            SyntaxKind.StructDeclaration,
            SyntaxKind.InterfaceDeclaration,
            SyntaxKind.RecordDeclaration,
            SyntaxKind.RecordStructDeclaration
            );
        context.RegisterSyntaxNodeAction(
            AnalyzeNestedTypeSeparation,
            SyntaxKind.ClassDeclaration,
            SyntaxKind.StructDeclaration,
            SyntaxKind.InterfaceDeclaration,
            SyntaxKind.RecordDeclaration,
            SyntaxKind.RecordStructDeclaration
            );
        context.RegisterSyntaxNodeAction(
            AnalyzeTopLevelTypeSeparation,
            SyntaxKind.CompilationUnit,
            SyntaxKind.NamespaceDeclaration
            );
    }

    /// <summary>
    ///     Computes the column a statement's first token must occupy so the indentation
    ///     matches the syntactic nesting depth. Shared with the code fixer.
    /// </summary>
    /// <param name="statement">A statement inside a block.</param>
    /// <returns>The expected column, or <see langword="null"/> when it cannot be determined.</returns>
    public static int? ComputeExpectedIndentation(StatementSyntax statement)
    {
        // ═══ A statement that is not inside a block is a control-flow body (for
        // ═══ example the return inside "if (x) return y;"). It sits one indentation
        // ═══ level below the statement that hosts its container.
        if (statement.Parent is not BlockSyntax)
        {
            SyntaxNode? host = statement.Parent;

            // ═══ An else body aligns with its if statement; the else clause itself
            // ═══ does not add a level.
            if (host is ElseClauseSyntax elseClause)
                host = elseClause.Parent;

            if (host is StatementSyntax hostStatement)
            {
                int? hostColumn = ComputeExpectedIndentation(hostStatement);

                return hostColumn is int column ? column + 4 : null;
            }

            return null;
        }

        BlockSyntax block = (BlockSyntax)statement.Parent;
        string text = block.SyntaxTree.ToString();

        // ═══ Lambda and anonymous method bodies are not owned by the enclosing
        // ═══ declaration: GetOwnerBaseColumn resolves their brace-relative base.
        int? ownerColumn = GetOwnerBaseColumn(block);
        if (ownerColumn is null)
            return null;

        return ownerColumn.Value + 4 * (1 + GetControlFlowLevel(statement));
    }

    /// <summary>
    ///     Returns the column at which a block's braces must stand, or <see langword="null"/>
    ///     when the block's brace placement is not managed (for example lambda bodies).
    ///     Shared with the code fixer.
    /// </summary>
    /// <param name="block">The block to inspect.</param>
    /// <returns>The owning construct's column, or <see langword="null"/>.</returns>
    public static int? GetBraceOwnerColumn(BlockSyntax block)
    {
        if (block.Parent is LambdaExpressionSyntax or AnonymousMethodExpressionSyntax)
            return null;

        SyntaxNode? owner = GetBraceOwner(block);

        return owner is null ? null : GetFirstTokenColumn(owner);
    }

    /// <summary>
    ///     Classifies a using directive into its TKE046 group: order band, group
    ///     identity and sort key. Shared with the code fixer.
    /// </summary>
    /// <param name="directive">The using directive to classify.</param>
    /// <returns>The order band, group name and sort key.</returns>
    public static (int Order, string Group, string Key) ClassifyUsingDirective(UsingDirectiveSyntax directive)
    {
        string target = directive.Name?.ToString() ?? string.Empty;

        // ═══ Aliases form their own group at the end of the block, sorted by alias name.
        NameEqualsSyntax? aliasEquals = directive.ChildNodes().OfType<NameEqualsSyntax>().FirstOrDefault();

        if (aliasEquals is not null)
            return (100, "aliases", aliasEquals.Name.ToString());

        if (target.StartsWith("System", StringComparison.Ordinal))
            return (0, "system", target);

        if (target.StartsWith("TKingEngine.", StringComparison.Ordinal))
        {
            string[] segments = target.Split('.', 3);
            string projectName = segments.Length > 1 ? segments[1] : string.Empty;

            int order = EngineLayerOrder.TryGetValue(projectName, out int layerOrder)
                ? layerOrder
                : 95;

            return (order, $"engine:{projectName}", target);
        }

        if (target == "Microsoft" || target.StartsWith("Microsoft.", StringComparison.Ordinal))
            return (1, "microsoft", target);

        // ═══ Third-party: each root namespace forms its own group.
        string root = target.Split('.')[0];

        return (2, $"thirdparty:{root}", target);
    }

    // ════════════════════════════════════════════════════════════════════════════════
    // MEMBER ORDER (TKE030)
    // ════════════════════════════════════════════════════════════════════════════════
    private static void AnalyzeMemberOrder(SyntaxNodeAnalysisContext context)
    {
        SyntaxList<MemberDeclarationSyntax> members = context.Node switch
        {
            ClassDeclarationSyntax classDeclaration => classDeclaration.Members,
            StructDeclarationSyntax structDeclaration => structDeclaration.Members,
            _ => default
        };

        if (members.Count == 0)
            return;

        int highestCategory = int.MinValue;
        string highestName = string.Empty;

        foreach (MemberDeclarationSyntax member in members)
        {
            int category = CategorizeMember(member, out string memberName);
            if (category < 0)
                continue;

            if (category < highestCategory)
            {
                context.ReportDiagnostic(Diagnostic.Create(
                    MemberOrder,
                    member.GetLocation(),
                    memberName,
                    CategoryName(category),
                    highestName
                    )
                );
            }

            if (category > highestCategory)
            {
                highestCategory = category;
                highestName = memberName;
            }
        }
    }

    private static int CategorizeMember(MemberDeclarationSyntax member, out string name)
    {
        switch (member)
        {
            case FieldDeclarationSyntax field:
                name = field.Declaration.Variables.Count > 0
                    ? field.Declaration.Variables[0].Identifier.Text
                    : string.Empty;
                return 0;

            case PropertyDeclarationSyntax property:
                name = property.Identifier.Text;

                // ═══ TKE convention: private computed properties (expression-bodied,
                // ═══ get-only) are helper accessors and belong to HELPER METHODS, just
                // ═══ like private methods. Stored properties (auto-properties, with
                // ═══ setters) remain in the property zone. Classification is
                // ═══ syntax-based and never based on member names.
                return IsPrivateComputedProperty(property) ? 5 : 1;

            case IndexerDeclarationSyntax:
                name = "Item";
                return 1;

            case EventFieldDeclarationSyntax eventField:
                name = eventField.Declaration.Variables.Count > 0
                    ? eventField.Declaration.Variables[0].Identifier.Text
                    : string.Empty;
                return 2;

            case EventDeclarationSyntax eventDeclaration:
                name = eventDeclaration.Identifier.Text;
                return 2;

            case ConstructorDeclarationSyntax constructor:
                name = constructor.Identifier.Text;
                return 3;

            case MethodDeclarationSyntax method:
                name = method.Identifier.Text;

                // ═══ TKE convention: public/protected/internal methods belong to METHODS,
                // ═══ private methods (including private static) belong to HELPER METHODS.
                // ═══ The classification is syntax-based and never based on method names.
                return IsPrivateMethod(method) ? 5 : 4;

            case ConversionOperatorDeclarationSyntax conversion:
                name = conversion.Type.ToString();
                return 4;

            case OperatorDeclarationSyntax operatorDeclaration:
                name = operatorDeclaration.OperatorToken.Text;
                return 4;

            default:
                // Nested types, enums, records and other declarations do not take part.
                name = string.Empty;
                return -1;
        }
    }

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

        // No accessibility modifier means private for class members.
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

        // No accessibility modifier means private for class members.
        return true;
    }

    private static string CategoryName(int category) => category switch
    {
        0 => "fields",
        1 => "properties",
        2 => "events",
        3 => "the constructor",
        4 => "methods",
        _ => "the helper methods"
    };

    // ════════════════════════════════════════════════════════════════════════════════
    // PARAMETER AND ARGUMENT LISTS (TKE031, TKE032)
    // ════════════════════════════════════════════════════════════════════════════════
    private static void AnalyzeParameterList(SyntaxNodeAnalysisContext context)
    {
        // Lambda parameter lists are not part of the documented definitions.
        if (context.Node.Parent is LambdaExpressionSyntax)
            return;

        ParameterListSyntax list = (ParameterListSyntax)context.Node;
        SyntaxTree tree = list.SyntaxTree;

        if (!IsMultiLine(
            tree,
            list.OpenParenToken,
            list.CloseParenToken
            ))
            return;

        int? firstParameterPosition = list.Parameters.Count > 0
            ? list.Parameters[0].GetFirstToken().SpanStart
            : null;

        AnalyzeClosingParenthesis(
            context,
            tree,
            list.CloseParenToken,
            firstParameterPosition
            );

        if (list.Parameters.Count < 2)
            return;

        // ═══ Parameters carrying attributes are not auto-aligned by the fixer (the
        // ═══ attribute placement makes safe padding ambiguous); the analyzer must not
        // ═══ demand an alignment the fixer refuses to produce.
        foreach (ParameterSyntax parameter in list.Parameters)
        {
            if (parameter.AttributeLists.Count > 0)
                return;
        }

        string text = tree.ToString();
        int? expectedColumn = null;

        foreach (ParameterSyntax parameter in list.Parameters)
        {
            // Alignment targets the parameter name, so the types are padded to a shared column.
            int column = GetColumn(text, parameter.Identifier.SpanStart);

            if (expectedColumn is null)
            {
                expectedColumn = column;
            }

            else if (column != expectedColumn.Value)
            {
                context.ReportDiagnostic(Diagnostic.Create(
                    ParameterAlignment,
                    parameter.Identifier.GetLocation(),
                    parameter.Identifier.Text
                    )
                );

                return;
            }
        }
    }

    private static void AnalyzeArgumentList(SyntaxNodeAnalysisContext context)
    {
        ArgumentListSyntax list = (ArgumentListSyntax)context.Node;
        SyntaxTree tree = list.SyntaxTree;

        if (!IsMultiLine(
            tree,
            list.OpenParenToken,
            list.CloseParenToken
            ))
            return;

        int? firstArgumentPosition = list.Arguments.Count > 0
            ? list.Arguments[0].GetFirstToken().SpanStart
            : null;

        AnalyzeClosingParenthesis(
            context,
            tree,
            list.CloseParenToken,
            firstArgumentPosition
            );
    }

    private static void AnalyzeClosingParenthesis(
        SyntaxNodeAnalysisContext context,
        SyntaxTree                tree,
        SyntaxToken               closeParen,
        int?                      firstItemPosition
        )
    {
        // The closing parenthesis must be the first non-whitespace character on its line.
        string text = tree.ToString();
        int closeStart = closeParen.SpanStart;
        int lineStart = GetLineStart(text, closeStart);
        string beforeParenthesis = text.Substring(lineStart, closeStart - lineStart);

        if (!string.IsNullOrWhiteSpace(beforeParenthesis))
        {
            context.ReportDiagnostic(Diagnostic.Create(ClosingParenthesis, closeParen.GetLocation()));

            return;
        }

        // Alignment: the closing parenthesis stands on its own line. Its column is the
        // first parameter/argument's column when that item occupies its own line (the
        // common multiline list — the parenthesis then sits one indent level inside the
        // opening declaration's base indentation); otherwise — e.g. a nested call whose
        // argument list opens mid-line — at the structural column of the line that opens
        // the list. Exactly one column is correct; the rule is deterministic.
        if (firstItemPosition is int position)
        {
            int closeColumn = GetColumn(text, closeStart);
            int firstColumn = GetColumn(text, position);
            int structuralColumn = FirstNonWhitespaceColumn(text, GetOpenParenPosition(closeParen));

            int expectedColumn = IsPositionOnOwnLine(text, position)
                ? firstColumn
                : structuralColumn;

            if (closeColumn != expectedColumn)
            {
                context.ReportDiagnostic(Diagnostic.Create(ClosingParenthesis, closeParen.GetLocation()));
            }
        }
    }

    private static bool IsPositionOnOwnLine(string text, int position)
    {
        int lineStart = GetLineStart(text, position);

        return string.IsNullOrWhiteSpace(text[lineStart..position]);
    }

    private static int GetOpenParenPosition(SyntaxToken closeParen)
    {
        return closeParen.Parent switch
        {
            ArgumentListSyntax argumentList => argumentList.OpenParenToken.SpanStart,
            ParameterListSyntax parameterList => parameterList.OpenParenToken.SpanStart,
            _ => closeParen.SpanStart
        };
    }

    private static int FirstNonWhitespaceColumn(string text, int position)
    {
        int lineStart = GetLineStart(text, position);
        int index = lineStart;

        while (index < position && char.IsWhiteSpace(text[index]))
            index++;

        return index - lineStart;
    }

    private static bool IsMultiLine(
        SyntaxTree  tree,
        SyntaxToken openParen,
        SyntaxToken closeParen
        )
    {
        var openLine = tree.GetLineSpan(openParen.Span).StartLinePosition;
        var closeLine = tree.GetLineSpan(closeParen.Span).StartLinePosition;

        return openLine.Line != closeLine.Line;
    }

    // ════════════════════════════════════════════════════════════════════════════════
    // MULTILINE BASE LIST (TKE047)
    // ════════════════════════════════════════════════════════════════════════════════
    private static void AnalyzeMultilineBaseList(SyntaxNodeAnalysisContext context)
    {
        BaseListSyntax? baseList;
        string declarationName;

        switch (context.Node)
        {
            case InterfaceDeclarationSyntax interfaceDeclaration:
                baseList = interfaceDeclaration.BaseList;
                declarationName = interfaceDeclaration.Identifier.Text;
                break;

            case TypeDeclarationSyntax typeDeclaration:
                baseList = typeDeclaration.BaseList;
                declarationName = typeDeclaration.Identifier.Text;
                break;

            default:
                return;
        }

        // ═══ Two or fewer base types keep the compact single-line form; three or more
        // ═══ must each stand on their own line (base class and interfaces alike).
        if (baseList is null || baseList.Types.Count < 3)
            return;

        SyntaxToken lastTypeToken = baseList.Types[^1].GetLastToken();
        SyntaxToken firstTypeToken = baseList.Types[0].GetFirstToken();

        if (IsMultiLine(
            context.Node.SyntaxTree,
            firstTypeToken,
            lastTypeToken
            ))
            return;

        context.ReportDiagnostic(Diagnostic.Create(
            MultilineBaseList,
            baseList.GetLocation(),
            declarationName,
            baseList.Types.Count
            )
        );
    }

    // ════════════════════════════════════════════════════════════════════════════════
    // BLANK LINE BEFORE DOCUMENTATION COMMENT (TKE048)
    // ════════════════════════════════════════════════════════════════════════════════
    private static void AnalyzeBlankLineBeforeDocComment(SyntaxNodeAnalysisContext context)
    {
        SyntaxList<MemberDeclarationSyntax> members = context.Node switch
        {
            InterfaceDeclarationSyntax interfaceDeclaration => interfaceDeclaration.Members,
            TypeDeclarationSyntax typeDeclaration => typeDeclaration.Members,
            _ => default
        };

        if (members.Count < 2)
            return;

        SyntaxTree tree = context.Node.SyntaxTree;

        for (int i = 1; i < members.Count; i++)
        {
            MemberDeclarationSyntax current = members[i];
            MemberDeclarationSyntax previous = members[i - 1];

            // ═══ Find the top of this member's XML documentation comment in its
            // ═══ leading trivia. A member without documentation takes no part.
            SyntaxTriviaList leading = current.GetFirstToken().LeadingTrivia;
            int docLine = -1;

            for (int t = 0; t < leading.Count; t++)
            {
                SyntaxKind kind = leading[t].Kind();

                if (kind == SyntaxKind.SingleLineDocumentationCommentTrivia
                    || kind == SyntaxKind.MultiLineDocumentationCommentTrivia)
                {
                    docLine = tree.GetLineSpan(leading[t].Span).StartLinePosition.Line;
                    break;
                }
            }

            if (docLine < 0)
                continue;

            int previousEndLine = tree.GetLineSpan(previous.Span).EndLinePosition.Line;

            // ═══ A blank line (or a separating comment block) makes the gap two or
            // ═══ more lines; a gap of one line means the documentation sits directly
            // ═══ below the previous member.
            if (docLine - previousEndLine >= 2)
                continue;

            context.ReportDiagnostic(Diagnostic.Create(
                BlankLineBeforeDocComment,
                current.GetLocation()
                )
            );
        }
    }

    // ════════════════════════════════════════════════════════════════════════════════
    // NESTED TYPE SEPARATION (TKE049)
    // ════════════════════════════════════════════════════════════════════════════════
    private static void AnalyzeNestedTypeSeparation(SyntaxNodeAnalysisContext context)
    {
        SyntaxList<MemberDeclarationSyntax> members = context.Node switch
        {
            InterfaceDeclarationSyntax interfaceDeclaration => interfaceDeclaration.Members,
            TypeDeclarationSyntax typeDeclaration => typeDeclaration.Members,
            _ => default
        };

        string outerName = context.Node switch
        {
            InterfaceDeclarationSyntax interfaceDeclaration => interfaceDeclaration.Identifier.Text,
            TypeDeclarationSyntax typeDeclaration => typeDeclaration.Identifier.Text,
            _ => string.Empty
        };

        foreach (MemberDeclarationSyntax member in members)
        {
            // ═══ Nested classes and structs are independent units carrying their own
            // ═══ responsibility; nested records and enums are data and may stay nested.
            if (member is not (ClassDeclarationSyntax or StructDeclarationSyntax))
                continue;

            string nestedName = member switch
            {
                ClassDeclarationSyntax classDeclaration => classDeclaration.Identifier.Text,
                StructDeclarationSyntax structDeclaration => structDeclaration.Identifier.Text,
                _ => string.Empty
            };

            context.ReportDiagnostic(Diagnostic.Create(
                NestedTypeSeparation,
                member.GetLocation(),
                nestedName,
                outerName
                )
            );
        }
    }

    // ════════════════════════════════════════════════════════════════════════════════
    // TOP-LEVEL TYPE SEPARATION (TKE050)
    // ════════════════════════════════════════════════════════════════════════════════
    private static void AnalyzeTopLevelTypeSeparation(SyntaxNodeAnalysisContext context)
    {
        SyntaxList<MemberDeclarationSyntax> members = context.Node switch
        {
            CompilationUnitSyntax      compilationUnit      => compilationUnit.Members,
            NamespaceDeclarationSyntax namespaceDeclaration => namespaceDeclaration.Members,
            _ => default
        };

        // ═══ Only direct members of the compilation unit or a namespace declaration
        // ═══ are top-level types; nested types belong to TKE049 and take no part here.
        List<MemberDeclarationSyntax> topLevelTypes = [];

        foreach (MemberDeclarationSyntax member in members)
        {
            if (member is TypeDeclarationSyntax or EnumDeclarationSyntax)
                topLevelTypes.Add(member);
        }

        // ═══ A file that declares a single top-level type satisfies the unique-class
        // ═══ rule; every additional type is an independent unit and must move to its
        // ═══ own file (file name = type name, namespace = folder).
        if (topLevelTypes.Count < 2)
            return;

        string firstTypeName = GetTopLevelTypeName(topLevelTypes[0]);

        foreach (MemberDeclarationSyntax type in topLevelTypes.Skip(1))
        {
            context.ReportDiagnostic(Diagnostic.Create(
                TopLevelTypeSeparation,
                type.GetLocation(),
                GetTopLevelTypeName(type),
                firstTypeName
                )
            );
        }
    }

    private static string GetTopLevelTypeName(MemberDeclarationSyntax type) => type switch
    {
        TypeDeclarationSyntax typeDeclaration => typeDeclaration.Identifier.Text,
        EnumDeclarationSyntax enumDeclaration => enumDeclaration.Identifier.Text,
        _ => string.Empty
    };

    // ════════════════════════════════════════════════════════════════════════════════
    // FIELD ALIGNMENT (TKE033)
    // ════════════════════════════════════════════════════════════════════════════════
    private static void AnalyzeFieldBlock(SyntaxNodeAnalysisContext context)
    {
        FieldDeclarationSyntax field = (FieldDeclarationSyntax)context.Node;

        SyntaxList<MemberDeclarationSyntax> siblings = field.Parent switch
        {
            ClassDeclarationSyntax classDeclaration => classDeclaration.Members,
            StructDeclarationSyntax structDeclaration => structDeclaration.Members,
            _ => default
        };

        if (siblings.Count == 0)
            return;

        int index = siblings.IndexOf(field);
        if (index < 0)
            return;

        // Expand to the contiguous run of field declarations around this field.
        int runStart = index;
        int runEnd = index;
        while (runStart > 0 && siblings[runStart - 1] is FieldDeclarationSyntax)
            runStart--;
        while (runEnd < siblings.Count - 1 && siblings[runEnd + 1] is FieldDeclarationSyntax)
            runEnd++;

        // A blank line between two fields ends the logical declaration block.
        int blockStart = index;
        int blockEnd = index;

        for (int i = index; i > runStart; i--)
        {
            FieldDeclarationSyntax previous = (FieldDeclarationSyntax)siblings[i - 1];
            FieldDeclarationSyntax current = (FieldDeclarationSyntax)siblings[i];
            if (HasBlankLineBetween(previous, current))
                break;

            blockStart = i - 1;
        }

        for (int i = index; i < runEnd; i++)
        {
            FieldDeclarationSyntax current = (FieldDeclarationSyntax)siblings[i];
            FieldDeclarationSyntax next = (FieldDeclarationSyntax)siblings[i + 1];
            if (HasBlankLineBetween(current, next))
                break;

            blockEnd = i + 1;
        }

        // ═══ Each analysis run covers the whole block; only the block's first field
        // ═══ reports, so every violation is reported exactly once.
        if (index != blockStart)
            return;

        List<VariableDeclaratorSyntax> declarators = [];
        for (int i = blockStart; i <= blockEnd; i++)
            declarators.AddRange(((FieldDeclarationSyntax)siblings[i]).Declaration.Variables);

        if (declarators.Count < 2)
            return;

        string text = field.SyntaxTree.ToString();
        int expectedColumn = GetColumn(text, declarators[0].Identifier.SpanStart);

        foreach (VariableDeclaratorSyntax declarator in declarators)
        {
            int column = GetColumn(text, declarator.Identifier.SpanStart);
            if (column != expectedColumn)
            {
                context.ReportDiagnostic(Diagnostic.Create(
                    FieldAlignment,
                    declarator.Identifier.GetLocation(),
                    declarator.Identifier.Text
                    )
                );
            }
        }
    }

    // ════════════════════════════════════════════════════════════════════════════════
    // CONSTRUCTOR ASSIGNMENT ALIGNMENT (TKE034)
    // ════════════════════════════════════════════════════════════════════════════════
    private static void AnalyzeConstructorAssignments(SyntaxNodeAnalysisContext context)
    {
        ConstructorDeclarationSyntax constructor = (ConstructorDeclarationSyntax)context.Node;
        BlockSyntax? body = constructor.Body;
        if (body is null)
            return;

        string text = constructor.SyntaxTree.ToString();

        // Split the body into blocks of consecutive assignment statements;
        // a blank line or any other statement ends a block.
        List<List<AssignmentExpressionSyntax>> blocks = [];
        List<AssignmentExpressionSyntax> currentBlock = [];

        foreach (StatementSyntax statement in body.Statements)
        {
            bool isAssignment = statement is ExpressionStatementSyntax expressionStatement
                && expressionStatement.Expression is AssignmentExpressionSyntax assignment
                && assignment.IsKind(SyntaxKind.SimpleAssignmentExpression);

            if (currentBlock.Count > 0
                && (!isAssignment
                    || HasBlankLineBetween(currentBlock[^1], (AssignmentExpressionSyntax)((ExpressionStatementSyntax)statement).Expression)))
            {
                blocks.Add(currentBlock);
                currentBlock = [];
            }

            if (isAssignment)
            {
                currentBlock.Add((AssignmentExpressionSyntax)((ExpressionStatementSyntax)statement).Expression);
            }
        }

        if (currentBlock.Count > 0)
            blocks.Add(currentBlock);

        foreach (List<AssignmentExpressionSyntax> block in blocks)
        {
            if (block.Count < 2)
                continue;

            // Check 1: the assignment operator "=" shares one column.
            int expectedEqualsColumn = GetColumn(text, block[0].OperatorToken.SpanStart);

            foreach (AssignmentExpressionSyntax assignment in block)
            {
                int column = GetColumn(text, assignment.OperatorToken.SpanStart);
                if (column != expectedEqualsColumn)
                {
                    context.ReportDiagnostic(Diagnostic.Create(
                        AssignmentAlignment,
                        assignment.OperatorToken.GetLocation(),
                        GetAssignmentTargetName(assignment.Left)
                        )
                    );
                }
            }

            // Check 2: the first binary operator of the right-hand side (e.g. "??")
            // shares one column within the same block. An operator that wraps onto a
            // later line cannot share a column and leaves the alignment group.
            List<(AssignmentExpressionSyntax Target, SyntaxToken BinaryOperator, int Column)> operatorEntries = [];

            foreach (AssignmentExpressionSyntax assignment in block)
            {
                if (assignment.Right is not BinaryExpressionSyntax binary)
                    continue;

                int operatorLine = constructor.SyntaxTree.GetLineSpan(binary.OperatorToken.Span).StartLinePosition.Line;
                int equalsLine = constructor.SyntaxTree.GetLineSpan(assignment.OperatorToken.Span).StartLinePosition.Line;

                if (operatorLine != equalsLine)
                    continue;

                operatorEntries.Add((
                    assignment,
                    binary.OperatorToken,
                    GetColumn(text, binary.OperatorToken.SpanStart))
                );
            }

            if (operatorEntries.Count >= 2)
            {
                int expectedOperatorColumn = operatorEntries[0].Column;

                foreach ((AssignmentExpressionSyntax target, SyntaxToken binaryOperator, int column) in operatorEntries)
                {
                    if (column != expectedOperatorColumn)
                    {
                        context.ReportDiagnostic(Diagnostic.Create(
                            AssignmentAlignment,
                            binaryOperator.GetLocation(),
                            GetAssignmentTargetName(target.Left)
                            )
                        );
                    }
                }
            }
        }
    }

    private static string GetAssignmentTargetName(ExpressionSyntax left) => left switch
    {
        IdentifierNameSyntax identifier => identifier.Identifier.Text,
        MemberAccessExpressionSyntax memberAccess => memberAccess.Name.Identifier.Text,
        _ => string.Empty
    };

    // ════════════════════════════════════════════════════════════════════════════════
    // CONSECUTIVE BLANK LINES (TKE035)
    // ════════════════════════════════════════════════════════════════════════════════
    private static void AnalyzeConsecutiveBlankLines(SyntaxNodeAnalysisContext context)
    {
        BlockSyntax block = (BlockSyntax)context.Node;
        SyntaxTree tree = block.SyntaxTree;
        string text = tree.ToString();
        var span = tree.GetLineSpan(block.Span);

        int startLine = span.StartLinePosition.Line;
        int endLine = span.EndLinePosition.Line;
        int offset = GetLineOffset(text, startLine);
        int blankRun = 0;

        for (int lineNumber = startLine; lineNumber <= endLine; lineNumber++)
        {
            int lineBreak = text.IndexOf('\n', offset);
            int lineEnd = lineBreak >= 0 ? lineBreak : text.Length;
            string lineText = text.Substring(offset, lineEnd - offset).TrimEnd('\r');

            if (string.IsNullOrWhiteSpace(lineText))
            {
                blankRun++;
                if (blankRun == 2)
                {
                    context.ReportDiagnostic(Diagnostic.Create(
                        ConsecutiveBlankLines,
                        Location.Create(tree, TextSpan.FromBounds(offset, offset + lineText.Length))
                        )
                    );
                }
            }

            else
            {
                blankRun = 0;
            }

            if (lineBreak < 0)
                break;

            offset = lineBreak + 1;
        }
    }

    // ════════════════════════════════════════════════════════════════════════════════
    // GUARD CLAUSE SEPARATION (TKE036)
    // ════════════════════════════════════════════════════════════════════════════════
    private static void AnalyzeGuardClauseSeparation(SyntaxNodeAnalysisContext context)
    {
        IfStatementSyntax ifStatement = (IfStatementSyntax)context.Node;

        if (!IsGuardClause(ifStatement))
            return;

        if (context.Node.Parent is not BlockSyntax block)
            return;

        int index = block.Statements.IndexOf(ifStatement);
        if (index < 0 || index == block.Statements.Count - 1)
            return;

        StatementSyntax next = block.Statements[index + 1];
        if (!HasBlankLineBetween(ifStatement, next))
        {
            context.ReportDiagnostic(Diagnostic.Create(
                GuardClauseSeparation,
                next.GetFirstToken().GetLocation()
                )
            );
        }
    }

    private static bool IsGuardClause(IfStatementSyntax ifStatement)
    {
        StatementSyntax? terminal = ifStatement.Statement switch
        {
            BlockSyntax block => block.Statements.Count > 0 ? block.Statements[^1] : null,
            _ => ifStatement.Statement
        };

        return terminal switch
        {
            ReturnStatementSyntax or ThrowStatementSyntax or BreakStatementSyntax or ContinueStatementSyntax => true,
            _ => false
        };
    }

    // ════════════════════════════════════════════════════════════════════════════════
    // GROUPING SEPARATION (TKE037)
    // ════════════════════════════════════════════════════════════════════════════════
    private static void AnalyzeGroupingSeparation(SyntaxNodeAnalysisContext context)
    {
        switch (context.Node)
        {
            case IfStatementSyntax ifStatement:
                AnalyzeIfElseSeparation(context, ifStatement);
                break;

            case TryStatementSyntax tryStatement:
                AnalyzeTryCatchSeparation(context, tryStatement);
                break;
        }
    }

    private static void AnalyzeIfElseSeparation(SyntaxNodeAnalysisContext context, IfStatementSyntax ifStatement)
    {
        // Only braced if-blocks form a grouping that must be separated from else.
        if (ifStatement.Else is null || ifStatement.Statement is not BlockSyntax ifBlock)
            return;

        SyntaxToken elseToken = ifStatement.Else.GetFirstToken();
        if (!HasBlankLineBetween(ifBlock, elseToken))
        {
            context.ReportDiagnostic(Diagnostic.Create(
                GroupingSeparation,
                elseToken.GetLocation(),
                "if block",
                elseToken.Text
                )
            );
        }
    }

    private static void AnalyzeTryCatchSeparation(SyntaxNodeAnalysisContext context, TryStatementSyntax tryStatement)
    {
        SyntaxNode? previous = tryStatement.Block;
        string previousLabel = "try block";

        foreach (CatchClauseSyntax catchClause in tryStatement.Catches)
        {
            SyntaxToken catchToken = catchClause.GetFirstToken();
            if (!HasBlankLineBetween(previous, catchToken))
            {
                context.ReportDiagnostic(Diagnostic.Create(
                    GroupingSeparation,
                    catchToken.GetLocation(),
                    previousLabel,
                    "catch"
                    )
                );
            }

            previous = catchClause;
            previousLabel = "catch block";
        }

        if (tryStatement.Finally is not null)
        {
            SyntaxToken finallyToken = tryStatement.Finally.GetFirstToken();
            if (!HasBlankLineBetween(previous, finallyToken))
            {
                context.ReportDiagnostic(Diagnostic.Create(
                    GroupingSeparation,
                    finallyToken.GetLocation(),
                    previousLabel,
                    "finally"
                    )
                );
            }
        }
    }

    // ════════════════════════════════════════════════════════════════════════════════
    // ARGUMENT LIST INTEGRITY (TKE038)
    // ════════════════════════════════════════════════════════════════════════════════
    // An argument list is a closed syntactic unit (spec 2.3). Blank lines between
    // simple arguments are violations; the arguments must not be split into pseudo-groups.
    // Exception (user decision): a blank line directly after an argument that ends in a
    // closed block — `)`, `}` or `]` (nested array, initializer, nested call) — separates
    // logical parts of the call and is intentional; it is not flagged.
    private static void AnalyzeArgumentListIntegrity(SyntaxNodeAnalysisContext context)
    {
        ArgumentListSyntax list = (ArgumentListSyntax)context.Node;
        SyntaxTree tree = list.SyntaxTree;

        if (!IsMultiLine(
            tree,
            list.OpenParenToken,
            list.CloseParenToken
            ))
            return;

        SeparatedSyntaxList<ArgumentSyntax> arguments = list.Arguments;

        for (int i = 0; i < arguments.Count - 1; i++)
        {
            ArgumentSyntax previous = arguments[i];
            ArgumentSyntax next = arguments[i + 1];

            if (!HasBlankLineBetween(previous, next))
                continue;

            if (EndsInClosedBlock(previous))
                continue;

            // ═══ A comment line between two arguments is inline documentation, not a
            // ═══ blank-line group split; only a truly empty line counts.
            if (!HasTrulyBlankLineInGap(arguments.GetSeparator(i), next.GetFirstToken()))
                continue;

            context.ReportDiagnostic(Diagnostic.Create(
                ArgumentListIntegrity,
                next.GetFirstToken().GetLocation(),
                GetArgumentLabel(previous)
                )
            );
        }
    }

    private static bool HasTrulyBlankLineInGap(SyntaxToken separator, SyntaxToken nextFirst)
    {
        int consecutive = 0;

        SyntaxTriviaList gap = separator.TrailingTrivia.AddRange(nextFirst.LeadingTrivia);

        foreach (SyntaxTrivia trivia in gap)
        {
            if (trivia.IsKind(SyntaxKind.EndOfLineTrivia))
            {
                consecutive++;

                if (consecutive >= 2)
                    return true;
            }

            else if (!trivia.IsKind(SyntaxKind.WhitespaceTrivia))
            {
                consecutive = 0;
            }
        }

        return false;
    }

    private static bool EndsInClosedBlock(ArgumentSyntax argument)
    {
        SyntaxToken lastToken = argument.GetLastToken();

        return lastToken.IsKind(SyntaxKind.CloseParenToken)
            || lastToken.IsKind(SyntaxKind.CloseBraceToken)
            || lastToken.IsKind(SyntaxKind.CloseBracketToken);
    }

    private static string GetArgumentLabel(ArgumentSyntax argument)
    {
        string text = argument.ToString();
        int lineBreak = text.IndexOfAny(['\n', '\r']);
        if (lineBreak >= 0)
            text = text.Substring(0, lineBreak);

        return text.Trim();
    }

    // ════════════════════════════════════════════════════════════════════════════════
    // EXCEPTION FORMATTING (TKE039)
    // ════════════════════════════════════════════════════════════════════════════════
    private static void AnalyzeExceptionFormatting(SyntaxNodeAnalysisContext context)
    {
        ObjectCreationExpressionSyntax creation = (ObjectCreationExpressionSyntax)context.Node;

        // Only exception types take part (their name ends with "Exception").
        if (!creation.Type.ToString().EndsWith("Exception", StringComparison.Ordinal))
            return;

        // Only single-line creations violate the convention; multi-line ones are correct.
        SyntaxTree tree = creation.SyntaxTree;
        int startLine = tree.GetLineSpan(creation.Span).StartLinePosition.Line;
        int endLine = tree.GetLineSpan(creation.Span).EndLinePosition.Line;
        if (startLine != endLine)
            return;

        // Only when at least one argument is a string literal or an interpolated string.
        if (creation.ArgumentList is null)
            return;

        foreach (ArgumentSyntax argument in creation.ArgumentList.Arguments)
        {
            if (argument.Expression.IsKind(SyntaxKind.StringLiteralExpression)
                || argument.Expression.IsKind(SyntaxKind.InterpolatedStringExpression))
            {
                context.ReportDiagnostic(Diagnostic.Create(ExceptionFormatting, creation.GetLocation()));

                return;
            }
        }
    }

    // ════════════════════════════════════════════════════════════════════════════════
    // RETURN SPACING (TKE040)
    // ════════════════════════════════════════════════════════════════════════════════
    // A return statement closes the preceding processing and must be visually separated
    // from it by exactly one blank line (spec 2.5).
    private static void AnalyzeReturnSpacing(SyntaxNodeAnalysisContext context)
    {
        ReturnStatementSyntax returnStatement = (ReturnStatementSyntax)context.Node;

        // Only block-level returns take part; guard clauses inside if-statements do not.
        if (returnStatement.Parent is not BlockSyntax block)
            return;

        int index = block.Statements.IndexOf(returnStatement);
        if (index <= 0)
            return;

        StatementSyntax previous = block.Statements[index - 1];
        if (HasBlankLineBetween(previous, returnStatement))
            return;

        context.ReportDiagnostic(Diagnostic.Create(
            ReturnSpacing,
            returnStatement.GetFirstToken().GetLocation()
            )
        );
    }

    // ════════════════════════════════════════════════════════════════════════════════
    // MULTILINE THRESHOLD (TKE041)
    // ════════════════════════════════════════════════════════════════════════════════
    // From three arguments (invocations, object creations) and three parameters
    // (method/constructor declarations) on, the list must be split across multiple
    // lines (spec 2.6 and 2.7). Two items stay single-line when the expression is short.
    private static void AnalyzeMultilineThreshold(SyntaxNodeAnalysisContext context)
    {
        SyntaxTree tree = context.Node.SyntaxTree;

        switch (context.Node)
        {
            case InvocationExpressionSyntax invocation:
                if (IsWithinAttribute(invocation))
                    return;

                if (invocation.ArgumentList is null
                    || invocation.ArgumentList.Arguments.Count < 3
                    || IsMultiLine(
                        tree,
                        invocation.ArgumentList.OpenParenToken,
                        invocation.ArgumentList.CloseParenToken
                        ))
                {
                    return;
                }

                context.ReportDiagnostic(Diagnostic.Create(
                    MultilineThreshold,
                    invocation.GetLocation(),
                    invocation.Expression.ToString(),
                    invocation.ArgumentList.Arguments.Count
                    )
                );

                return;

            case ObjectCreationExpressionSyntax creation:
                if (IsWithinAttribute(creation))
                    return;

                if (creation.ArgumentList is null
                    || creation.ArgumentList.Arguments.Count < 3
                    || IsMultiLine(
                        tree,
                        creation.ArgumentList.OpenParenToken,
                        creation.ArgumentList.CloseParenToken
                        ))
                {
                    return;
                }

                context.ReportDiagnostic(Diagnostic.Create(
                    MultilineThreshold,
                    creation.GetLocation(),
                    creation.Type.ToString(),
                    creation.ArgumentList.Arguments.Count
                    )
                );

                return;

            case ParameterListSyntax parameterList:
                // Lambda and anonymous method parameter lists are not declarations.
                if (parameterList.Parent is LambdaExpressionSyntax or AnonymousMethodExpressionSyntax)
                    return;

                if (parameterList.Parent is not (MethodDeclarationSyntax or ConstructorDeclarationSyntax or LocalFunctionStatementSyntax or DelegateDeclarationSyntax))
                    return;

                if (parameterList.Parameters.Count < 3
                    || IsMultiLine(
                        tree,
                        parameterList.OpenParenToken,
                        parameterList.CloseParenToken
                        ))
                {
                    return;
                }

                context.ReportDiagnostic(Diagnostic.Create(
                    MultilineThreshold,
                    parameterList.GetLocation(),
                    DescribeParameterOwner(parameterList.Parent),
                    parameterList.Parameters.Count
                    )
                );

                return;
        }
    }

    private static bool IsWithinAttribute(SyntaxNode node)
    {
        SyntaxNode? current = node.Parent;

        while (current is not null)
        {
            if (current is AttributeSyntax or AttributeArgumentListSyntax)
                return true;

            current = current.Parent;
        }

        return false;
    }

    private static string DescribeParameterOwner(SyntaxNode owner) => owner switch
    {
        ConstructorDeclarationSyntax => "constructor",
        MethodDeclarationSyntax method => "method '" + method.Identifier.Text + "'",
        LocalFunctionStatementSyntax local => "local function '" + local.Identifier.Text + "'",
        _ => "declaration"
    };

    // ════════════════════════════════════════════════════════════════════════════════
    // COMMA SPACING (TKE042)
    // ════════════════════════════════════════════════════════════════════════════════
    // Exactly one space must follow a comma (or the comma must end the line), and no
    // space may precede it (spec 4.1 and 4.3). Every comma token of the tree is checked.
    private static void AnalyzeCommaSpacing(SyntaxTreeAnalysisContext context)
    {
        SyntaxToken[] tokens = [.. context.Tree.GetRoot().DescendantTokens()];

        for (int index = 0; index < tokens.Length; index++)
        {
            SyntaxToken token = tokens[index];

            if (!token.IsKind(SyntaxKind.CommaToken))
                continue;

            // ═══ Space before the comma. A line break before the comma means the
            // ═══ preceding whitespace is indentation (e.g. a leading comma on its own
            // ═══ line), which is structural — only same-line spacing counts.
            string before = (index > 0 ? tokens[index - 1].TrailingTrivia.ToString() : string.Empty)
                + token.LeadingTrivia.ToString();

            if (before.Length > 0
                && !before.Contains('\n')
                && (before[^1] == ' ' || before[^1] == '\t'))
            {
                context.ReportDiagnostic(Diagnostic.Create(CommaSpacing, token.GetLocation()));
                continue;
            }

            // ═══ Spacing after the comma: one space, end of line, or a comment.
            // ═══ A completely empty gap is a violation unless the comma directly
            // ═══ precedes a closing bracket (trailing comma before ")").
            string after = token.TrailingTrivia.ToString()
                + (index + 1 < tokens.Length ? tokens[index + 1].LeadingTrivia.ToString() : string.Empty);

            bool nextIsCloser = index + 1 < tokens.Length
                && tokens[index + 1].Text is ")" or "]" or "}" or ">";

            if (!IsValidCommaSpacingAfter(after, nextIsCloser))
            {
                context.ReportDiagnostic(Diagnostic.Create(CommaSpacing, token.GetLocation()));
            }
        }
    }

    private static bool IsValidCommaSpacingAfter(string after, bool nextIsCloser)
    {
        if (after == " ")
            return true;

        if (after.Length == 0)
            return nextIsCloser;

        string normalized = after.Replace("\r", string.Empty);

        // The comma ends the line and the next element starts indented on the next line.
        if (normalized.StartsWith('\n'))
            return true;

        // A comment directly behind the single separating space is allowed.
        return normalized.StartsWith(" ")
            && normalized.Contains('\n')
            && (normalized.Contains("//") || normalized.Contains("/*"));
    }

    // ════════════════════════════════════════════════════════════════════════════════
    // SENTENCE SPACING (TKE043)
    // ════════════════════════════════════════════════════════════════════════════════
    // Inside comments, a sentence period must be followed by a space. Member access
    // chains (request.SourceUnit.Content) and generic markup are excluded by a
    // conservative heuristic: only single-period word joins with a lower-case prefix,
    // an upper-case suffix, no parenthesis behind, and outside of markup tags.
    private static void AnalyzeSentenceSpacing(SyntaxTreeAnalysisContext context)
    {
        SyntaxTree tree = context.Tree;
        string text = tree.ToString();

        foreach (SyntaxToken token in tree.GetRoot().DescendantTokens())
        {
            foreach (SyntaxTrivia trivia in token.LeadingTrivia.Concat(token.TrailingTrivia))
            {
                if (!trivia.IsKind(SyntaxKind.SingleLineCommentTrivia)
                    && !trivia.IsKind(SyntaxKind.MultiLineCommentTrivia)
                    && !trivia.IsKind(SyntaxKind.SingleLineDocumentationCommentTrivia)
                    && !trivia.IsKind(SyntaxKind.MultiLineDocumentationCommentTrivia))
                {
                    continue;
                }

                string commentText = trivia.ToString();
                int triviaStart = trivia.SpanStart;

                for (int i = 1; i < commentText.Length - 1; i++)
                {
                    if (commentText[i] != '.'
                        || !char.IsLetter(commentText[i - 1])
                        || !char.IsLetter(commentText[i + 1]))
                    {
                        continue;
                    }

                    // Skip member chains: the joined word must contain exactly one period.
                    int wordStart = i;
                    while (wordStart > 0 && !char.IsWhiteSpace(commentText[wordStart - 1]))
                        wordStart--;

                    int wordEnd = i;
                    while (wordEnd < commentText.Length && !char.IsWhiteSpace(commentText[wordEnd]))
                        wordEnd++;

                    string word = commentText.Substring(wordStart, wordEnd - wordStart);
                    if (word.Count(c => c == '.') != 1)
                        continue;

                    // Skip markup regions such as <see cref="..."/>.
                    int tagOpen = commentText.LastIndexOf('<', i);
                    int tagClose = commentText.IndexOf('>', i);
                    if (tagOpen >= 0 && tagClose > i && tagOpen < i)
                        continue;

                    // Skip call-like joins such as logger.Debug("message"): a parenthesis
                    // directly behind the upper-case segment means method access, not a
                    // sentence join.
                    int parenIndex = commentText.IndexOf('(', i);
                    if (parenIndex > i
                        && parenIndex < wordEnd
                        && !commentText.Substring(i + 1, parenIndex - i - 1).Contains(' '))
                    {
                        continue;
                    }

                    int absolute = triviaStart + i;
                    context.ReportDiagnostic(Diagnostic.Create(
                        SentenceSpacing,
                        Location.Create(tree, TextSpan.FromBounds(absolute, absolute + 1))
                        )
                    );

                    break;
                }
            }
        }
    }

    // ════════════════════════════════════════════════════════════════════════════════
    // STATEMENT INDENTATION (TKE044)
    // ════════════════════════════════════════════════════════════════════════════════
    // The first token of every statement inside a block must stand at the column that
    // follows from the actual syntax nesting (spec 2.8). Broken or incomplete manual
    // indentation must be detectable so it can be corrected.
    private static void AnalyzeStatementIndentation(SyntaxNodeAnalysisContext context)
    {
        BlockSyntax block = (BlockSyntax)context.Node;
        SyntaxTree tree = block.SyntaxTree;
        string text = tree.ToString();

        foreach (StatementSyntax statement in CollectCheckedStatements(block))
        {
            SyntaxToken firstToken = statement.GetFirstToken();

            // ═══ Phase 9: a control-flow body that is glued to its condition (for
            // ═══ example "if (x)return y;") must move onto its own line. The first
            // ═══ statement of a block must not share the opening-brace line.
            int lineStart = GetLineStart(text, firstToken.SpanStart);
            bool startsOwnLine = string.IsNullOrWhiteSpace(text.Substring(lineStart, firstToken.SpanStart - lineStart));

            if (!startsOwnLine && !MustStartOwnLine(statement, block))
                continue;

            // Preprocessor regions are skipped; their indentation is directive-driven.
            bool hasDirective = false;
            foreach (SyntaxTrivia trivia in firstToken.LeadingTrivia)
            {
                if (trivia.IsDirective || trivia.IsKind(SyntaxKind.DisabledTextTrivia))
                {
                    hasDirective = true;
                    break;
                }
            }

            if (hasDirective)
                continue;

            int? expected = ComputeExpectedIndentation(statement);
            if (expected is null)
                continue;

            int actual = GetColumn(text, firstToken.SpanStart);

            if (actual != expected.Value)
            {
                context.ReportDiagnostic(Diagnostic.Create(
                    Indentation,
                    firstToken.GetLocation(),
                    statement.GetType().Name.Replace("StatementSyntax", string.Empty),
                    actual,
                    expected.Value
                    )
                );
            }
        }
    }

    // ═══ Phase 9.1/9.2 and 10.2: statements that must start their own line even when
    // ═══ they are currently glued to the preceding token.
    private static bool MustStartOwnLine(StatementSyntax statement, BlockSyntax block)
    {
        // ═══ An else-if chain keeps its if on the else line; that is valid style.
        if (statement.Parent is ElseClauseSyntax && statement is IfStatementSyntax)
            return false;

        // ═══ Control-flow bodies (if/else/loops/try/switch) sit below their condition.
        if (statement.Parent is IfStatementSyntax
            or ElseClauseSyntax
            or ForStatementSyntax
            or ForEachStatementSyntax
            or ForEachVariableStatementSyntax
            or WhileStatementSyntax
            or DoStatementSyntax
            or LockStatementSyntax
            or UsingStatementSyntax
            or FixedStatementSyntax
            or TryStatementSyntax
            or SwitchSectionSyntax)
        {
            return true;
        }

        // ═══ The first statement of a block must not share the opening-brace line.
        if (statement.Parent == block
            && block.Statements.Count > 0
            && ReferenceEquals(block.Statements[0], statement))
        {
            SyntaxTree tree = block.SyntaxTree;

            int braceLine = tree.GetLineSpan(block.OpenBraceToken.Span).StartLinePosition.Line;
            int statementLine = tree.GetLineSpan(statement.Span).StartLinePosition.Line;

            return braceLine == statementLine;
        }

        return false;
    }

    // ═══ Collects the block's direct statements plus all control-flow bodies that sit
    // ═══ directly inside their container (not inside a block of their own) and all
    // ═══ switch-section statements. Statements inside nested blocks are checked when
    // ═══ those blocks are visited.
    private static IEnumerable<StatementSyntax> CollectCheckedStatements(BlockSyntax block)
    {
        foreach (StatementSyntax statement in block.Statements)
        {
            yield return statement;

            foreach (StatementSyntax glued in GetGluedBodies(statement))
                yield return glued;

            if (statement is SwitchStatementSyntax switchStatement)
            {
                foreach (SwitchSectionSyntax section in switchStatement.Sections)
                {
                    foreach (StatementSyntax sectionStatement in section.Statements)
                    {
                        yield return sectionStatement;

                        foreach (StatementSyntax glued in GetGluedBodies(sectionStatement))
                            yield return glued;
                    }
                }
            }
        }
    }

    private static IEnumerable<StatementSyntax> GetGluedBodies(StatementSyntax statement)
    {
        if (statement is IfStatementSyntax ifStatement)
        {
            foreach (StatementSyntax body in CollectEmbeddedChain(ifStatement.Statement))
                yield return body;

            if (ifStatement.Else is not null)
            {
                foreach (StatementSyntax body in CollectEmbeddedChain(ifStatement.Else.Statement))
                    yield return body;
            }

            yield break;
        }

        // ═══ The chain starts at the embedded child, not at the statement itself —
        // ═══ the statement is already checked as a direct block statement.
        foreach (StatementSyntax body in CollectEmbeddedChain(GetEmbeddedStatement(statement)))
            yield return body;
    }

    // ═══ Walks the embedded-statement chain until a block or the end is reached.
    private static IEnumerable<StatementSyntax> CollectEmbeddedChain(StatementSyntax? candidate)
    {
        while (candidate is not null)
        {
            if (candidate is BlockSyntax)
                yield break;

            yield return candidate;
            candidate = GetEmbeddedStatement(candidate);
        }
    }

    private static StatementSyntax? GetEmbeddedStatement(SyntaxNode? container) => container switch
    {
        IfStatementSyntax ifStatement => ifStatement.Statement,
        ElseClauseSyntax elseClause => elseClause.Statement,
        WhileStatementSyntax whileStatement => whileStatement.Statement,
        DoStatementSyntax doStatement => doStatement.Statement,
        LockStatementSyntax lockStatement => lockStatement.Statement,
        UsingStatementSyntax usingStatement => usingStatement.Statement,
        FixedStatementSyntax fixedStatement => fixedStatement.Statement,
        ForStatementSyntax forStatement => forStatement.Statement,
        ForEachStatementSyntax forEachStatement => forEachStatement.Statement,
        ForEachVariableStatementSyntax forEachVariableStatement => forEachVariableStatement.Statement,
        _ => null
    };

    // Resolves the structural owner (type, method, accessor, local function) of a block.
    // A lambda body uses its own opening brace as base: statements nest one level
    // inside it, and anything deeper inside the lambda nests below that base.
    private static int? GetOwnerBaseColumn(BlockSyntax block)
    {
        string text = block.SyntaxTree.ToString();

        if (block.Parent is LambdaExpressionSyntax or AnonymousMethodExpressionSyntax)
            return GetColumn(text, block.OpenBraceToken.SpanStart);

        SyntaxNode? current = block.Parent;

        while (current is not null)
        {
            if (IsIndentationOwner(current))
                return GetFirstTokenColumn(current);

            // ═══ A lambda body block becomes the structural base for everything
            // ═══ nested inside it.
            if (current is BlockSyntax { Parent: LambdaExpressionSyntax or AnonymousMethodExpressionSyntax } lambdaBody)
                return GetColumn(text, lambdaBody.OpenBraceToken.SpanStart);

            current = current.Parent;
        }

        return null;
    }

    private static bool IsIndentationOwner(SyntaxNode node) => node switch
    {
        ClassDeclarationSyntax or StructDeclarationSyntax
            or InterfaceDeclarationSyntax or RecordDeclarationSyntax
            or MethodDeclarationSyntax or ConstructorDeclarationSyntax
            or DestructorDeclarationSyntax
            or LocalFunctionStatementSyntax or OperatorDeclarationSyntax
            or ConversionOperatorDeclarationSyntax or AccessorDeclarationSyntax => true,
        _ => false
    };

    // Control-flow containers that add one indentation level. Catch/finally clauses and
    // else clauses do not add levels because their blocks align with try/if. An if that
    // sits inside an else clause (else-if chain) continues the outer if and also does
    // not add a level.
    private static int GetControlFlowLevel(StatementSyntax statement)
    {
        int level = 0;
        SyntaxNode? current = statement.Parent;

        while (current is not null && !IsIndentationOwner(current))
        {
            bool isElseIfContinuation = current is IfStatementSyntax && current.Parent is ElseClauseSyntax;

            if (!isElseIfContinuation
                && current is IfStatementSyntax
                    or ForStatementSyntax
                    or ForEachStatementSyntax
                    or ForEachVariableStatementSyntax
                    or WhileStatementSyntax
                    or DoStatementSyntax
                    or LockStatementSyntax
                    or UsingStatementSyntax
                    or FixedStatementSyntax
                    or CheckedStatementSyntax
                    or TryStatementSyntax
                    or SwitchStatementSyntax
                    or SwitchSectionSyntax)
            {
                level++;
            }

            current = current.Parent;
        }

        return level;
    }

    private static int GetFirstTokenColumn(SyntaxNode node)
    {
        string text = node.SyntaxTree.ToString();

        return GetColumn(text, node.GetFirstToken().SpanStart);
    }

    // ════════════════════════════════════════════════════════════════════════════════
    // BLOCK BRACES (TKE045)
    // ════════════════════════════════════════════════════════════════════════════════
    // Phase 10.2: a block's opening and closing braces stand on their own line at the
    // column of the construct that owns the block. Lambda bodies are excluded because
    // their brace placement follows the lambda, not a declaration. Braces ({}),
    // parentheses () and brackets [] are distinguished through the syntax nodes — the
    // check never counts parenthesis characters (phase 10.1).
    private static void AnalyzeBlockBraces(SyntaxNodeAnalysisContext context)
    {
        BlockSyntax block = (BlockSyntax)context.Node;

        // ═══ Lambda and anonymous method bodies keep their lambda-relative placement.
        if (block.Parent is LambdaExpressionSyntax or AnonymousMethodExpressionSyntax)
            return;

        SyntaxNode? owner = GetBraceOwner(block);
        if (owner is null)
            return;

        string text = block.SyntaxTree.ToString();
        SyntaxTree tree = block.SyntaxTree;
        int ownerColumn = GetFirstTokenColumn(owner);

        AnalyzeBraceLinePlacement(
            context,
            tree,
            text,
            block.OpenBraceToken,
            ownerColumn
            );
        AnalyzeBraceLinePlacement(
            context,
            tree,
            text,
            block.CloseBraceToken,
            ownerColumn
            );
    }

    private static void AnalyzeBraceLinePlacement(
        SyntaxNodeAnalysisContext context,
        SyntaxTree                tree,
        string                    text,
        SyntaxToken               brace,
        int                       ownerColumn
        )
    {
        int braceLine = tree.GetLineSpan(brace.Span).StartLinePosition.Line;
        int lineStart = GetLineStart(text, brace.SpanStart);
        bool onOwnLine = string.IsNullOrWhiteSpace(text.Substring(lineStart, brace.SpanStart - lineStart));
        int braceColumn = GetColumn(text, brace.SpanStart);

        if (!onOwnLine || braceColumn != ownerColumn)
        {
            context.ReportDiagnostic(Diagnostic.Create(BlockBraces, brace.GetLocation()));
        }
    }

    // ═══ The construct whose braces must align: the direct owner of the block.
    // ═══ An if that continues an else chain ("else if") is owned by the else clause,
    // ═══ because the chain shares one brace column.
    private static SyntaxNode? GetBraceOwner(BlockSyntax block)
    {
        SyntaxNode? owner = block.Parent switch
        {
            IfStatementSyntax ifStatement => ifStatement,
            ElseClauseSyntax elseClause => elseClause,
            ForStatementSyntax or ForEachStatementSyntax or ForEachVariableStatementSyntax
                or WhileStatementSyntax or DoStatementSyntax
                or LockStatementSyntax or UsingStatementSyntax or FixedStatementSyntax
                or CheckedStatementSyntax or TryStatementSyntax
                or SwitchStatementSyntax => block.Parent,
            CatchClauseSyntax catchClause => catchClause,
            FinallyClauseSyntax finallyClause => finallyClause,
            MethodDeclarationSyntax or ConstructorDeclarationSyntax or DestructorDeclarationSyntax
                or LocalFunctionStatementSyntax or OperatorDeclarationSyntax
                or ConversionOperatorDeclarationSyntax or AccessorDeclarationSyntax
                or ClassDeclarationSyntax or StructDeclarationSyntax or InterfaceDeclarationSyntax
                or RecordDeclarationSyntax => block.Parent,
            _ => null
        };

        if (owner is IfStatementSyntax { Parent: ElseClauseSyntax } elseIfStatement)
            return elseIfStatement.Parent;

        return owner;
    }

    // ════════════════════════════════════════════════════════════════════════════════
    // USING ORDER (TKE046)
    // ════════════════════════════════════════════════════════════════════════════════
    // The using block follows the documented order: System, then Microsoft, then
    // third-party providers (each root namespace its own group), then the engine
    // layers from API to Root (each project its own group), then aliases. Directives
    // inside a group are alphabetical; between groups stands exactly one blank line.
    private static void AnalyzeUsingOrder(SyntaxNodeAnalysisContext context)
    {
        SyntaxList<UsingDirectiveSyntax> usings = context.Node switch
        {
            CompilationUnitSyntax compilationUnit => compilationUnit.Usings,
            NamespaceDeclarationSyntax namespaceDeclaration => namespaceDeclaration.Usings,
            _ => default
        };

        if (usings.Count < 2)
            return;

        SyntaxTree tree = context.Node.SyntaxTree;

        List<(UsingDirectiveSyntax Directive, int Order, string Group, string Key)> classified = [];

        foreach (UsingDirectiveSyntax directive in usings)
        {
            (int Order, string Group, string Key) classification = ClassifyUsingDirective(directive);
            classified.Add((directive, classification.Order, classification.Group, classification.Key));
        }

        // ═══ 1. Group order and 2. alphabetical order inside the group.
        Dictionary<(int, string), string> lastKeyPerGroup = [];

        for (int i = 0; i < classified.Count; i++)
        {
            (UsingDirectiveSyntax directive, int order, string group, string key) = classified[i];

            if (i > 0 && order < classified[i - 1].Order)
            {
                context.ReportDiagnostic(Diagnostic.Create(
                    UsingOrder,
                    directive.GetLocation(),
                    directive.ToString(),
                    "it belongs to a group that must come before an earlier group"
                    )
                );
            }

            if (lastKeyPerGroup.TryGetValue((order, group), out string? previousKey)
                && string.CompareOrdinal(key, previousKey) < 0)
            {
                context.ReportDiagnostic(Diagnostic.Create(
                    UsingOrder,
                    directive.GetLocation(),
                    directive.ToString(),
                    "it breaks the alphabetical order of its group"
                    )
                );
            }

            lastKeyPerGroup[(order, group)] = key;
        }

        // ═══ 3. Blank lines: exactly one between groups, none inside a group.
        for (int i = 1; i < classified.Count; i++)
        {
            bool sameGroup = classified[i].Order == classified[i - 1].Order
                && classified[i].Group == classified[i - 1].Group;

            int previousEndLine = tree.GetLineSpan(classified[i - 1].Directive.Span).EndLinePosition.Line;
            int nextStartLine = tree.GetLineSpan(classified[i].Directive.Span).StartLinePosition.Line;
            int lineGap = nextStartLine - previousEndLine;

            if (sameGroup && lineGap >= 2)
            {
                context.ReportDiagnostic(Diagnostic.Create(
                    UsingOrder,
                    classified[i].Directive.GetLocation(),
                    classified[i].Directive.ToString(),
                    "it continues its group but a blank line separates it from the previous directive"
                    )
                );
            }

            else if (!sameGroup && lineGap == 1)
            {
                context.ReportDiagnostic(Diagnostic.Create(
                    UsingOrder,
                    classified[i].Directive.GetLocation(),
                    classified[i].Directive.ToString(),
                    "it starts a new group but no blank line separates the two groups"
                    )
                );
            }

            else if (!sameGroup && lineGap > 2)
            {
                context.ReportDiagnostic(Diagnostic.Create(
                    UsingOrder,
                    classified[i].Directive.GetLocation(),
                    classified[i].Directive.ToString(),
                    "it starts a new group but more than one blank line separates the groups"
                    )
                );
            }
        }
    }

    // ════════════════════════════════════════════════════════════════════════════════
    // HELPER METHODS
    // ════════════════════════════════════════════════════════════════════════════════
    private static bool HasBlankLineBetween(SyntaxNode previous, SyntaxNode next)
    {
        int previousEndLine = previous.SyntaxTree.GetLineSpan(previous.Span).EndLinePosition.Line;
        int nextStartLine = next.SyntaxTree.GetLineSpan(next.Span).StartLinePosition.Line;

        return nextStartLine - previousEndLine >= 2;
    }

    private static bool HasBlankLineBetween(SyntaxNode previous, SyntaxToken nextToken)
    {
        int previousEndLine = previous.SyntaxTree.GetLineSpan(previous.Span).EndLinePosition.Line;
        int nextStartLine = previous.SyntaxTree.GetLineSpan(nextToken.Span).StartLinePosition.Line;

        return nextStartLine - previousEndLine >= 2;
    }

    private static int GetLineStart(string text, int position)
    {
        if (position <= 0)
            return 0;

        int lineBreak = text.LastIndexOf('\n', position - 1);

        return lineBreak + 1;
    }

    private static int GetColumn(string text, int position)
        => position - GetLineStart(text, position);

    private static int GetLineOffset(string text, int lineNumber)
    {
        int offset = 0;

        for (int current = 0; current < lineNumber; current++)
        {
            int lineBreak = text.IndexOf('\n', offset);
            if (lineBreak < 0)
                break;

            offset = lineBreak + 1;
        }

        return offset;
    }
}
