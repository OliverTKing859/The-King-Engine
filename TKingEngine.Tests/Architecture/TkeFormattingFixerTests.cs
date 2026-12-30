using System.Collections.Immutable;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Text;

using TKingEngine.Keeper;

using Xunit;

namespace TKingEngine.Tests.Architecture;

/// <summary>
///     Tests for the automated formatting fixes (TKE030–TKE044). Every fix is verified
///     with intentionally misformatted code, and every fixed result must be stable:
///     Format(Code) == Format(Format(Code)).
/// </summary>
public sealed class TkeFormattingFixerTests
{
    // ════════════════════════════════════════════════════════════════════════════════
    // TKE030 — MEMBER ORDER
    // ════════════════════════════════════════════════════════════════════════════════
    [Fact]
    public async Task FixerReordersMembersIntoHierarchy()
    {
        const string source = """
            internal sealed class Sample
            {
                public void DoWork()
                {
                    Validate();
                }

                private readonly int _value;

                private void Validate()
                {
                }

                public int Value { get; }
            }
            """;

        string fixedSource = await FixUntilStableAsync(source);

        Assert.DoesNotContain(CodeArchitectureAnalyzer.MemberOrderRuleId,
            await AnalyzeIdsAsync(fixedSource));

        // ═══ The field stands before the property, helpers stand last.
        int fieldIndex = fixedSource.IndexOf("_value", StringComparison.Ordinal);
        int propertyIndex = fixedSource.IndexOf("Value { get; }", StringComparison.Ordinal);
        int helperIndex = fixedSource.IndexOf("private void Validate", StringComparison.Ordinal);

        Assert.True(fieldIndex < propertyIndex);
        Assert.True(propertyIndex < helperIndex);
    }

    // ════════════════════════════════════════════════════════════════════════════════
    // TKE031 — CLOSING PARENTHESIS
    // ════════════════════════════════════════════════════════════════════════════════
    [Fact]
    public async Task FixerMovesAttachedClosingParenthesisToOwnLine()
    {
        const string source = """
            internal sealed class Sample
            {
                private void Calculate(
                    int first,
                    int second)
                {
                }
            }
            """;

        string fixedSource = await FixUntilStableAsync(source);

        Assert.DoesNotContain(CodeArchitectureAnalyzer.ClosingParenthesisRuleId,
            await AnalyzeIdsAsync(fixedSource));

        // ═══ The closing parenthesis stands at the parameter column — one indent level
        // ═══ inside the declaration's base indentation.
        Assert.Contains("\n        )\n", fixedSource, StringComparison.Ordinal);
    }

    [Fact]
    public async Task FixerMovesLeftIndentedClosingParenthesisToParameterColumn()
    {
        const string source = """
            internal sealed class Sample
            {
                private void Calculate(
                    int first,
                    int second
                )
                {
                }
            }
            """;

        string fixedSource = await FixUntilStableAsync(source);

        Assert.DoesNotContain(CodeArchitectureAnalyzer.ClosingParenthesisRuleId,
            await AnalyzeIdsAsync(fixedSource));

        // ═══ The closing parenthesis moves from the declaration's column to the
        // ═══ parameter column (one indent level inside).
        Assert.Contains("\n        )\n", fixedSource, StringComparison.Ordinal);
    }

    // ════════════════════════════════════════════════════════════════════════════════
    // TKE032 — PARAMETER ALIGNMENT
    // ════════════════════════════════════════════════════════════════════════════════
    [Fact]
    public async Task FixerAlignsParameters()
    {
        const string source = """
            internal sealed class Sample
            {
                private void Calculate(
                    int first,
                    ILogger second
                    )
                {
                }
            }
            """;

        string fixedSource = await FixUntilStableAsync(source);

        Assert.DoesNotContain(CodeArchitectureAnalyzer.ParameterAlignmentRuleId,
            await AnalyzeIdsAsync(fixedSource));

        // ═══ "ILogger" is the longest type; both parameter names share one column.
        Assert.Contains("ILogger second", fixedSource, StringComparison.Ordinal);
        Assert.Contains("int     first", fixedSource, StringComparison.Ordinal);
    }

    [Fact]
    public void FixerLeavesSharedLineParameterListUnchanged()
    {
        // ═══ Two parameters sharing one line cannot be aligned safely: every padding
        // ═══ insertion shifts the following parameters and inflates the target column
        // ═══ without bound (runaway). The fixer must leave such lists untouched
        // ═══ (real-world case: LogHandlerTests.Make).
        const string source = """
            internal sealed class Sample
            {
                private static int Make(
                    int minimumLevel = 1, bool debugEnabled = true)
                {
                    return minimumLevel;
                }
            }
            """;

        SyntaxTree tree = CSharpSyntaxTree.ParseText(source);
        SyntaxNode root = tree.GetRoot();

        int identifierStart = source.IndexOf("debugEnabled", StringComparison.Ordinal);
        SyntaxNode result = TkeFormattingFixer.FixParameterAlignment(
            root,
            new TextSpan(identifierStart, "debugEnabled".Length)
        );

        Assert.Equal(source, result.ToFullString());
    }

    [Fact]
    public void FixerLeavesSharedLineAssignmentsUnchanged()
    {
        // ═══ Assignments sharing one line cannot be aligned safely: every padding
        // ═══ insertion shifts the following assignments and inflates the target column
        // ═══ without bound (runaway). The fixer must leave them untouched
        // ═══ (real-world case: SpirvShaderReflector SpirvType constructor).
        const string source = """
            internal sealed class Sample
            {
                private int _kind;
                private int _elementType;

                public Sample(int kind, int elementType)
                {
                    _kind = kind; _elementType = elementType;
                }
            }
            """;

        SyntaxTree tree = CSharpSyntaxTree.ParseText(source);
        SyntaxNode root = tree.GetRoot();

        int identifierStart = source.IndexOf("_elementType = elementType", StringComparison.Ordinal);
        SyntaxNode result = TkeFormattingFixer.FixAssignmentAlignment(
            root,
            new TextSpan(identifierStart, "_elementType".Length)
        );

        Assert.Equal(source, result.ToFullString());
    }

