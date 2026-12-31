using System.Collections.Immutable;
using System.Composition;
using System.Threading;
using System.Threading.Tasks;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.CodeActions;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.Text;

namespace TKingEngine.Keeper;

/// <summary>
///     Automates the TKingEngine formatting hard rules (TKE030–TKE046). Every diagnostic
///     of the <see cref="CodeArchitectureAnalyzer"/> receives a deterministic, syntax-based
///     code fix so the conventions can be applied automatically in the IDE
///     (single fix, fix-in-file, fix-in-solution) and re-applied without further changes.
/// </summary>
[ExportCodeFixProvider(LanguageNames.CSharp, Name = nameof(CodeArchitectureCodeFixer))]
[Shared]
public sealed class CodeArchitectureCodeFixer : CodeFixProvider
{
    /// <summary>The set of diagnostics this provider can fix.</summary>
    public override ImmutableArray<string> FixableDiagnosticIds =>
    [
        CodeArchitectureAnalyzer.MemberOrderRuleId,
        CodeArchitectureAnalyzer.ClosingParenthesisRuleId,
        CodeArchitectureAnalyzer.ParameterAlignmentRuleId,
        CodeArchitectureAnalyzer.FieldAlignmentRuleId,
        CodeArchitectureAnalyzer.AssignmentAlignmentRuleId,
        CodeArchitectureAnalyzer.BlankLineRuleId,
        CodeArchitectureAnalyzer.GuardClauseSeparationRuleId,
        CodeArchitectureAnalyzer.GroupingSeparationRuleId,
        CodeArchitectureAnalyzer.ArgumentListIntegrityRuleId,
        CodeArchitectureAnalyzer.ExceptionFormattingRuleId,
        CodeArchitectureAnalyzer.ReturnSpacingRuleId,
        CodeArchitectureAnalyzer.BlankLineBeforeDocCommentRuleId,
        CodeArchitectureAnalyzer.MultilineThresholdRuleId,
        CodeArchitectureAnalyzer.CommaSpacingRuleId,
        CodeArchitectureAnalyzer.SentenceSpacingRuleId,
        CodeArchitectureAnalyzer.IndentationRuleId,
        CodeArchitectureAnalyzer.BlockBraceRuleId,
        CodeArchitectureAnalyzer.UsingOrderRuleId,
        CodeArchitectureAnalyzer.MultilineBaseListRuleId
    ];

    /// <summary>Enables batch fixing (fix all in file / fix all in solution).</summary>
    public override FixAllProvider GetFixAllProvider() => WellKnownFixAllProviders.BatchFixer;

    /// <summary>Registers the code fix for every fixable diagnostic.</summary>
    public override async Task RegisterCodeFixesAsync(CodeFixContext context)
    {
        SyntaxNode? root = await context.Document
            .GetSyntaxRootAsync(context.CancellationToken)
            .ConfigureAwait(false);

        if (root is null)
            return;

        foreach (Diagnostic diagnostic in context.Diagnostics)
        {
            if (!FixableDiagnosticIds.Contains(diagnostic.Id))
                continue;

            if (!TryComputeFixedRoot(
                root,
                diagnostic,
                out SyntaxNode? fixedRoot
                ))
                continue;

            CodeAction action = CodeAction.Create(
                title: $"TKingEngine: Fix {diagnostic.Id}",
                createChangedDocument: cancellationToken =>
                    Task.FromResult(context.Document.WithSyntaxRoot(fixedRoot)),
                equivalenceKey: diagnostic.Id
                );

            context.RegisterCodeFix(action, diagnostic);
        }
    }

    private static bool TryComputeFixedRoot(
        SyntaxNode     root,
        Diagnostic     diagnostic,
        out SyntaxNode fixedRoot
        )
    {
        TextSpan span = diagnostic.Location.SourceSpan;

        fixedRoot = diagnostic.Id switch
        {
            CodeArchitectureAnalyzer.MemberOrderRuleId =>
                TkeFormattingFixer.FixMemberOrder(root, span),

            CodeArchitectureAnalyzer.ClosingParenthesisRuleId =>
                TkeFormattingFixer.FixClosingParenthesis(root, span),

            CodeArchitectureAnalyzer.ParameterAlignmentRuleId =>
                TkeFormattingFixer.FixParameterAlignment(root, span),

            CodeArchitectureAnalyzer.FieldAlignmentRuleId =>
                TkeFormattingFixer.FixFieldAlignment(root, span),

            CodeArchitectureAnalyzer.AssignmentAlignmentRuleId =>
                TkeFormattingFixer.FixAssignmentAlignment(root, span),

            CodeArchitectureAnalyzer.BlankLineRuleId =>
                TkeFormattingFixer.FixCollapseBlankLines(root, span),

            CodeArchitectureAnalyzer.GuardClauseSeparationRuleId =>
                TkeFormattingFixer.FixBlankLineBefore(root, span),

            CodeArchitectureAnalyzer.GroupingSeparationRuleId =>
                TkeFormattingFixer.FixBlankLineBefore(root, span),

            CodeArchitectureAnalyzer.ArgumentListIntegrityRuleId =>
                TkeFormattingFixer.FixArgumentListBlanks(root, span),

            CodeArchitectureAnalyzer.ExceptionFormattingRuleId =>
                TkeFormattingFixer.FixExceptionMultiLine(root, span),

            CodeArchitectureAnalyzer.ReturnSpacingRuleId =>
                TkeFormattingFixer.FixBlankLineBefore(root, span),

            CodeArchitectureAnalyzer.BlankLineBeforeDocCommentRuleId =>
                TkeFormattingFixer.FixBlankLineBefore(root, span),

            CodeArchitectureAnalyzer.MultilineThresholdRuleId =>
                TkeFormattingFixer.FixMultilineThreshold(root, span),

            CodeArchitectureAnalyzer.CommaSpacingRuleId =>
                TkeFormattingFixer.FixCommaSpacing(root, span),

            CodeArchitectureAnalyzer.SentenceSpacingRuleId =>
                TkeFormattingFixer.FixCommentSpacing(root, span),

            CodeArchitectureAnalyzer.IndentationRuleId =>
                FixIndentationWithExpectedColumn(root, span),

            CodeArchitectureAnalyzer.BlockBraceRuleId =>
                TkeFormattingFixer.FixBlockBraces(root, span),

            CodeArchitectureAnalyzer.UsingOrderRuleId =>
                TkeFormattingFixer.FixUsingOrder(root, span),

            CodeArchitectureAnalyzer.MultilineBaseListRuleId =>
                TkeFormattingFixer.FixMultilineBaseList(root, span),

            _ => root
        };

        return !ReferenceEquals(fixedRoot, root);
    }

    // ═══ The expected column is recomputed from the syntax instead of being read from
    // ═══ the diagnostic arguments, keeping the fixer independent of message formatting.
    private static SyntaxNode FixIndentationWithExpectedColumn(SyntaxNode root, TextSpan span)
    {
        SyntaxNode node = root.FindNode(span);
        StatementSyntax? statement = node as StatementSyntax ?? node.FirstAncestorOrSelf<StatementSyntax>();

        if (statement is null)
            return root;

        int? expectedColumn = CodeArchitectureAnalyzer.ComputeExpectedIndentation(statement);

        if (expectedColumn is null)
            return root;

        return TkeFormattingFixer.FixIndentation(
            root,
            span,
            expectedColumn.Value
            );
    }
}