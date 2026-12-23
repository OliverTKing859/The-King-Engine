using System.Collections.Immutable;
using System.Reflection;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Diagnostics;

using TKingEngine.Keeper;

using Xunit;

namespace TKingEngine.Tests.Architecture;

/// <summary>
///     Tests for the TKingEngine code architecture and formatting hard rules (TKE030–TKE044).
///     Every rule is verified with both correctly and intentionally incorrectly formatted code.
/// </summary>
public sealed class CodeArchitectureAnalyzerTests
{
    // ════════════════════════════════════════════════════════════════════════════════
    // TKE030 — CLASS MEMBER HIERARCHY
    // ════════════════════════════════════════════════════════════════════════════════
    [Fact]
    public async Task CorrectMemberOrderProducesNoDiagnostic()
    {
        const string source = """
            internal sealed class Sample
            {
                private readonly int _value;

                public int Value { get; }

                public event System.Action? Changed;

                public Sample()
                {
                    _value = 1;
                }

                public void DoWork()
                {
                }
            }
            """;

        ImmutableArray<Diagnostic> diagnostics = await AnalyzeAsync(source);

        Assert.DoesNotContain(diagnostics, d => d.Id == CodeArchitectureAnalyzer.MemberOrderRuleId);
    }

    [Fact]
    public async Task FieldDeclaredAfterMethodIsFlagged()
    {
        const string source = """
            internal sealed class Sample
            {
                public void DoWork()
                {
                }

                private readonly int _value;
            }
            """;

        ImmutableArray<Diagnostic> diagnostics = await AnalyzeAsync(source);

        Assert.Contains(diagnostics, d => d.Id == CodeArchitectureAnalyzer.MemberOrderRuleId);
    }

    // ════════════════════════════════════════════════════════════════════════════════
    // TKE031 — CLOSING PARENTHESIS LINE
    // ════════════════════════════════════════════════════════════════════════════════
    [Fact]
    public async Task ClosingParenthesisAlignedWithFirstParameterIsAccepted()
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

        ImmutableArray<Diagnostic> diagnostics = await AnalyzeAsync(source);