    // ════════════════════════════════════════════════════════════════════════════════
    // TKE033 — FIELD ALIGNMENT
    // ════════════════════════════════════════════════════════════════════════════════
    [Fact]
    public async Task FixerAlignsFields()
    {
        const string source = """
            internal sealed class Sample
            {
                private readonly ILogger logger;
                private readonly string context;
            }
            """;

        string fixedSource = await FixUntilStableAsync(source);

        Assert.DoesNotContain(CodeArchitectureAnalyzer.FieldAlignmentRuleId,
            await AnalyzeIdsAsync(fixedSource));

        // ═══ Types share one column, identifiers share one column.
        Assert.Contains("private readonly ILogger logger;", fixedSource, StringComparison.Ordinal);
        Assert.Contains("private readonly string  context;", fixedSource, StringComparison.Ordinal);
    }

    // ════════════════════════════════════════════════════════════════════════════════
    // TKE034 — ASSIGNMENT ALIGNMENT
    // ════════════════════════════════════════════════════════════════════════════════
    [Fact]
    public async Task FixerAlignsConstructorAssignments()
    {
        const string source = """
            internal sealed class Sample
            {
                public Sample(ILogger logger, string context)
                {
                    _logger = logger;
                    _context = context;
                }
            }
            """;

        string fixedSource = await FixUntilStableAsync(source);

        Assert.DoesNotContain(CodeArchitectureAnalyzer.AssignmentAlignmentRuleId,
            await AnalyzeIdsAsync(fixedSource));

        Assert.Contains("_logger  = logger;", fixedSource, StringComparison.Ordinal);
        Assert.Contains("_context = context;", fixedSource, StringComparison.Ordinal);
    }

    // ════════════════════════════════════════════════════════════════════════════════
    // TKE035 — CONSECUTIVE BLANK LINES
    // ════════════════════════════════════════════════════════════════════════════════
    [Fact]
    public async Task FixerCollapsesConsecutiveBlankLines()
    {
        const string source = """
            internal sealed class Sample
            {
                public void DoWork()
                {
                    int a = 1;


                    int b = 2;
                }
            }
            """;

        string fixedSource = await FixUntilStableAsync(source);

        Assert.DoesNotContain(CodeArchitectureAnalyzer.BlankLineRuleId,
            await AnalyzeIdsAsync(fixedSource));

        Assert.DoesNotContain("\n\n\n", fixedSource, StringComparison.Ordinal);
    }

    // ════════════════════════════════════════════════════════════════════════════════
    // TKE036 / TKE040 — BLANK LINE INSERTION
    // ════════════════════════════════════════════════════════════════════════════════
    [Fact]
    public async Task FixerInsertsBlankLineBeforeReturn()
    {
        const string source = """
            internal sealed class Sample
            {
                public int DoWork()
                {
                    ProcessRequest();
                    return 1;
                }

                private void ProcessRequest()
                {
                }
            }
            """;

        string fixedSource = await FixUntilStableAsync(source);

        Assert.DoesNotContain(CodeArchitectureAnalyzer.ReturnSpacingRuleId,
            await AnalyzeIdsAsync(fixedSource));

        Assert.Contains("ProcessRequest();\n\n        return 1;", fixedSource, StringComparison.Ordinal);
    }

    [Fact]
    public async Task FixerInsertsBlankLineAfterGuardClause()
    {
        const string source = """
            internal sealed class Sample
            {
                public void DoWork(bool flag)
                {
                    if (flag)
                        return;
                    int b = 2;
                }
            }
            """;

        string fixedSource = await FixUntilStableAsync(source);

        Assert.DoesNotContain(CodeArchitectureAnalyzer.GuardClauseSeparationRuleId,
            await AnalyzeIdsAsync(fixedSource));
    }

    // ════════════════════════════════════════════════════════════════════════════════
    // TKE038 — ARGUMENT LIST INTEGRITY
    // ════════════════════════════════════════════════════════════════════════════════
    [Fact]
    public async Task FixerRemovesBlankLineInsideArgumentList()
    {
        const string source = """
            internal sealed class Sample
            {
                public void DoWork()
                {
                    Calculate(
                        1,

                        2
                    );
                }

                private void Calculate(int first, int second)
                {
                }
            }
            """;

        string fixedSource = await FixUntilStableAsync(source);

        Assert.DoesNotContain(CodeArchitectureAnalyzer.ArgumentListIntegrityRuleId,
            await AnalyzeIdsAsync(fixedSource));

        // ═══ The arguments now stand directly under each other.
        Assert.Contains("1,\n            2", fixedSource, StringComparison.Ordinal);
    }

    // ════════════════════════════════════════════════════════════════════════════════
    // TKE039 — EXCEPTION FORMATTING
    // ════════════════════════════════════════════════════════════════════════════════
    [Fact]
    public async Task FixerSplitsSingleLineException()
    {
        const string source = """
            internal sealed class Sample
            {
                public void DoWork()
                {
                    throw new System.InvalidOperationException("The operation failed.");
                }
            }
            """;

        string fixedSource = await FixUntilStableAsync(source);

        Assert.DoesNotContain(CodeArchitectureAnalyzer.ExceptionFormattingRuleId,
            await AnalyzeIdsAsync(fixedSource));

        // ═══ Argument indented one level below the throw, parenthesis at the throw column.
        Assert.Contains("throw new System.InvalidOperationException(\n", fixedSource, StringComparison.Ordinal);
        Assert.Contains("            \"The operation failed.\"\n", fixedSource, StringComparison.Ordinal);
        Assert.Contains("        );\n", fixedSource, StringComparison.Ordinal);
    }

