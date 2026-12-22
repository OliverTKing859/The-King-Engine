using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Text;

namespace TKingEngine.Keeper;

/// <summary>
///     Enforces the documented TKingEngine class architecture and formatting hard rules
///     ("Code Architektur" and "Code Formatierung"). All diagnostics use <see cref="DiagnosticSeverity.Info"/>
///     so they surface as green squiggles in the editor without ever blocking the build.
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

    private const string Category = "Architecture.CodeStructure";

    private static readonly DiagnosticDescriptor MemberOrder = new(
        MemberOrderRuleId,
        "Class members must follow the documented hierarchy",
        "Member '{0}' violates the documented class hierarchy: '{1}' declared after '{2}'",
        Category,
        DiagnosticSeverity.Info,
        isEnabledByDefault: true
    );

    private static readonly DiagnosticDescriptor ClosingParenthesis = new(
        ClosingParenthesisRuleId,
        "Closing parenthesis of a multi-line list must stand on its own line",
        "Closing parenthesis must be placed on a separate line (aligned with the first parameter in definitions)",
        Category,
        DiagnosticSeverity.Info,
        isEnabledByDefault: true
    );

    private static readonly DiagnosticDescriptor ParameterAlignment = new(
        ParameterAlignmentRuleId,
        "Parameters of a multi-line parameter list must be vertically aligned",
        "Parameter '{0}' is not vertically aligned with the first parameter",
        Category,
        DiagnosticSeverity.Info,
        isEnabledByDefault: true
    );

    private static readonly DiagnosticDescriptor FieldAlignment = new(
        FieldAlignmentRuleId,
        "Fields of one declaration block must be vertically aligned",
        "Field '{0}' is not vertically aligned with the fields of its declaration block",
        Category,
        DiagnosticSeverity.Info,
        isEnabledByDefault: true
    );

    private static readonly DiagnosticDescriptor AssignmentAlignment = new(
        AssignmentAlignmentRuleId,
        "Consecutive constructor assignments must be vertically aligned",
        "Assignment to '{0}' is not vertically aligned with the surrounding assignments",
        Category,
        DiagnosticSeverity.Info,
        isEnabledByDefault: true
    );

    private static readonly DiagnosticDescriptor ConsecutiveBlankLines = new(
        BlankLineRuleId,
        "Multiple consecutive blank lines must not be used",
        "Remove the consecutive blank lines; a single blank line separates logical steps",
        Category,
        DiagnosticSeverity.Info,
        isEnabledByDefault: true
    );

    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics
        => ImmutableArray.Create(
            MemberOrder,
            ClosingParenthesis,
            ParameterAlignment,
            FieldAlignment,
            AssignmentAlignment,
            ConsecutiveBlankLines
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
            SyntaxKind.StructDeclaration);

        context.RegisterSyntaxNodeAction(AnalyzeParameterList, SyntaxKind.ParameterList);
        context.RegisterSyntaxNodeAction(AnalyzeArgumentList, SyntaxKind.ArgumentList);
        context.RegisterSyntaxNodeAction(AnalyzeFieldBlock, SyntaxKind.FieldDeclaration);
        context.RegisterSyntaxNodeAction(AnalyzeConstructorAssignments, SyntaxKind.ConstructorDeclaration);
        context.RegisterSyntaxNodeAction(AnalyzeConsecutiveBlankLines, SyntaxKind.Block);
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
                    highestName));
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
                return 1;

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
                return 4;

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

    private static string CategoryName(int category) => category switch
    {
        0 => "fields",
        1 => "properties",
        2 => "events",
        3 => "the constructor",
        _ => "methods"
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

        if (!IsMultiLine(tree, list.OpenParenToken, list.CloseParenToken))
            return;

        int? firstParameterPosition = list.Parameters.Count > 0
            ? list.Parameters[0].GetFirstToken().SpanStart
            : null;

        AnalyzeClosingParenthesis(context, tree, list.CloseParenToken, firstParameterPosition);

        if (list.Parameters.Count < 2)
            return;

        string text = tree.ToString();
        int? expectedColumn = null;

        foreach (ParameterSyntax parameter in list.Parameters)
        {
            int column = GetColumn(text, parameter.GetFirstToken().SpanStart);

            if (expectedColumn is null)
            {
                expectedColumn = column;
            }
            else if (column != expectedColumn.Value)
            {
                context.ReportDiagnostic(Diagnostic.Create(
                    ParameterAlignment,
                    parameter.Identifier.GetLocation(),
                    parameter.Identifier.Text));

                return;
            }
        }
    }

    private static void AnalyzeArgumentList(SyntaxNodeAnalysisContext context)
    {
        ArgumentListSyntax list = (ArgumentListSyntax)context.Node;
        SyntaxTree tree = list.SyntaxTree;

        if (!IsMultiLine(tree, list.OpenParenToken, list.CloseParenToken))
            return;

        AnalyzeClosingParenthesis(context, tree, list.CloseParenToken, firstItemPosition: null);
    }

    private static void AnalyzeClosingParenthesis(
        SyntaxNodeAnalysisContext context,
        SyntaxTree tree,
        SyntaxToken closeParen,
        int? firstItemPosition)
    {
        // The closing parenthesis must be the first non-whitespace character on its line.
        string text = tree.ToString();
        int closeStart = closeParen.SpanStart;
        int lineStart = GetLineStart(text, closeStart);
        string beforeParenthesis = text.Substring(lineStart, closeStart - lineStart);

        if (!string.IsNullOrWhiteSpace(beforeParenthesis))
        {
            context.ReportDiagnostic(Diagnostic.Create(ClosingParenthesis, closeParen.GetLocation()));
        }

        // Definition alignment: the closing parenthesis stands in the column of the first parameter.
        if (firstItemPosition is int position)
        {
            int firstColumn = GetColumn(text, position);
            int closeColumn = GetColumn(text, closeStart);

            if (firstColumn != closeColumn)
            {
                context.ReportDiagnostic(Diagnostic.Create(ClosingParenthesis, closeParen.GetLocation()));
            }
        }
    }

    private static bool IsMultiLine(SyntaxTree tree, SyntaxToken openParen, SyntaxToken closeParen)
    {
        var openLine = tree.GetLineSpan(openParen.Span).StartLinePosition;
        var closeLine = tree.GetLineSpan(closeParen.Span).StartLinePosition;
        return openLine.Line != closeLine.Line;
    }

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
                    declarator.Identifier.Text));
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
        StatementSyntax? previous = null;
        int? expectedColumn = null;

        foreach (StatementSyntax statement in body.Statements)
        {
            if (previous is not null && HasBlankLineBetween(previous, statement))
            {
                expectedColumn = null;
            }

            if (statement is ExpressionStatementSyntax expressionStatement
                && expressionStatement.Expression is AssignmentExpressionSyntax assignment
                && assignment.IsKind(SyntaxKind.SimpleAssignmentExpression))
            {
                int column = GetColumn(text, assignment.OperatorToken.SpanStart);

                if (expectedColumn is null)
                {
                    expectedColumn = column;
                }
                else if (column != expectedColumn.Value)
                {
                    context.ReportDiagnostic(Diagnostic.Create(
                        AssignmentAlignment,
                        assignment.OperatorToken.GetLocation(),
                        GetAssignmentTargetName(assignment.Left)));
                }
            }
            else
            {
                expectedColumn = null;
            }

            previous = statement;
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
                        Location.Create(tree, TextSpan.FromBounds(offset, offset + lineText.Length))));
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
    // HELPER METHODS
    // ════════════════════════════════════════════════════════════════════════════════
    private static bool HasBlankLineBetween(SyntaxNode previous, SyntaxNode next)
    {
        int previousEndLine = previous.SyntaxTree.GetLineSpan(previous.Span).EndLinePosition.Line;
        int nextStartLine = next.SyntaxTree.GetLineSpan(next.Span).StartLinePosition.Line;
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