        Assert.DoesNotContain(diagnostics, d => d.Id == CodeArchitectureAnalyzer.ClosingParenthesisRuleId);
    }

    [Fact]
    public async Task ClosingParenthesisIndentedFourSpacesLeftIsAccepted()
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

        ImmutableArray<Diagnostic> diagnostics = await AnalyzeAsync(source);

        Assert.DoesNotContain(diagnostics, d => d.Id == CodeArchitectureAnalyzer.ClosingParenthesisRuleId);
    }

    [Fact]
    public async Task ClosingParenthesisAttachedToLastArgumentIsFlagged()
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

        ImmutableArray<Diagnostic> diagnostics = await AnalyzeAsync(source);

        Assert.Contains(diagnostics, d => d.Id == CodeArchitectureAnalyzer.ClosingParenthesisRuleId);
    }

    [Fact]
    public async Task ClosingParenthesisAtWrongColumnIsFlagged()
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

        ImmutableArray<Diagnostic> diagnostics = await AnalyzeAsync(source);

        Assert.Contains(diagnostics, d => d.Id == CodeArchitectureAnalyzer.ClosingParenthesisRuleId);
    }

    // ════════════════════════════════════════════════════════════════════════════════
    // TKE032 — PARAMETER ALIGNMENT
    // ════════════════════════════════════════════════════════════════════════════════
    [Fact]
    public async Task AlignedParametersProduceNoDiagnostic()
    {
        const string source = """
            internal sealed class Sample
            {
                private void Calculate(
                    int     first,
                    ILogger second
                    )
                {
                }
            }
            """;

        ImmutableArray<Diagnostic> diagnostics = await AnalyzeAsync(source);

        Assert.DoesNotContain(diagnostics, d => d.Id == CodeArchitectureAnalyzer.ParameterAlignmentRuleId);
    }

    [Fact]
    public async Task MisalignedParametersAreFlagged()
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

        ImmutableArray<Diagnostic> diagnostics = await AnalyzeAsync(source);

        Assert.Contains(diagnostics, d => d.Id == CodeArchitectureAnalyzer.ParameterAlignmentRuleId);
    }

    // ════════════════════════════════════════════════════════════════════════════════
    // TKE033 — FIELD ALIGNMENT
    // ════════════════════════════════════════════════════════════════════════════════
    [Fact]
    public async Task AlignedFieldsProduceNoDiagnostic()
    {
        const string source = """
            internal sealed class Sample
            {
                private readonly ILogger logger;
                private readonly string  context;
            }
            """;

        ImmutableArray<Diagnostic> diagnostics = await AnalyzeAsync(source);

        Assert.DoesNotContain(diagnostics, d => d.Id == CodeArchitectureAnalyzer.FieldAlignmentRuleId);
    }

    [Fact]
    public async Task MisalignedFieldsAreFlagged()
    {
        const string source = """
            internal sealed class Sample
            {
                private readonly ILogger logger;
                private readonly string context;
            }
            """;

        ImmutableArray<Diagnostic> diagnostics = await AnalyzeAsync(source);

        Assert.Contains(diagnostics, d => d.Id == CodeArchitectureAnalyzer.FieldAlignmentRuleId);
    }

    // ════════════════════════════════════════════════════════════════════════════════
    // TKE034 — CONSTRUCTOR ASSIGNMENT ALIGNMENT
    // ════════════════════════════════════════════════════════════════════════════════
    [Fact]
    public async Task AlignedConstructorAssignmentsProduceNoDiagnostic()
    {
        const string source = """
            internal sealed class Sample
            {
                public Sample(ILogger logger, string context)
                {
                    _logger  = logger;
                    _context = context;
                }
            }
            """;

        ImmutableArray<Diagnostic> diagnostics = await AnalyzeAsync(source);

        Assert.DoesNotContain(diagnostics, d => d.Id == CodeArchitectureAnalyzer.AssignmentAlignmentRuleId);
    }

    [Fact]
    public async Task MisalignedConstructorAssignmentsAreFlagged()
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

        ImmutableArray<Diagnostic> diagnostics = await AnalyzeAsync(source);

        Assert.Contains(diagnostics, d => d.Id == CodeArchitectureAnalyzer.AssignmentAlignmentRuleId);
    }

    [Fact]
    public async Task AssignmentsInSeparateConstructorsAreNotComparedGlobally()
    {
        // ═══ Global alignment across independent groups would be wrong (spec 3.1).
        const string source = """
            internal sealed class Sample
            {
                public Sample(ILogger logger)
                {
                    _logger = logger;
                }

                public Sample(string context)
                {
                    _context = context;
                }
            }
            """;

        ImmutableArray<Diagnostic> diagnostics = await AnalyzeAsync(source);

        Assert.DoesNotContain(diagnostics, d => d.Id == CodeArchitectureAnalyzer.AssignmentAlignmentRuleId);
    }

    [Fact]
    public async Task AssignmentGroupsSeparatedByBlankLineAreNotCompared()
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

        ImmutableArray<Diagnostic> diagnostics = await AnalyzeAsync(source);

        Assert.DoesNotContain(diagnostics, d => d.Id == CodeArchitectureAnalyzer.AssignmentAlignmentRuleId);
    }

    // ════════════════════════════════════════════════════════════════════════════════
    // TKE035 — CONSECUTIVE BLANK LINES
    // ════════════════════════════════════════════════════════════════════════════════
    [Fact]
    public async Task SingleBlankLineIsAccepted()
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

        ImmutableArray<Diagnostic> diagnostics = await AnalyzeAsync(source);

        Assert.DoesNotContain(diagnostics, d => d.Id == CodeArchitectureAnalyzer.BlankLineRuleId);
    }

    [Fact]
    public async Task ConsecutiveBlankLinesAreFlagged()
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

        ImmutableArray<Diagnostic> diagnostics = await AnalyzeAsync(source);

        Assert.Contains(diagnostics, d => d.Id == CodeArchitectureAnalyzer.BlankLineRuleId);
    }

    // ════════════════════════════════════════════════════════════════════════════════
    // TKE036 — GUARD CLAUSE SEPARATION
    // ════════════════════════════════════════════════════════════════════════════════
    [Fact]
    public async Task GuardClauseFollowedByBlankLineIsAccepted()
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

        ImmutableArray<Diagnostic> diagnostics = await AnalyzeAsync(source);

        Assert.DoesNotContain(diagnostics, d => d.Id == CodeArchitectureAnalyzer.GuardClauseSeparationRuleId);
    }

    [Fact]
    public async Task GuardClauseWithoutTrailingBlankLineIsFlagged()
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

        ImmutableArray<Diagnostic> diagnostics = await AnalyzeAsync(source);

        Assert.Contains(diagnostics, d => d.Id == CodeArchitectureAnalyzer.GuardClauseSeparationRuleId);
    }

    // ════════════════════════════════════════════════════════════════════════════════
    // TKE037 — GROUPING SEPARATION
    // ════════════════════════════════════════════════════════════════════════════════
    [Fact]
    public async Task TryAndCatchSeparatedByBlankLineIsAccepted()
    {
        const string source = """
            internal sealed class Sample
            {
                public void DoWork()
                {
                    try
                    {
                        int a = 1;
                    }

                    catch (System.Exception)
                    {
                    }
                }
            }
            """;

        ImmutableArray<Diagnostic> diagnostics = await AnalyzeAsync(source);

        Assert.DoesNotContain(diagnostics, d => d.Id == CodeArchitectureAnalyzer.GroupingSeparationRuleId);
    }

    [Fact]
    public async Task TryAndCatchWithoutBlankLineAreFlagged()
    {
        const string source = """
            internal sealed class Sample
            {
                public void DoWork()
                {
                    try
                    {
                        int a = 1;
                    }
                    catch (System.Exception)
                    {
                    }
                }
            }
            """;

        ImmutableArray<Diagnostic> diagnostics = await AnalyzeAsync(source);

        Assert.Contains(diagnostics, d => d.Id == CodeArchitectureAnalyzer.GroupingSeparationRuleId);
    }

    [Fact]
    public async Task IfElseWithoutBlankLineAreFlagged()
    {
        const string source = """
            internal sealed class Sample
            {
                public void DoWork(bool flag)
                {
                    if (flag)
                    {
                        int a = 1;
                    }
                    else
                    {
                        int b = 2;
                    }
                }
            }
            """;

        ImmutableArray<Diagnostic> diagnostics = await AnalyzeAsync(source);

        Assert.Contains(diagnostics, d => d.Id == CodeArchitectureAnalyzer.GroupingSeparationRuleId);
    }

    // ════════════════════════════════════════════════════════════════════════════════
    // TKE038 — ARGUMENT LIST INTEGRITY (spec 2.3: argument lists are closed units)
    // ════════════════════════════════════════════════════════════════════════════════
    [Fact]
    public async Task ArgumentsWithoutBlankLinesAreAccepted()
    {
        const string source = """
            internal sealed class Sample
            {
                private void Calculate(int[] values, int extra)
                {
                }

                public void DoWork()
                {
                    Calculate(
                        new int[] { 1 },
                        2
                    );
                }
            }
            """;

        ImmutableArray<Diagnostic> diagnostics = await AnalyzeAsync(source);

        Assert.DoesNotContain(diagnostics, d => d.Id == CodeArchitectureAnalyzer.ArgumentListIntegrityRuleId);
    }

    [Fact]
    public async Task BlankLineInsideArgumentListIsFlagged()
    {
        const string source = """
            internal sealed class Sample
            {
                private void Calculate(int[] values, int extra)
                {
                }

                public void DoWork()
                {
                    Calculate(
                        new int[] { 1 },

                        2
                    );
                }
            }
            """;

        ImmutableArray<Diagnostic> diagnostics = await AnalyzeAsync(source);

        Assert.Contains(diagnostics, d => d.Id == CodeArchitectureAnalyzer.ArgumentListIntegrityRuleId);
    }

    // ════════════════════════════════════════════════════════════════════════════════
    // TKE030 — HELPER METHODS AFTER METHODS (spec 2.1)
    // ════════════════════════════════════════════════════════════════════════════════
    [Fact]
    public async Task PrivateMethodAfterPublicMethodIsAccepted()
    {
        const string source = """
            internal sealed class Sample
            {
                public void DoWork()
                {
                    Validate();
                }

                private void Validate()
                {
                }
            }
            """;

        ImmutableArray<Diagnostic> diagnostics = await AnalyzeAsync(source);

        Assert.DoesNotContain(diagnostics, d => d.Id == CodeArchitectureAnalyzer.MemberOrderRuleId);
    }

    [Fact]
    public async Task PrivateMethodBeforePublicMethodIsFlagged()
    {
        const string source = """
            internal sealed class Sample
            {
                private void Validate()
                {
                }

                public void DoWork()
                {
                }
            }
            """;

        ImmutableArray<Diagnostic> diagnostics = await AnalyzeAsync(source);

        Assert.Contains(diagnostics, d => d.Id == CodeArchitectureAnalyzer.MemberOrderRuleId);
    }

    [Fact]
    public async Task PrivateStaticMethodCountsAsHelperRegardlessOfName()
    {
        // ═══ Classification is syntax-based, never based on method names (spec 2.1).
        const string source = """
            internal sealed class Sample
            {
                public void Build()
                {
                    Wire();
                }

                private static void Wire()
                {
                }
            }
            """;

        ImmutableArray<Diagnostic> diagnostics = await AnalyzeAsync(source);

        Assert.DoesNotContain(diagnostics, d => d.Id == CodeArchitectureAnalyzer.MemberOrderRuleId);
    }

    // ════════════════════════════════════════════════════════════════════════════════
    // TKE040 — RETURN STATEMENT SPACING (spec 2.5)
    // ════════════════════════════════════════════════════════════════════════════════
    [Fact]
    public async Task ReturnWithPrecedingBlankLineIsAccepted()
    {
        const string source = """
            internal sealed class Sample
            {
                public int DoWork()
                {
                    ProcessRequest();

                    return 1;
                }
            }
            """;

        ImmutableArray<Diagnostic> diagnostics = await AnalyzeAsync(source);

        Assert.DoesNotContain(diagnostics, d => d.Id == CodeArchitectureAnalyzer.ReturnSpacingRuleId);
    }

    [Fact]
    public async Task ReturnWithoutPrecedingBlankLineIsFlagged()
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

        ImmutableArray<Diagnostic> diagnostics = await AnalyzeAsync(source);

        Assert.Contains(diagnostics, d => d.Id == CodeArchitectureAnalyzer.ReturnSpacingRuleId);
    }

    [Fact]
    public async Task ReturnAsFirstStatementIsAccepted()
    {
        const string source = """
            internal sealed class Sample
            {
                public int DoWork()
                {
                    return 1;
                }
            }
            """;

        ImmutableArray<Diagnostic> diagnostics = await AnalyzeAsync(source);

        Assert.DoesNotContain(diagnostics, d => d.Id == CodeArchitectureAnalyzer.ReturnSpacingRuleId);
    }

    // ════════════════════════════════════════════════════════════════════════════════
    // TKE041 — MULTILINE THRESHOLD (spec 2.6 / 2.7: three items on, multiline)
    // ════════════════════════════════════════════════════════════════════════════════
    [Fact]
    public async Task SingleLineInvocationWithTwoArgumentsIsAccepted()
    {
        const string source = """
            internal sealed class Sample
            {
                public void DoWork()
                {
                    services.Register<Sample>(new Sample());
                }
            }

            internal sealed class services
            {
                public void Register<T>(T value)
                {
                }
            }
            """;

        ImmutableArray<Diagnostic> diagnostics = await AnalyzeAsync(source);

        Assert.DoesNotContain(diagnostics, d => d.Id == CodeArchitectureAnalyzer.MultilineThresholdRuleId);
    }

    [Fact]
    public async Task SingleLineInvocationWithThreeArgumentsIsFlagged()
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

        ImmutableArray<Diagnostic> diagnostics = await AnalyzeAsync(source);

        Assert.Contains(diagnostics, d => d.Id == CodeArchitectureAnalyzer.MultilineThresholdRuleId);
    }

    [Fact]
    public async Task SingleLineDeclarationWithThreeParametersIsFlagged()
    {
        const string source = """
            internal sealed class Sample
            {
                public void Configure(int a, int b, int c)
                {
                }
            }
            """;

        ImmutableArray<Diagnostic> diagnostics = await AnalyzeAsync(source);

        Assert.Contains(diagnostics, d => d.Id == CodeArchitectureAnalyzer.MultilineThresholdRuleId);
    }

    [Fact]
    public async Task MultilineDeclarationWithThreeParametersIsAccepted()
    {
        const string source = """
            internal sealed class Sample
            {
                public void Configure(
                    int a,
                    int b,
                    int c
                )
                {
                }
            }
            """;

        ImmutableArray<Diagnostic> diagnostics = await AnalyzeAsync(source);

        Assert.DoesNotContain(diagnostics, d => d.Id == CodeArchitectureAnalyzer.MultilineThresholdRuleId);
    }

    // ════════════════════════════════════════════════════════════════════════════════
    // TKE042 — COMMA SPACING (spec 4.1 / 4.3)
    // ════════════════════════════════════════════════════════════════════════════════
    [Fact]
    public async Task SingleSpaceAfterCommaIsAccepted()
    {
        const string source = """
            internal sealed class Sample
            {
                public void DoWork()
                {
                    Calculate(1, 2);
                }

                private void Calculate(int a, int b)
                {
                }
            }
            """;

        ImmutableArray<Diagnostic> diagnostics = await AnalyzeAsync(source);

        Assert.DoesNotContain(diagnostics, d => d.Id == CodeArchitectureAnalyzer.CommaSpacingRuleId);
    }

    [Fact]
    public async Task MissingSpaceAfterCommaIsFlagged()
    {
        const string source = """
            internal sealed class Sample
            {
                public void DoWork()
                {
                    Calculate(1,2);
                }

                private void Calculate(int a, int b)
                {
                }
            }
            """;

        ImmutableArray<Diagnostic> diagnostics = await AnalyzeAsync(source);

        Assert.Contains(diagnostics, d => d.Id == CodeArchitectureAnalyzer.CommaSpacingRuleId);
    }

    [Fact]
    public async Task MultipleSpacesAfterCommaAreFlagged()
    {
        const string source = """
            internal sealed class Sample
            {
                public void DoWork()
                {
                    Calculate(1,  2);
                }

                private void Calculate(int a, int b)
                {
                }
            }
            """;

        ImmutableArray<Diagnostic> diagnostics = await AnalyzeAsync(source);

        Assert.Contains(diagnostics, d => d.Id == CodeArchitectureAnalyzer.CommaSpacingRuleId);
    }

    [Fact]
    public async Task SpaceBeforeCommaIsFlagged()
    {
        const string source = """
            internal sealed class Sample
            {
                public void DoWork()
                {
                    Calculate(1 , 2);
                }

                private void Calculate(int a, int b)
                {
                }
            }
            """;

        ImmutableArray<Diagnostic> diagnostics = await AnalyzeAsync(source);

        Assert.Contains(diagnostics, d => d.Id == CodeArchitectureAnalyzer.CommaSpacingRuleId);
    }

    // ════════════════════════════════════════════════════════════════════════════════
    // TKE043 — SENTENCE SPACING (spec 4.2)
    // ════════════════════════════════════════════════════════════════════════════════
    [Fact]
    public async Task MissingSpaceAfterSentencePeriodIsFlagged()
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

        ImmutableArray<Diagnostic> diagnostics = await AnalyzeAsync(source);

        Assert.Contains(diagnostics, d => d.Id == CodeArchitectureAnalyzer.SentenceSpacingRuleId);
    }

    [Fact]
    public async Task ProperSentenceSpacingIsAccepted()
    {
        const string source = """
            internal sealed class Sample
            {
                // The operation failed. Next step follows.
                public void DoWork()
                {
                }
            }
            """;

        ImmutableArray<Diagnostic> diagnostics = await AnalyzeAsync(source);

        Assert.DoesNotContain(diagnostics, d => d.Id == CodeArchitectureAnalyzer.SentenceSpacingRuleId);
    }

    [Fact]
    public async Task MemberAccessInCommentIsNotFlagged()
    {
        // ═══ request.SourceUnit.Content is member access, not a sentence join (spec 4.2).
        const string source = """
            internal sealed class Sample
            {
                // Reads request.SourceUnit.Content for validation.
                public void DoWork()
                {
                }
            }
            """;

        ImmutableArray<Diagnostic> diagnostics = await AnalyzeAsync(source);

        Assert.DoesNotContain(diagnostics, d => d.Id == CodeArchitectureAnalyzer.SentenceSpacingRuleId);
    }

    [Fact]
    public async Task MethodCallInCommentIsNotFlagged()
    {
        const string source = """
            internal sealed class Sample
            {
                // Calls logger.Debug("message") for diagnostics.
                public void DoWork()
                {
                }
            }
            """;

        ImmutableArray<Diagnostic> diagnostics = await AnalyzeAsync(source);

        Assert.DoesNotContain(diagnostics, d => d.Id == CodeArchitectureAnalyzer.SentenceSpacingRuleId);
    }

    // ════════════════════════════════════════════════════════════════════════════════
    // TKE044 — STATEMENT INDENTATION (spec 2.8)
    // ════════════════════════════════════════════════════════════════════════════════
    [Fact]
    public async Task CorrectlyIndentedStatementsAreAccepted()
    {
        const string source = """
            internal sealed class Sample
            {
                public void DoWork(bool flag)
                {
                    if (flag)
                    {
                        int a = 1;
                    }
                    else
                    {
                        int b = 2;
                    }
                }
            }
            """;

        ImmutableArray<Diagnostic> diagnostics = await AnalyzeAsync(source);

        Assert.DoesNotContain(diagnostics, d => d.Id == CodeArchitectureAnalyzer.IndentationRuleId);
    }

    [Fact]
    public async Task BrokenIndentationIsFlagged()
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

        ImmutableArray<Diagnostic> diagnostics = await AnalyzeAsync(source);

        Assert.Contains(diagnostics, d => d.Id == CodeArchitectureAnalyzer.IndentationRuleId);
    }

    [Fact]
    public async Task NestedControlFlowIndentationIsAccepted()
    {
        // ═══ The nested if/else structure from spec 2.8 must be recognized automatically.
        const string source = """
            internal sealed class Sample
            {
                public void Validate()
                {
                    if (!IsValid())
                    {
                        if (!OtherIsValid())
                        {
                            Report();
                        }
                        else
                        {
                            ReportOther();
                        }
                    }
                }

                private bool IsValid() => true;

                private bool OtherIsValid() => true;

                private void Report()
                {
                }

                private void ReportOther()
                {
                }
            }
            """;

        ImmutableArray<Diagnostic> diagnostics = await AnalyzeAsync(source);

        Assert.DoesNotContain(diagnostics, d => d.Id == CodeArchitectureAnalyzer.IndentationRuleId);
    }

    // ════════════════════════════════════════════════════════════════════════════════
    // TKE039 — EXCEPTION FORMATTING
    // ════════════════════════════════════════════════════════════════════════════════
    [Fact]
    public async Task SingleLineExceptionWithStringMessageIsFlagged()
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

        ImmutableArray<Diagnostic> diagnostics = await AnalyzeAsync(source);

        Assert.Contains(diagnostics, d => d.Id == CodeArchitectureAnalyzer.ExceptionFormattingRuleId);
    }

    [Fact]
    public async Task MultiLineExceptionWithStringMessageIsAccepted()
    {
        const string source = """
            internal sealed class Sample
            {
                public void DoWork()
                {
                    throw new System.InvalidOperationException(
                        "The operation failed."
                    );
                }
            }
            """;

        ImmutableArray<Diagnostic> diagnostics = await AnalyzeAsync(source);

        Assert.DoesNotContain(diagnostics, d => d.Id == CodeArchitectureAnalyzer.ExceptionFormattingRuleId);
    }

    [Fact]
    public async Task ExceptionWithoutStringArgumentIsNotFlagged()
    {
        const string source = """
            internal sealed class Sample
            {
                public void DoWork(string? name)
                {
                    throw new System.ArgumentNullException(nameof(name));
                }
            }
            """;

        ImmutableArray<Diagnostic> diagnostics = await AnalyzeAsync(source);

        Assert.DoesNotContain(diagnostics, d => d.Id == CodeArchitectureAnalyzer.ExceptionFormattingRuleId);
    }

    [Fact]
    public async Task NonExceptionCreationIsNotFlagged()
    {
        const string source = """
            internal sealed class Sample
            {
                public void DoWork()
                {
                    var text = new System.String('x');
                }
            }
            """;

        ImmutableArray<Diagnostic> diagnostics = await AnalyzeAsync(source);

        Assert.DoesNotContain(diagnostics, d => d.Id == CodeArchitectureAnalyzer.ExceptionFormattingRuleId);
    }

    // ════════════════════════════════════════════════════════════════════════════════
    // IDEMPOTENCE — the rule engine is deterministic and stable.
    // ════════════════════════════════════════════════════════════════════════════════
    [Fact]
    public async Task RunningTheAnalyzerTwiceYieldsIdenticalDiagnostics()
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

        ImmutableArray<Diagnostic> first = await AnalyzeAsync(source);
        ImmutableArray<Diagnostic> second = await AnalyzeAsync(source);

        Assert.Equal(
            first.Select(d => d.Id).OrderBy(id => id, StringComparer.Ordinal),
            second.Select(d => d.Id).OrderBy(id => id, StringComparer.Ordinal));
    }

    // ════════════════════════════════════════════════════════════════════════════════
    // HELPERS
    // ════════════════════════════════════════════════════════════════════════════════
    private static async Task<ImmutableArray<Diagnostic>> AnalyzeAsync(string source)
    {
        CSharpCompilation compilation = CreateCompilation(source);
        CodeArchitectureAnalyzer analyzer = new();

        return await compilation
            .WithAnalyzers(ImmutableArray.Create<DiagnosticAnalyzer>(analyzer))
            .GetAnalyzerDiagnosticsAsync();
    }

    private static CSharpCompilation CreateCompilation(string source)
        => CSharpCompilation.Create(
            "TKingEngine.Tests.FormatRules",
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