    // ════════════════════════════════════════════════════════════════════════════════
    // TKE041 — MULTILINE THRESHOLD
    // ════════════════════════════════════════════════════════════════════════════════
    [Fact]
    public async Task FixerSplitsThreeArgumentInvocation()
    {
        const string source = """
            internal sealed class Sample
            {
                public void DoWork()
                {
                    Debug.Log(1, 2, 3);
                }
            }

            internal sealed class Debug
            {
                public static void Log(int a, int b, int c)
                {
                }
            }
            """;

        string fixedSource = await FixUntilStableAsync(source);

        Assert.DoesNotContain(CodeArchitectureAnalyzer.MultilineThresholdRuleId,
            await AnalyzeIdsAsync(fixedSource));

        Assert.Contains("Debug.Log(\n", fixedSource, StringComparison.Ordinal);
        Assert.Contains("    1,\n", fixedSource, StringComparison.Ordinal);
        Assert.Contains("    2,\n", fixedSource, StringComparison.Ordinal);
        Assert.Contains("    3\n", fixedSource, StringComparison.Ordinal);
        Assert.Contains("        );\n", fixedSource, StringComparison.Ordinal);
    }

    [Fact]
    public async Task FixerKeepsTwoArgumentInvocationSingleLine()
    {
        const string source = """
            internal sealed class Sample
            {
                public void DoWork()
                {
                    Register(new Sample());
                }

                private void Register(Sample value)
                {
                }
            }
            """;

        string fixedSource = await FixUntilStableAsync(source);

        // ═══ Spec 2.10: a short two-argument call must not be split artificially.
        Assert.Contains("Register(new Sample());", fixedSource, StringComparison.Ordinal);
    }

    [Fact]
    public async Task FixerSplitsThreeParameterDeclaration()
    {
        const string source = """
            internal sealed class Sample
            {
                public void Configure(int first, string second, int third)
                {
                }
            }
            """;

        string fixedSource = await FixUntilStableAsync(source);

        Assert.DoesNotContain(CodeArchitectureAnalyzer.MultilineThresholdRuleId,
            await AnalyzeIdsAsync(fixedSource));

        Assert.Contains("public void Configure(\n", fixedSource, StringComparison.Ordinal);

        // ═══ Parameters stand one per line and are vertically aligned (TKE032).
        Assert.Contains("    int    first,\n", fixedSource, StringComparison.Ordinal);
        Assert.Contains("    string second,\n", fixedSource, StringComparison.Ordinal);
        Assert.Contains("    int    third\n", fixedSource, StringComparison.Ordinal);
        Assert.Contains("    )\n", fixedSource, StringComparison.Ordinal);
    }

    // ════════════════════════════════════════════════════════════════════════════════
    // TKE042 — COMMA SPACING
    // ════════════════════════════════════════════════════════════════════════════════
    [Fact]
    public async Task FixerNormalizesCommaSpacing()
    {
        const string source = """
            internal sealed class Sample
            {
                public void DoWork()
                {
                    Calculate(1,2);
                    Calculate(3 , 4);
                    Calculate(5,  6);
                }

                private void Calculate(int a, int b)
                {
                }
            }
            """;

        string fixedSource = await FixUntilStableAsync(source);

        Assert.DoesNotContain(CodeArchitectureAnalyzer.CommaSpacingRuleId,
            await AnalyzeIdsAsync(fixedSource));

        Assert.Contains("Calculate(1, 2);", fixedSource, StringComparison.Ordinal);
        Assert.Contains("Calculate(3, 4);", fixedSource, StringComparison.Ordinal);
        Assert.Contains("Calculate(5, 6);", fixedSource, StringComparison.Ordinal);
    }

    // ════════════════════════════════════════════════════════════════════════════════
    // TKE043 — SENTENCE SPACING
    // ════════════════════════════════════════════════════════════════════════════════
    [Fact]
    public async Task FixerInsertsSpaceAfterSentencePeriod()
    {
        const string source = """
            internal sealed class Sample
            {
                // The operation failed.Next step follows.
                public void DoWork()
                {
                }
            }
            """;

        string fixedSource = await FixUntilStableAsync(source);

        Assert.DoesNotContain(CodeArchitectureAnalyzer.SentenceSpacingRuleId,
            await AnalyzeIdsAsync(fixedSource));

        Assert.Contains("The operation failed. Next step follows.", fixedSource, StringComparison.Ordinal);
    }

    // ════════════════════════════════════════════════════════════════════════════════
    // TKE044 — STATEMENT INDENTATION
    // ════════════════════════════════════════════════════════════════════════════════
    [Fact]
    public async Task FixerReindentsBrokenStatement()
    {
        const string source = """
            internal sealed class Sample
            {
                public void DoWork(bool flag)
                {
            int a = 1;

                    if (flag)
                        return;

                    int b = 2;
                }
            }
            """;

        string fixedSource = await FixUntilStableAsync(source);

        Assert.DoesNotContain(CodeArchitectureAnalyzer.IndentationRuleId,
            await AnalyzeIdsAsync(fixedSource));

        Assert.Contains("\n        int a = 1;", fixedSource, StringComparison.Ordinal);
    }

