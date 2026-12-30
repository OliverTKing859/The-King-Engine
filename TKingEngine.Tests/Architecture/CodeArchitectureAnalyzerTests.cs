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

    [Fact]
    public async Task PrivateComputedPropertyBeforeConstructorIsFlagged()
    {
        // ═══ TKE030/2.2: eine private computierte Property (expression-bodied) ist ein
        // ═══ Helper und gehört ans Ende — vor dem Constructor ist sie fehl platziert.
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

        ImmutableArray<Diagnostic> diagnostics = await AnalyzeAsync(source);

        Assert.Contains(diagnostics, d => d.Id == CodeArchitectureAnalyzer.MemberOrderRuleId);
    }

    [Fact]
    public async Task PrivateAutoPropertyWithSetterStaysInPropertyZone()
    {
        // ═══ Eine private Auto-Property mit Setter ist State, kein Helper — sie bleibt
        // ═══ in der Property-Zone (vor dem Constructor) und wird nicht nach hinten verschoben.
        const string source = """
            internal sealed class Sample
            {
                private int _state { get; set; }

                public Sample()
                {
                    _state = 1;
                }

                public void Work()
                {
                    _state++;
                }
            }
            """;

        ImmutableArray<Diagnostic> diagnostics = await AnalyzeAsync(source);

        Assert.DoesNotContain(diagnostics, d => d.Id == CodeArchitectureAnalyzer.MemberOrderRuleId);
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
    public async Task ClosingParenthesisIndentedFourSpacesLeftIsFlagged()
    {
        // ═══ The legacy "one indent level left" position is no longer valid: when the
        // ═══ parameters occupy their own lines, the closing parenthesis must sit at the
        // ═══ parameter column. The alignment is deterministic — one correct column.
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

    [Fact]
    public async Task ClosingParenthesisOfNestedCallInsideConditionalIsAccepted()
    {
        // ═══ A nested call whose argument list opens mid-line: the closing parenthesis
        // ═══ sits at the argument column. The doubly-closed line is valid because only
        // ═══ the argument list's parenthesis is analyzed — not the enclosing `if`.
        const string source = """
            internal sealed class Sample
            {
                internal void Validate(string existing, string value)
                {
                    if (!string.Equals(
                        existing,
                        value,
                        StringComparison.Ordinal
                        ))
                    {
                    }
                }
            }
            """;

        ImmutableArray<Diagnostic> diagnostics = await AnalyzeAsync(source);

        Assert.DoesNotContain(diagnostics, d => d.Id == CodeArchitectureAnalyzer.ClosingParenthesisRuleId);
    }

    [Fact]
    public async Task ClosingParenthesisOfNestedConstructorCallIsAccepted()
    {
        // ═══ Nested constructor call: the inner list closes at its argument column, the
        // ═══ outer invocation closes at the structural column of its opening line.
        const string source = """
            internal sealed class Sample
            {
                private readonly List<string> _items = [];

                internal void Add()
                {
                    _items.Add(new string(
                        'a',
                        3
                        )
                    );
                }
            }
            """;

        ImmutableArray<Diagnostic> diagnostics = await AnalyzeAsync(source);

        Assert.DoesNotContain(diagnostics, d => d.Id == CodeArchitectureAnalyzer.ClosingParenthesisRuleId);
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

    [Fact]
    public async Task ParametersWithAttributesAreNotFlagged()
    {
        // ═══ Parameters carrying attributes are excluded from auto-alignment (the fixer
        // ═══ refuses them); the analyzer must not demand an alignment it cannot produce
        // ═══ (real-world case: VulkanRenderer.TryResolveActiveFrame).
        const string source = """
            internal sealed class Sample
            {
                public bool TryResolve(
                    [System.Diagnostics.CodeAnalysis.NotNullWhen(true)] out object? swapchain,
                    [System.Diagnostics.CodeAnalysis.NotNullWhen(true)] out string? renderPass,
                    [System.Diagnostics.CodeAnalysis.NotNullWhen(true)] out int frameBuffer
                    )
                {
                    swapchain = null;
                    renderPass = null;
                    frameBuffer = 0;
                    return true;
                }
            }
            """;

        ImmutableArray<Diagnostic> diagnostics = await AnalyzeAsync(source);

        Assert.DoesNotContain(diagnostics, d => d.Id == CodeArchitectureAnalyzer.ParameterAlignmentRuleId);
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
                private void Calculate(int first, int second)
                {
                }

                public void DoWork()
                {
                    Calculate(
                        1,

                        2
                    );
                }
            }
            """;

        ImmutableArray<Diagnostic> diagnostics = await AnalyzeAsync(source);

        Assert.Contains(diagnostics, d => d.Id == CodeArchitectureAnalyzer.ArgumentListIntegrityRuleId);
    }

    [Fact]
    public async Task BlankLineAfterClosedBlockArgumentIsAccepted()
    {
        // ═══ User decision: a blank line directly after an argument that ends in a
        // ═══ closed block (`)`, `}`, `]`) separates logical parts of the call and
        // ═══ is intentional; TKE038 must not fire (real-world case: ShaderCompilationService).
        const string source = """
            internal sealed class Sample
            {
                public void DoWork()
                {
                    Cancelled(
                        new[]
                        {
                            new DiagnosticEntry(
                                Severity.Info,
                                "Shader compilation was cancelled.",
                                Code: "CompilationCancelled",
                                Origin: Origin.Cancellation
                                )
                            },

                        RequestId
                    );
                }

                private void Cancelled(
                    DiagnosticEntry[] diagnostics,
                    string            requestId
                    )
                {
                }
            }
            """;

        ImmutableArray<Diagnostic> diagnostics = await AnalyzeAsync(source);

        Assert.DoesNotContain(diagnostics, d => d.Id == CodeArchitectureAnalyzer.ArgumentListIntegrityRuleId);
    }

    [Fact]
    public async Task CommentBetweenArgumentsIsNotFlagged()
    {
        // ═══ A comment line between two arguments is inline documentation, not a
        // ═══ blank-line group split (real-world case: VulkanRenderer.AcquireNextImage).
        const string source = """
            internal sealed class Sample
            {
                public void DoWork()
                {
                    Acquire(
                        _device,
                        timeout,
                        // ═══ No fence on the acquire side — semaphore synchronization instead
                        default,
                        out index
                    );
                }

                private void Acquire(object device, long timeout, object fence, out int index)
                {
                    index = 0;
                }

                private readonly object _device = new();

                private long timeout;
            }
            """;

        ImmutableArray<Diagnostic> diagnostics = await AnalyzeAsync(source);

        Assert.DoesNotContain(diagnostics, d => d.Id == CodeArchitectureAnalyzer.ArgumentListIntegrityRuleId);
    }

    [Fact]
    public async Task BlankLineAfterCommentInsideArgumentListIsFlagged()
    {
        // ═══ A truly empty line after a comment still splits the argument list into
        // ═══ groups and must stay flagged (the comment exclusion must not mask it).
        const string source = """
            internal sealed class Sample
            {
                public void DoWork()
                {
                    Acquire(
                        _device,
                        // ═══ Note

                        timeout
                    );
                }

                private void Acquire(object device, long timeout)
                {
                }

                private readonly object _device = new();
            }
            """;

        ImmutableArray<Diagnostic> diagnostics = await AnalyzeAsync(source);

        Assert.Contains(diagnostics, d => d.Id == CodeArchitectureAnalyzer.ArgumentListIntegrityRuleId);
    }

    [Fact]
    public async Task ForeachTupleDeconstructionInUsingBlockIsNotFlagged()
    {
        // ═══ Real-world case (ShaderArtifactIdentityCalculator): a foreach with tuple
        // ═══ deconstruction inside a using block. Roslyn models it as
        // ═══ ForEachVariableStatementSyntax; both it and the using must count as
        // ═══ indentation levels.
        const string source = """
            internal sealed class Sample
            {
                public string Calculate(Request request)
                {
                    using var stream = new MemoryStream();

                    using (
                        var writer = new BinaryWriter(
                            stream,
                            leaveOpen: true
                            )
                        )
                    {
                        Write(writer, request.Content);

                        foreach ((string key, string value) in request.Defines)
                        {
                            Write(writer, key);
                            Write(writer, value);
                        }
                    }

                    return "x";
                }

                private void Write(BinaryWriter writer, string value)
                {
                }
            }
            """;

        ImmutableArray<Diagnostic> diagnostics = await AnalyzeAsync(source);

        Assert.DoesNotContain(diagnostics, d => d.Id == CodeArchitectureAnalyzer.IndentationRuleId);
        Assert.DoesNotContain(diagnostics, d => d.Id == CodeArchitectureAnalyzer.BlockBraceRuleId);
    }

    [Fact]
    public async Task IfInsideForeachInsideElseBlockIsNotFlagged()
    {
        // ═══ Real-world case (ShaderCompilationRequestValidator): an if with a glued
        // ═══ Add body inside a foreach inside an else block. The nested control flow
        // ═══ (else → foreach-tuple → if) must count exactly three levels.
        const string source = """
            internal sealed class Sample
            {
                public void Validate(Request request)
                {
                    if (request.Options is null)
                    {
                        Add("MissingOptions");
                    }

                    else
                    {
                        foreach ((string key, string value) in request.Options.Defines)
                        {
                            if (string.IsNullOrWhiteSpace(key))
                                Add("EmptyDefine");

                            if (value is null)
                                Add("NullDefine");
                        }
                    }

                    return;
                }

                private void Add(string message)
                {
                }
            }
            """;

        ImmutableArray<Diagnostic> diagnostics = await AnalyzeAsync(source);

        Assert.DoesNotContain(diagnostics, d => d.Id == CodeArchitectureAnalyzer.IndentationRuleId);
        Assert.DoesNotContain(diagnostics, d => d.Id == CodeArchitectureAnalyzer.BlockBraceRuleId);
    }

    [Fact]
    public async Task ElseIfChainBracesAreNotFlagged()
    {
        // ═══ Real-world case (ShaderCompilerResolver): an else-if chain. The braces
        // ═══ stand at the else column; the chain must not be treated as a misplaced
        // ═══ brace (TKE045) nor as a misindented statement (TKE044).
        const string source = """
            internal sealed class Sample
            {
                public void Resolve(Request request)
                {
                    if (request.Count == 0)
                    {
                        Add("NoCompilerRegistered");
                    }

                    else if (!request.IsValid)
                    {
                        Add("UnsupportedRequest");
                    }
                }

                private void Add(string message)
                {
                }
            }
            """;

        ImmutableArray<Diagnostic> diagnostics = await AnalyzeAsync(source);

        Assert.DoesNotContain(diagnostics, d => d.Id == CodeArchitectureAnalyzer.BlockBraceRuleId);
        Assert.DoesNotContain(diagnostics, d => d.Id == CodeArchitectureAnalyzer.IndentationRuleId);
    }

    [Fact]
    public async Task LambdaBodyStatementsFollowTheLambdaBrace()
    {
        // ═══ Real-world case (ShaderModule): a lambda passed as an argument. Its body
        // ═══ statements nest one level inside the lambda's opening brace, not inside
        // ═══ the host statement's indentation.
        const string source = """
            internal sealed class Sample
            {
                private readonly object      _runtimeState = new();
                private readonly Recomposer  _recomposition = new();
                private readonly Facade      Facade        = new();
                private readonly HotReload   _hotReload    = new();

                public void DoWork()
                {
                    _hotReload.AttachRuntimeState(
                        _runtimeState,
                        result =>
                        {
                            _recomposition.Publish(result);
                            Facade.RefreshRuntime(result);
                        }
                    );
                }
            }
            """;

        ImmutableArray<Diagnostic> diagnostics = await AnalyzeAsync(source);

        Assert.DoesNotContain(diagnostics, d => d.Id == CodeArchitectureAnalyzer.IndentationRuleId);
    }

    [Fact]
    public async Task TryInsideLambdaBodyNestsBelowTheLambdaBrace()
    {
        // ═══ Real-world case (ShaderHotReloadCoordinator): a try/catch/finally inside
        // ═══ a lambda argument body. The try statement sits one level inside the
        // ═══ lambda brace; its block statements one level deeper.
        const string source = """
            internal sealed class Sample
            {
                public void DoWork()
                {
                    Register(
                        key =>
                        {
                            try
                            {
                                Process(key);
                            }
                            finally
                            {
                                key.Dispose();
                            }
                        }
                    );
                }

                private void Process(string key)
                {
                }

                private void Register(Func<string, int> callback)
                {
                }
            }
            """;

        ImmutableArray<Diagnostic> diagnostics = await AnalyzeAsync(source);

        Assert.DoesNotContain(diagnostics, d => d.Id == CodeArchitectureAnalyzer.IndentationRuleId);
        Assert.DoesNotContain(diagnostics, d => d.Id == CodeArchitectureAnalyzer.BlockBraceRuleId);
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

    [Fact]
    public async Task IndentedLeadingCommaIsNotFlagged()
    {
        // ═══ A leading comma on its own parameter line carries only indentation before
        // ═══ it — that whitespace is structural, not spacing (real-world case: VulkanContext).
        const string source = """
            internal sealed class Sample
            {
                public void DoWork()
                {
                    Calculate(1);
                }

                private void Calculate(
                    int a
                    , int b
                    )
                {
                }
            }
            """;

        ImmutableArray<Diagnostic> diagnostics = await AnalyzeAsync(source);

        Assert.DoesNotContain(diagnostics, d => d.Id == CodeArchitectureAnalyzer.CommaSpacingRuleId);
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
    // ════════════════════════════════════════════════════════════════════════════════
    // PHASE 9 — CONTROL FLOW SPACING (TKE044 extension)
    // ════════════════════════════════════════════════════════════════════════════════
    [Fact]
    public async Task GluedIfReturnIsFlagged()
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

        ImmutableArray<Diagnostic> diagnostics = await AnalyzeAsync(source);

        Assert.Contains(diagnostics, d => d.Id == CodeArchitectureAnalyzer.IndentationRuleId);
    }

    [Fact]
    public async Task SeparatedIfReturnIsAccepted()
    {
        const string source = """
            internal sealed class Sample
            {
                public int DoWork(bool flag)
                {
                    if (flag)
                        return 1;

                    return 0;
                }
            }
            """;

        ImmutableArray<Diagnostic> diagnostics = await AnalyzeAsync(source);

        Assert.DoesNotContain(diagnostics, d => d.Id == CodeArchitectureAnalyzer.IndentationRuleId);
    }

    [Fact]
    public async Task ElseIfChainOnElseLineIsNotFlagged()
    {
        // ═══ "} else if (x)" keeps the if on the else line; that is valid style.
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
                    else
                    {
                        ProcessFallback();
                    }
                }

                private void Process()
                {
                }

                private void ProcessOther()
                {
                }

                private void ProcessFallback()
                {
                }
            }
            """;

        ImmutableArray<Diagnostic> diagnostics = await AnalyzeAsync(source);

        Assert.DoesNotContain(diagnostics, d => d.Id == CodeArchitectureAnalyzer.IndentationRuleId);
    }

    [Fact]
    public async Task GluedLoopBodyIsFlagged()
    {
        const string source = """
            internal sealed class Sample
            {
                public void DoWork()
                {
                    for (int i = 0; i < 10; i++) ProcessItem(i);
                }

                private void ProcessItem(int index)
                {
                }
            }
            """;

        ImmutableArray<Diagnostic> diagnostics = await AnalyzeAsync(source);

        Assert.Contains(diagnostics, d => d.Id == CodeArchitectureAnalyzer.IndentationRuleId);
    }

    // ════════════════════════════════════════════════════════════════════════════════
    // PHASE 10 — BLOCK BRACES (TKE045)
    // ════════════════════════════════════════════════════════════════════════════════
    [Fact]
    public async Task AllmanBlockBracesAreAccepted()
    {
        const string source = """
            internal sealed class Sample
            {
                public void DoWork(bool flag)
                {
                    if (flag)
                    {
                        Process();
                    }
                }

                private void Process()
                {
                }
            }
            """;

        ImmutableArray<Diagnostic> diagnostics = await AnalyzeAsync(source);

        Assert.DoesNotContain(diagnostics, d => d.Id == CodeArchitectureAnalyzer.BlockBraceRuleId);
    }

    [Fact]
    public async Task GluedBlockBracesAreFlagged()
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

        ImmutableArray<Diagnostic> diagnostics = await AnalyzeAsync(source);

        Assert.Contains(diagnostics, d => d.Id == CodeArchitectureAnalyzer.BlockBraceRuleId);
    }

    [Fact]
    public async Task MethodBlockBraceOnOwnLineIsAccepted()
    {
        // ═══ The opening brace of a method body stands on its own line at the
        // ═══ declaration column (phase 10.2).
        const string source = """
            internal sealed class Sample
            {
                public void DoWork()
                {
                }
            }
            """;

        ImmutableArray<Diagnostic> diagnostics = await AnalyzeAsync(source);

        Assert.DoesNotContain(diagnostics, d => d.Id == CodeArchitectureAnalyzer.BlockBraceRuleId);
    }

    // ════════════════════════════════════════════════════════════════════════════════
    // PHASE 11 — ARGUMENT LIST REGRESSIONS (TKE038)
    // ════════════════════════════════════════════════════════════════════════════════
    [Fact]
    public async Task NestedArrayArgumentWithoutBlankLinesIsAccepted()
    {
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

        ImmutableArray<Diagnostic> diagnostics = await AnalyzeAsync(source);

        Assert.DoesNotContain(diagnostics, d => d.Id == CodeArchitectureAnalyzer.ArgumentListIntegrityRuleId);
    }

    [Fact]
    public async Task CollectionInitializerArgumentWithoutBlankLinesIsAccepted()
    {
        const string source = """
            internal sealed class Sample
            {
                public void DoWork()
                {
                    Register(
                        new List<string>
                        {
                            "x"
                        },
                        named: 3
                    );
                }

                private void Register(List<string> values, int named)
                {
                }
            }
            """;

        ImmutableArray<Diagnostic> diagnostics = await AnalyzeAsync(source);

        Assert.DoesNotContain(diagnostics, d => d.Id == CodeArchitectureAnalyzer.ArgumentListIntegrityRuleId);
    }

    [Fact]
    public async Task BlankLineBeforeClosingArgumentParenthesisIsAccepted()
    {
        // ═══ The trailing comma before ")" carries no blank-line requirement; the
        // ═══ check only covers gaps BETWEEN arguments.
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

                private void Calculate(int a, int b)
                {
                }
            }
            """;

        ImmutableArray<Diagnostic> diagnostics = await AnalyzeAsync(source);

        Assert.DoesNotContain(diagnostics, d => d.Id == CodeArchitectureAnalyzer.ArgumentListIntegrityRuleId);
    }

    // ════════════════════════════════════════════════════════════════════════════════
    // PHASE 12 — UNICODE PRESERVATION
    // ════════════════════════════════════════════════════════════════════════════════
    [Fact]
    public async Task SectionCommentUnicodeIsAcceptedByAllRules()
    {
        // ═══ Section comments with box-drawing characters and emojis must not trigger
        // ═══ any diagnostic; the formatter preserves them verbatim.
        const string source = """
            internal sealed class Sample
            {
                // ════════════════════════════════════════════════════════════════════
                // 🖨️ Logger for input subsystem lifecycle diagnostics.
                // ════════════════════════════════════════════════════════════════════
                public void DoWork()
                {
                }
            }
            """;

        ImmutableArray<Diagnostic> diagnostics = await AnalyzeAsync(source);

        Assert.Empty(diagnostics);
    }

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
    // PHASE 13 — USING ORDER (TKE046)
    // ════════════════════════════════════════════════════════════════════════════════
    [Fact]
    public async Task CanonicalUsingOrderIsAccepted()
    {
        // ═══ The user's reference example: engine layer groups separated by one
        // ═══ blank line, alphabetical inside the group.
        const string source = """
            using TKingEngine.Internal.Shader.Compiler;
            using TKingEngine.Internal.Shader.Domain;

            using TKingEngine.Modules.Shader.Compilation.Resolution;
            using TKingEngine.Modules.Shader.Compilation.Resolver;
            using TKingEngine.Modules.Shader.Compilation.Validator.Request;
            using TKingEngine.Modules.Shader.Compilation.Validator.Result;

            internal sealed class Sample
            {
            }
            """;

        ImmutableArray<Diagnostic> diagnostics = await AnalyzeAsync(source);

        Assert.Empty(diagnostics);
    }

    [Fact]
    public async Task MissingBlankLineBetweenUsingGroupsIsFlagged()
    {
        const string source = """
            using TKingEngine.Internal.Shader.Compiler;
            using TKingEngine.Internal.Shader.Domain;
            using TKingEngine.Modules.Shader.Compilation.Resolution;

            internal sealed class Sample
            {
            }
            """;

        ImmutableArray<Diagnostic> diagnostics = await AnalyzeAsync(source);

        Assert.Contains(diagnostics, d => d.Id == CodeArchitectureAnalyzer.UsingOrderRuleId);
    }

    [Fact]
    public async Task OutOfOrderUsingGroupsAreFlagged()
    {
        const string source = """
            using TKingEngine.Modules.Shader.Compilation.Resolver;

            using TKingEngine.API.Core.Engine;

            internal sealed class Sample
            {
            }
            """;

        ImmutableArray<Diagnostic> diagnostics = await AnalyzeAsync(source);

        Assert.Contains(diagnostics, d => d.Id == CodeArchitectureAnalyzer.UsingOrderRuleId);
    }

    [Fact]
    public async Task NonAlphabeticalUsingsWithinGroupAreFlagged()
    {
        const string source = """
            using TKingEngine.Modules.Shader.Compilation.Validator.Result;
            using TKingEngine.Modules.Shader.Compilation.Resolver;

            internal sealed class Sample
            {
            }
            """;

        ImmutableArray<Diagnostic> diagnostics = await AnalyzeAsync(source);

        Assert.Contains(diagnostics, d => d.Id == CodeArchitectureAnalyzer.UsingOrderRuleId);
    }

    [Fact]
    public async Task BlankLineInsideUsingGroupIsFlagged()
    {
        const string source = """
            using TKingEngine.Modules.Shader.Compilation.Resolver;

            using TKingEngine.Modules.Shader.Compilation.Validator.Result;

            internal sealed class Sample
            {
            }
            """;

        ImmutableArray<Diagnostic> diagnostics = await AnalyzeAsync(source);

        Assert.Contains(diagnostics, d => d.Id == CodeArchitectureAnalyzer.UsingOrderRuleId);
    }

    [Fact]
    public async Task FullGroupOrderIsAccepted()
    {
        const string source = """
            using System;
            using System.Collections.Generic;

            using Microsoft.Extensions.DependencyInjection;

            using SilkNet.Core;

            using TKingEngine.API.Core.Engine;
            using TKingEngine.API.Infrastructure.Logger;

            using TKingEngine.Internal.Core.Threading;

            using TKingEngine.Root.Engine;

            internal sealed class Sample
            {
            }
            """;

        ImmutableArray<Diagnostic> diagnostics = await AnalyzeAsync(source);

        Assert.Empty(diagnostics);
    }

    [Fact]
    public async Task AliasUsingsFormTheirOwnGroupAtTheEnd()
    {
        const string source = """
            using TKingEngine.API.Core.Engine;

            using EngineGraphicsConfig = TKingEngine.Internal.Graphics.Config.GraphicsConfig;

            internal sealed class Sample
            {
            }
            """;

        ImmutableArray<Diagnostic> diagnostics = await AnalyzeAsync(source);

        Assert.Empty(diagnostics);
    }

    [Fact]
    public async Task AliasUsingAheadOfEngineGroupsIsFlagged()
    {
        const string source = """
            using EngineGraphicsConfig = TKingEngine.Internal.Graphics.Config.GraphicsConfig;

            using TKingEngine.API.Core.Engine;

            internal sealed class Sample
            {
            }
            """;

        ImmutableArray<Diagnostic> diagnostics = await AnalyzeAsync(source);

        Assert.Contains(diagnostics, d => d.Id == CodeArchitectureAnalyzer.UsingOrderRuleId);
    }

    // ════════════════════════════════════════════════════════════════════════════════
    // TKE047 — MULTILINE BASE LIST
    // ════════════════════════════════════════════════════════════════════════════════
    [Fact]
    public async Task ThreeBaseTypesOnSingleLineIsFlagged()
    {
        const string source = """
            internal sealed class Sample : IModule, IContract, ILoader
            {
            }
            """;

        ImmutableArray<Diagnostic> diagnostics = await AnalyzeAsync(source);

        Assert.Contains(diagnostics, d => d.Id == CodeArchitectureAnalyzer.MultilineBaseListRuleId);
    }

    [Fact]
    public async Task TwoBaseTypesOnSingleLineIsAccepted()
    {
        const string source = """
            internal sealed class Sample : IModule, IContract
            {
            }
            """;

        ImmutableArray<Diagnostic> diagnostics = await AnalyzeAsync(source);

        Assert.DoesNotContain(diagnostics, d => d.Id == CodeArchitectureAnalyzer.MultilineBaseListRuleId);
    }

    [Fact]
    public async Task ThreeBaseTypesAcrossMultipleLinesIsAccepted()
    {
        const string source = """
            internal sealed class Sample :
                IModule,
                IContract,
                ILoader
            {
            }
            """;

        ImmutableArray<Diagnostic> diagnostics = await AnalyzeAsync(source);

        Assert.DoesNotContain(diagnostics, d => d.Id == CodeArchitectureAnalyzer.MultilineBaseListRuleId);
    }

    // ════════════════════════════════════════════════════════════════════════════════
    // TKE048 — BLANK LINE BEFORE DOCUMENTATION COMMENT
    // ════════════════════════════════════════════════════════════════════════════════
    [Fact]
    public async Task MemberDocumentationWithoutPrecedingBlankLineIsFlagged()
    {
        const string source = """
            internal sealed class Sample
            {
                private readonly int _value;

                public int Value { get; }
                /// <summary>Second property.</summary>
                public int Other { get; }
            }
            """;

        ImmutableArray<Diagnostic> diagnostics = await AnalyzeAsync(source);

        Assert.Contains(diagnostics, d => d.Id == CodeArchitectureAnalyzer.BlankLineBeforeDocCommentRuleId);
    }

    [Fact]
    public async Task MemberDocumentationWithPrecedingBlankLineIsAccepted()
    {
        const string source = """
            internal sealed class Sample
            {
                private readonly int _value;

                public int Value { get; }

                /// <summary>Second property.</summary>
                public int Other { get; }
            }
            """;

        ImmutableArray<Diagnostic> diagnostics = await AnalyzeAsync(source);

        Assert.DoesNotContain(diagnostics, d => d.Id == CodeArchitectureAnalyzer.BlankLineBeforeDocCommentRuleId);
    }

    // ════════════════════════════════════════════════════════════════════════════════
    // TKE049 — NESTED TYPE SEPARATION
    // ════════════════════════════════════════════════════════════════════════════════
    [Fact]
    public async Task NestedClassIsFlagged()
    {
        const string source = """
            internal sealed class Outer
            {
                private sealed class Helper
                {
                }
            }
            """;

        ImmutableArray<Diagnostic> diagnostics = await AnalyzeAsync(source);

        Assert.Contains(diagnostics, d => d.Id == CodeArchitectureAnalyzer.NestedTypeSeparationRuleId);
    }

    [Fact]
    public async Task NestedRecordAndEnumAreAccepted()
    {
        const string source = """
            internal sealed class Outer
            {
                private sealed record HelperRecord(int Value);

                private enum HelperStatus
                {
                    A,
                    B
                }
            }
            """;

        ImmutableArray<Diagnostic> diagnostics = await AnalyzeAsync(source);

        Assert.DoesNotContain(diagnostics, d => d.Id == CodeArchitectureAnalyzer.NestedTypeSeparationRuleId);
    }

    // ════════════════════════════════════════════════════════════════════════════════
    // TKE050 — TOP-LEVEL TYPE SEPARATION
    // ════════════════════════════════════════════════════════════════════════════════
    [Fact]
    public async Task MultipleTopLevelTypesInOneFileAreFlagged()
    {
        const string source = """
            internal sealed class Contract
            {
            }

            internal enum ContractStatus
            {
                A,
                B
            }
            """;

        ImmutableArray<Diagnostic> diagnostics = await AnalyzeAsync(source);

        Diagnostic diagnostic = Assert.Single(
            diagnostics,
            d => d.Id == CodeArchitectureAnalyzer.TopLevelTypeSeparationRuleId
            );

        Assert.Contains("ContractStatus", diagnostic.GetMessage(), StringComparison.Ordinal);
        Assert.Contains("Contract", diagnostic.GetMessage(), StringComparison.Ordinal);
    }

    [Fact]
    public async Task ExtraTypesInsideNamespaceBlocksAreFlagged()
    {
        const string source = """
            namespace Sample.Contracts
            {
                internal sealed class First
                {
                }

                internal sealed record Second(int Value);
            }
            """;

        ImmutableArray<Diagnostic> diagnostics = await AnalyzeAsync(source);

        Assert.Single(diagnostics, d => d.Id == CodeArchitectureAnalyzer.TopLevelTypeSeparationRuleId);
    }

    [Fact]
    public async Task SingleTopLevelTypePerFileIsAccepted()
    {
        const string source = """
            namespace Sample.Contracts;

            internal sealed record Descriptor(string Value);
            """;

        ImmutableArray<Diagnostic> diagnostics = await AnalyzeAsync(source);

        Assert.DoesNotContain(diagnostics, d => d.Id == CodeArchitectureAnalyzer.TopLevelTypeSeparationRuleId);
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