    // ════════════════════════════════════════════════════════════════════════════════
    // COMBINED REAL-WORLD SHAPES
    // ════════════════════════════════════════════════════════════════════════════════
    [Fact]
    public async Task FixerHandlesNestedControlFlowFromSpec()
    {
        // ═══ The spec 2.8 example: nested if/else with multi-line Add(...) calls.
        const string source = """
            internal sealed class Sample
            {
                public void Validate(Request request, List<Diagnostic> diagnostics)
                {
                    if (!request.Id.IsValid)
                        Add(diagnostics, "InvalidRequestIdentity", "The compilation request identity is invalid.");

                    if (request.SourceUnit is null)
                    {
                        Add(diagnostics, "MissingProcessedSource", "A processed source unit is required.");
                    }
                    else
                    {
                        if (!request.SourceUnit.Id.IsValid || request.SourceUnit.Id != request.Source)
                            Add(diagnostics, "InvalidSourceIdentity", "The request source identity does not match.");
                    }
                }

                private void Add(List<Diagnostic> diagnostics, string id, string message)
                {
                }
            }

            internal sealed class Request
            {
                public Id Id { get; } = new();

                public Id Source { get; } = new();

                public SourceUnit? SourceUnit { get; }
            }

            internal sealed class Id
            {
                public bool IsValid => true;

                public static bool operator ==(Id left, Id right) => true;

                public static bool operator !=(Id left, Id right) => false;
            }

            internal sealed class SourceUnit
            {
                public Id Id { get; } = new();
            }

            internal sealed class Diagnostic
            {
            }
            """;

        string fixedSource = await FixUntilStableAsync(source);

        // ═══ No formatting rule may remain violated after the fixes stabilize.
        ImmutableArray<string> remaining = await AnalyzeIdsAsync(fixedSource);

        Assert.DoesNotContain(CodeArchitectureAnalyzer.MultilineThresholdRuleId, remaining);
        Assert.DoesNotContain(CodeArchitectureAnalyzer.ClosingParenthesisRuleId, remaining);
        Assert.DoesNotContain(CodeArchitectureAnalyzer.ArgumentListIntegrityRuleId, remaining);
        Assert.DoesNotContain(CodeArchitectureAnalyzer.IndentationRuleId, remaining);
    }

    // ════════════════════════════════════════════════════════════════════════════════
    // IDEMPOTENCE — Format(Code) == Format(Format(Code))
    // ════════════════════════════════════════════════════════════════════════════════
    [Fact]
    public async Task FixedResultIsStableUnderSecondPass()
    {
        const string source = """
            internal sealed class Sample
            {
                public int DoWork(bool flag)
                {
                    ProcessRequest();
                    if (flag)
                        return 1;
                    return 2;
                }

                private void ProcessRequest()
                {
                }
            }
            """;

        string once = await FixUntilStableAsync(source);
        string twice = await FixUntilStableAsync(once);

        Assert.Equal(once, twice);
        Assert.Empty(await AnalyzeIdsAsync(once));
    }

    // ════════════════════════════════════════════════════════════════════════════════
    // PHASE 9 — CONTROL FLOW SPACING FIXES
    // ════════════════════════════════════════════════════════════════════════════════
    [Fact]
    public async Task FixerSeparatesGluedIfReturn()
    {
        const string source = """
            internal sealed class Sample
            {
                public int DoWork(bool flag)
                {
                    if (flag)return 1;

                    return 0;
                }
            }
            """;

        string fixedSource = await FixUntilStableAsync(source);

        Assert.DoesNotContain(CodeArchitectureAnalyzer.IndentationRuleId,
            await AnalyzeIdsAsync(fixedSource));

        Assert.Contains("if (flag)\n            return 1;", fixedSource, StringComparison.Ordinal);
    }

    [Fact]
    public async Task FixerKeepsElseIfChainIntact()
    {
        // ═══ An else-if chain must not be torn apart by the fixes.
        const string source = """
            internal sealed class Sample
            {
                public void DoWork(int value)
                {
                    if (value == 1)
                    {
                        Process();
                    }
                    else if (value == 2)
                    {
                        ProcessOther();
                    }
                }

                private void Process()
                {
                }

                private void ProcessOther()
                {
                }
            }
            """;

        string fixedSource = await FixUntilStableAsync(source);

        Assert.Contains("else if (value == 2)", fixedSource, StringComparison.Ordinal);
        Assert.Empty(await AnalyzeIdsAsync(fixedSource));
    }

    // ════════════════════════════════════════════════════════════════════════════════
    // PHASE 10 — BLOCK BRACE FIXES
    // ════════════════════════════════════════════════════════════════════════════════
    [Fact]
    public async Task FixerFormatsGluedBlockToAllman()
    {
        const string source = """
            internal sealed class Sample
            {
                public void DoWork(bool flag)
                {
                    if (flag) { Process(); }
                }

                private void Process()
                {
                }
            }
            """;

        string fixedSource = await FixUntilStableAsync(source);

        Assert.DoesNotContain(CodeArchitectureAnalyzer.BlockBraceRuleId,
            await AnalyzeIdsAsync(fixedSource));

        Assert.DoesNotContain(CodeArchitectureAnalyzer.IndentationRuleId,
            await AnalyzeIdsAsync(fixedSource));

        Assert.Contains("if (flag)\n        {\n            Process();\n        }", fixedSource, StringComparison.Ordinal);
    }

    // ════════════════════════════════════════════════════════════════════════════════
    // PHASE 11 — ARGUMENT LIST REGRESSIONS
    // ════════════════════════════════════════════════════════════════════════════════
    [Fact]
    public async Task FixerKeepsBlankLineAfterClosedBlockArgument()
    {
        // ═══ User decision: a blank line directly after an argument that ends in a
        // ═══ closed block (`)`, `}`, `]`) is intentional and must survive the fixes.
        const string source = """
            internal sealed class Sample
            {
                public void DoWork()
                {
                    Report(
                        new[]
                        {
                            "a",
                            "b"
                        },

                        2
                    );
                }

                private void Report(string[] values, int count)
                {
                }
            }
            """;

        string fixedSource = await FixUntilStableAsync(source);

        Assert.DoesNotContain(CodeArchitectureAnalyzer.ArgumentListIntegrityRuleId,
            await AnalyzeIdsAsync(fixedSource));

        // ═══ The intentional blank line between the array block and the next
        // ═══ argument stays in place.
        Assert.Contains("},\n\n            2", fixedSource, StringComparison.Ordinal);
    }

    [Fact]
    public async Task FixerHandlesMixedArgumentTypes()
    {
        const string source = """
            internal sealed class Sample
            {
                public void DoWork()
                {
                    Wrap(
                        new Inner(1, 2, 3),
                        named: "value"
                    );
                }

                private void Wrap(Inner inner, string named)
                {
                }
            }

            internal sealed class Inner
            {
                public Inner(int a, int b, int c)
                {
                }
            }
            """;

        string fixedSource = await FixUntilStableAsync(source);

        // ═══ The snippet deliberately declares two top-level types; TKE050 is a
        // ═══ structural rule without a code fix, so only fixable rules must be absent.
        ImmutableArray<string> remaining = await AnalyzeIdsAsync(fixedSource);

        Assert.Empty(remaining.Where(static id =>
            id != CodeArchitectureAnalyzer.NestedTypeSeparationRuleId
            && id != CodeArchitectureAnalyzer.TopLevelTypeSeparationRuleId));
    }

    // ════════════════════════════════════════════════════════════════════════════════
    // PHASE 12 — UNICODE PRESERVATION
    // ════════════════════════════════════════════════════════════════════════════════
    [Fact]
    public async Task FixerPreservesUnicodeSectionComments()
    {
        // ═══ Box-drawing characters and emojis survive every fix pass unchanged.
        string sectionHeader = "// " + new string('\u2550', 76);
        string emojiComment = "// \U0001F5A8\uFE0F Logger for diagnostics.";

        const string body = """
            internal sealed class Sample
            {
                int _value;

            public void DoWork()
                {
                    int a = 1;

                    Use(a);
                }

                private void Use(int value)
                {
                }
            }
            """;

        string source = sectionHeader + "\n" + emojiComment + "\n" + body;

        string fixedSource = await FixUntilStableAsync(source);

        Assert.Contains(sectionHeader, fixedSource, StringComparison.Ordinal);
        Assert.Contains(emojiComment, fixedSource, StringComparison.Ordinal);
        Assert.DoesNotContain("\u00E2\u2022", fixedSource, StringComparison.Ordinal);
    }

    [Fact]
    public async Task UnicodeSurvivesRepeatedFormatting()
    {
        string sectionHeader = "// " + new string('\u2550', 76);

        string once = await FixUntilStableAsync(sectionHeader + "\ninternal sealed class Sample\n{\n}\n");
        string twice = await FixUntilStableAsync(once);

        Assert.Equal(once, twice);
        Assert.Contains(sectionHeader, once, StringComparison.Ordinal);
    }

    [Fact]
    public void FixUsingOrderPreservesNamespaceDeclaration()
    {
        // ═══ Regression: der Fix darf die Namespace-Deklaration niemals entfernen.
        const string source = """
            using TKingEngine.Modules.B;
            using TKingEngine.API.A;

            namespace TKingEngine.Test
            {
                internal sealed class Sample
                {
                }
            }
            """;

        SyntaxTree tree = CSharpSyntaxTree.ParseText(source);
        SyntaxNode root = tree.GetRoot();

        UsingDirectiveSyntax firstUsing = root
            .DescendantNodes()
            .OfType<UsingDirectiveSyntax>()
            .First();

        SyntaxNode fixedRoot = TkeFormattingFixer.FixUsingOrder(root, firstUsing.Span);
        string result = fixedRoot.ToFullString();

        Assert.Contains("namespace TKingEngine.Test", result, StringComparison.Ordinal);
        Assert.Contains("using TKingEngine.API.A;", result, StringComparison.Ordinal);
        Assert.Contains("using TKingEngine.Modules.B;", result, StringComparison.Ordinal);
        Assert.Contains("internal sealed class Sample", result, StringComparison.Ordinal);
    }

    [Fact]
    public void FixUsingOrderWithAliasUsingPreservesStructure()
    {
        // ═══ Regression: ein Alias-using darf die Struktur (Namespace, Member)
        // ═══ niemals beschädigen (MaterialFacade-Fall: Alias direkt nach der
        // ═══ letzten Engine-Gruppe, ohne Leerzeile davor).
        const string source = """
            using TKingEngine.API.Module.Material;
            using TKingEngine.API.Module.Shader;

            using TKingEngine.Modules.Material.Manager;
            using MaterialData = TKingEngine.Modules.Material.Domain.Material;

            namespace TKingEngine.Modules.Material.Facade
            {
                internal sealed class Sample
                {
                    private readonly MaterialData _data;

                    public Sample(MaterialData data)
                    {
                        _data = data;
                    }
                }
            }
            """;

        SyntaxTree tree = CSharpSyntaxTree.ParseText(source);
        SyntaxNode root = tree.GetRoot();

        UsingDirectiveSyntax aliasUsing = root
            .DescendantNodes()
            .OfType<UsingDirectiveSyntax>()
            .First(d => d.ChildNodes().Any(c => c is NameEqualsSyntax));

        SyntaxNode fixedRoot = TkeFormattingFixer.FixUsingOrder(root, aliasUsing.Span);
        string result = fixedRoot.ToFullString();

        Assert.Contains("namespace TKingEngine.Modules.Material.Facade", result, StringComparison.Ordinal);
        Assert.Contains("internal sealed class Sample", result, StringComparison.Ordinal);
        Assert.Contains("using MaterialData = TKingEngine.Modules.Material.Domain.Material;", result, StringComparison.Ordinal);
        Assert.Contains("private readonly MaterialData _data;", result, StringComparison.Ordinal);
        Assert.Contains("public Sample(MaterialData data)", result, StringComparison.Ordinal);
    }

    [Fact]
    public async Task FixerSplitsThreeBaseTypesAcrossLines()
    {
        // ═══ TKE047/5.1: Eine Base-List mit drei oder mehr Basistypen wird je Typ
        // ═══ eine Zeile umgebrochen (AssetsModule-Konvention).
        const string source = """
            internal sealed class Sample : IModule, IContract, ILoader
            {
            }
            """;

        string fixedSource = await FixUntilStableAsync(source);

        Assert.DoesNotContain(CodeArchitectureAnalyzer.MultilineBaseListRuleId,
            await AnalyzeIdsAsync(fixedSource));

        // ═══ Der Doppelpunkt beendet die Deklarationszeile; jeder Basistyp steht
        // ═══ allein auf seiner eigenen Zeile.
        Assert.Contains("Sample :", fixedSource, StringComparison.Ordinal);
        Assert.Contains("\n    IModule,\n", fixedSource, StringComparison.Ordinal);
        Assert.Contains("\n    IContract,\n", fixedSource, StringComparison.Ordinal);
        Assert.Contains("\n    ILoader\n", fixedSource, StringComparison.Ordinal);
    }

    [Fact]
    public async Task FixerInsertsBlankLineBeforeMemberDocumentation()
    {
        // ═══ TKE048/5.4: Ein Member, der direkt (ohne Leerzeile) von der XML-Doku
        // ═══ des nächsten Members gefolgt wird, bekommt die Leerzeile.
        const string source = """
            internal sealed class Sample
            {
                public int Value { get; }
                /// <summary>Second property.</summary>
                public int Other { get; }
            }
            """;

        string fixedSource = await FixUntilStableAsync(source);

        // ═══ Der Fix stellt den stabilen, diagnosefreien Zustand her.
        Assert.Empty(await AnalyzeIdsAsync(fixedSource));

        // ═══ Struktur und Doku bleiben erhalten.
        Assert.Contains("public int Value { get; }", fixedSource, StringComparison.Ordinal);
        Assert.Contains("/// <summary>Second property.</summary>", fixedSource, StringComparison.Ordinal);
        Assert.Contains("public int Other { get; }", fixedSource, StringComparison.Ordinal);
    }

    [Fact]
    public async Task FixerMovesPrivateComputedPropertyToEnd()
    {
        // ═══ 2.2: Eine private computierte Property (Helper) wird ans Ende der Klasse
        // ═══ verschoben — das CameraFacade.ActiveCamera-Muster.
        const string source = """
            internal sealed class Sample
            {
                private readonly int _value;

                public int Value => _value;

                private int Helper => _value + 1;

                public Sample(int value)
                {
                    _value = value;
                }

                public void Work()
                {
                }
            }
            """;

        string fixedSource = await FixUntilStableAsync(source);

        // ═══ Der Helper steht jetzt hinter der Methode (am Ende).
        int helperIndex = fixedSource.IndexOf("private int Helper", StringComparison.Ordinal);
        int methodIndex = fixedSource.IndexOf("public void Work()", StringComparison.Ordinal);

        Assert.True(helperIndex >= 0);
        Assert.True(methodIndex >= 0);
        Assert.True(methodIndex < helperIndex);

        Assert.Empty(await AnalyzeIdsAsync(fixedSource));
    }

    [Fact]
    public async Task FixerReordersMembersWithoutDroppingStructure()
    {
        // ═══ Regression: FixMemberOrder muss den GESAMTEN Baum zurückgeben —
        // ═══ Usings, Namespace und Member dürfen nie verloren gehen
        // ═══ (MaterialFacade-Korruption).
        const string source = """
            using TKingEngine.API.Module.Material;

            namespace TKingEngine.Modules.Material.Facade
            {
                internal sealed class Sample
                {
                    private readonly int _value;

                    public Sample(int value)
                    {
                        _value = value;
                    }

                    public int Value => _value;
                }
            }
            """;

        string fixedSource = await FixUntilStableAsync(source);

        // ═══ Die Struktur bleibt vollständig erhalten.
        Assert.Contains("using TKingEngine.API.Module.Material;", fixedSource, StringComparison.Ordinal);
        Assert.Contains("namespace TKingEngine.Modules.Material.Facade", fixedSource, StringComparison.Ordinal);

        // ═══ Die Member folgen jetzt der Hierarchie (Property vor Constructor).
        int propertyIndex = fixedSource.IndexOf("public int Value", StringComparison.Ordinal);
        int constructorIndex = fixedSource.IndexOf("public Sample(", StringComparison.Ordinal);

        Assert.True(propertyIndex >= 0);
        Assert.True(constructorIndex >= 0);
        Assert.True(propertyIndex < constructorIndex);

        Assert.Empty(await AnalyzeIdsAsync(fixedSource));
    }

    [Fact]
    public void FixUsingOrderOnNamespaceLevelUsingsPreservesRoot()
    {
        // ═══ Regression: Usings INNERHALB einer Namespace-Deklaration — der Fix
        // ═══ darf nicht nur den Namespace-Knoten zurückgeben.
        const string source = """
            namespace TKingEngine.Test
            {
                using TKingEngine.Modules.B;
                using TKingEngine.API.A;

                internal sealed class Sample
                {
                }
            }
            """;

        SyntaxTree tree = CSharpSyntaxTree.ParseText(source);
        SyntaxNode root = tree.GetRoot();

        UsingDirectiveSyntax firstUsing = root
            .DescendantNodes()
            .OfType<UsingDirectiveSyntax>()
            .First();

        SyntaxNode fixedRoot = TkeFormattingFixer.FixUsingOrder(root, firstUsing.Span);

        // ═══ Der Rückgabewert ist der komplette Baum, nicht nur der Namespace.
        Assert.IsType<CompilationUnitSyntax>(fixedRoot);
        string result = fixedRoot.ToFullString();

        Assert.Contains("namespace TKingEngine.Test", result, StringComparison.Ordinal);
        Assert.Contains("internal sealed class Sample", result, StringComparison.Ordinal);
        Assert.Contains("using TKingEngine.API.A;", result, StringComparison.Ordinal);
    }

    [Fact]
    public async Task FixerSplitsCreationInsideCollectionExpression()
    {
        // ═══ Regression: eine Creation mit 3+ Argumenten innerhalb einer
        // ═══ Collection-Expression muss gesplittet werden (OverlayGpuResources/
        // ═══ TextureLoader-STOP-Fälle).
        const string source = """
            internal sealed class Sample
            {
                private static readonly object Layout = new(
                    [
                        new MeshVertexElement("Position", 2, MeshVertexElementFormat.Float32, 0, 0),
                        new MeshVertexElement("UV", 2, MeshVertexElementFormat.Float32, 8, 1)
                    ],
                    20
                );

                private object Decode()
                {
                    return new TextureImageData(
                        ToFormat(),
                        [new TextureImageMipLevel(1, 2, new byte[0])]
                    );
                }

                private object ToFormat() => null!;
            }
            """;

        string fixedSource = await FixUntilStableAsync(source);

        Assert.DoesNotContain(CodeArchitectureAnalyzer.MultilineThresholdRuleId,
            await AnalyzeIdsAsync(fixedSource));

        // ═══ Die 5-Argument-Creation wurde über mehrere Zeilen geschrieben.
        Assert.Contains("new MeshVertexElement(\n", fixedSource, StringComparison.Ordinal);

        // ═══ Die Struktur blieb erhalten.
        Assert.Contains("private static readonly object Layout", fixedSource, StringComparison.Ordinal);
    }

    [Fact]
    public async Task ReproAssetLoaderFieldAlignmentCrash()
    {
        // ═══ Reproduktion des Absturzes "omittedArraySizeExpressionToken" aus
        // ═══ AssetLoader.cs: Feldblock mit Array-Typ, Generika und Kommentaren.
        const string source = """
            internal sealed class Sample
            {
                private readonly ILogger _logger;
                private readonly string[] _assetRoots;
            }
            """;

        string fixedSource = await FixUntilStableAsync(source);

        Assert.DoesNotContain(CodeArchitectureAnalyzer.FieldAlignmentRuleId,
            await AnalyzeIdsAsync(fixedSource));
    }

    // ════════════════════════════════════════════════════════════════════════════════
    // PHASE 13 — USING ORDER FIXES (TKE046)
    // ════════════════════════════════════════════════════════════════════════════════
    [Fact]
    public async Task FixerReordersUsingBlock()
    {
        const string source = """
            using TKingEngine.Root.Engine;
            using TKingEngine.API.Core.Engine;
            using System;

            internal sealed class Sample
            {
            }
            """;

        string fixedSource = await FixUntilStableAsync(source);

        Assert.DoesNotContain(CodeArchitectureAnalyzer.UsingOrderRuleId,
            await AnalyzeIdsAsync(fixedSource));

        Assert.Contains(
            "using System;\n\nusing TKingEngine.API.Core.Engine;\n\nusing TKingEngine.Root.Engine;",
            fixedSource,
            StringComparison.Ordinal);
    }

    [Fact]
    public async Task FixerInsertsBlankLineBetweenUsingGroups()
    {
        // ═══ The user's reference case: engine layer groups without a separator.
        const string source = """
            using TKingEngine.Internal.Shader.Compiler;
            using TKingEngine.Internal.Shader.Domain;
            using TKingEngine.Modules.Shader.Compilation.Resolution;
            using TKingEngine.Modules.Shader.Compilation.Resolver;

            internal sealed class Sample
            {
            }
            """;

        string fixedSource = await FixUntilStableAsync(source);

        Assert.DoesNotContain(CodeArchitectureAnalyzer.UsingOrderRuleId,
            await AnalyzeIdsAsync(fixedSource));

        Assert.Contains(
            "using TKingEngine.Internal.Shader.Domain;\n\nusing TKingEngine.Modules.Shader.Compilation.Resolution;",
            fixedSource,
            StringComparison.Ordinal);
    }

    [Fact]
    public async Task FixerSortsUsingsAlphabetically()
    {
        const string source = """
            using TKingEngine.Modules.Bridge;
            using TKingEngine.Modules.Assets;

            internal sealed class Sample
            {
            }
            """;

        string fixedSource = await FixUntilStableAsync(source);

        Assert.DoesNotContain(CodeArchitectureAnalyzer.UsingOrderRuleId,
            await AnalyzeIdsAsync(fixedSource));

        Assert.Contains(
            "using TKingEngine.Modules.Assets;\nusing TKingEngine.Modules.Bridge;",
            fixedSource,
            StringComparison.Ordinal);
    }

    // ════════════════════════════════════════════════════════════════════════════════
    // HELPERS
    // ════════════════════════════════════════════════════════════════════════════════

    /// <summary>
    ///     Applies the analyzer and the matching fixes until no fixable diagnostic remains.
    ///     Mirrors the fix mapping of CodeArchitectureCodeFixer. Structural rules without a
    ///     code fix (TKE049 nested types, TKE050 top-level types) are skipped: they require
    ///     manual restructuring and can never be resolved by an automatic fix.
    /// </summary>
    private static async Task<string> FixUntilStableAsync(string source)
    {
        for (int pass = 0; pass < 50; pass++)
        {
            CSharpCompilation compilation = CreateCompilation(source);
            CodeArchitectureAnalyzer analyzer = new();

            ImmutableArray<Diagnostic> diagnostics = await compilation
                .WithAnalyzers(ImmutableArray.Create<DiagnosticAnalyzer>(analyzer))
                .GetAnalyzerDiagnosticsAsync();

            Diagnostic diagnostic = diagnostics
                .Where(static d =>
                    d.Id != CodeArchitectureAnalyzer.NestedTypeSeparationRuleId
                    && d.Id != CodeArchitectureAnalyzer.TopLevelTypeSeparationRuleId)
                .OrderBy(d => d.Location.SourceSpan.Start)
                .ThenBy(d => d.Id, StringComparer.Ordinal)
                .FirstOrDefault();

            if (diagnostic is null)
                break;

            SyntaxTree tree = compilation.SyntaxTrees[0];
            SyntaxNode root = tree.GetRoot();

            SyntaxNode? newRoot = ApplyFix(root, diagnostic);

            Assert.NotNull(newRoot);
            Assert.NotSame(root, newRoot);

            source = newRoot.ToFullString();
        }

        return source;
    }

    private static SyntaxNode? ApplyFix(SyntaxNode root, Diagnostic diagnostic)
    {
        TextSpan span = diagnostic.Location.SourceSpan;

        return diagnostic.Id switch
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

            CodeArchitectureAnalyzer.GuardClauseSeparationRuleId or
            CodeArchitectureAnalyzer.GroupingSeparationRuleId or
            CodeArchitectureAnalyzer.ReturnSpacingRuleId or
            CodeArchitectureAnalyzer.BlankLineBeforeDocCommentRuleId =>
                TkeFormattingFixer.FixBlankLineBefore(root, span),

            CodeArchitectureAnalyzer.ArgumentListIntegrityRuleId =>
                TkeFormattingFixer.FixArgumentListBlanks(root, span),

            CodeArchitectureAnalyzer.ExceptionFormattingRuleId =>
                TkeFormattingFixer.FixExceptionMultiLine(root, span),

            CodeArchitectureAnalyzer.MultilineThresholdRuleId =>
                TkeFormattingFixer.FixMultilineThreshold(root, span),

            CodeArchitectureAnalyzer.CommaSpacingRuleId =>
                TkeFormattingFixer.FixCommaSpacing(root, span),

            CodeArchitectureAnalyzer.SentenceSpacingRuleId =>
                TkeFormattingFixer.FixCommentSpacing(root, span),

            CodeArchitectureAnalyzer.IndentationRuleId =>
                FixIndentation(root, span),

            CodeArchitectureAnalyzer.BlockBraceRuleId =>
                TkeFormattingFixer.FixBlockBraces(root, span),

            CodeArchitectureAnalyzer.UsingOrderRuleId =>
                TkeFormattingFixer.FixUsingOrder(root, span),

            CodeArchitectureAnalyzer.MultilineBaseListRuleId =>
                TkeFormattingFixer.FixMultilineBaseList(root, span),

            _ => null
        };
    }

    private static SyntaxNode FixIndentation(SyntaxNode root, TextSpan span)
    {
        SyntaxNode node = root.FindNode(span);
        StatementSyntax? statement = node as StatementSyntax ?? node.FirstAncestorOrSelf<StatementSyntax>();

        if (statement is null)
            return root;

        int? expected = CodeArchitectureAnalyzer.ComputeExpectedIndentation(statement);

        if (expected is null)
            return root;

        return TkeFormattingFixer.FixIndentation(root, span, expected.Value);
    }

    private static async Task<ImmutableArray<string>> AnalyzeIdsAsync(string source)
    {
        CSharpCompilation compilation = CreateCompilation(source);
        CodeArchitectureAnalyzer analyzer = new();

        ImmutableArray<Diagnostic> diagnostics = await compilation
            .WithAnalyzers(ImmutableArray.Create<DiagnosticAnalyzer>(analyzer))
            .GetAnalyzerDiagnosticsAsync();

        return [.. diagnostics.Select(d => d.Id).Distinct().OrderBy(id => id, StringComparer.Ordinal)];
    }

    private static CSharpCompilation CreateCompilation(string source)
        => CSharpCompilation.Create(
            "TKingEngine.Tests.FormatFixer",
            [CSharpSyntaxTree.ParseText(source, new CSharpParseOptions(LanguageVersion.Preview))],
            References(),
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary, nullableContextOptions: NullableContextOptions.Enable));

    private static ImmutableArray<MetadataReference> References()
    {
        string? trustedAssemblies = AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES") as string;
        IEnumerable<string> platformPaths = trustedAssemblies?.Split(Path.PathSeparator)
            ?? [typeof(object).Assembly.Location];

        return platformPaths
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Select(path => MetadataReference.CreateFromFile(path))
            .ToImmutableArray<MetadataReference>();
    }
}