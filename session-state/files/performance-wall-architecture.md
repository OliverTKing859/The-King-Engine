# TKingEngine Performance Wall — Architecture Proposal (Phase 1 output)

## Current state

All allocation tests live inside `TKingEngine.Test` under `Core/GcAllocation/`:

```
TKingEngine.Test/
  Core/
	GcAllocation/
	  AllocationBudgets.cs              ← NEW: central budget registry
	  AllocationBaselineTests.cs        ← Stage-2 measurement tests (no enforcement)
	  AllocationRegressionGuardTests.cs ← Stage-5 enforcement tests (CI-blocking)
	  AllocationMeasurementHelper.cs    ← Thread-local GC measurement utility
	  GcAllocationCollection.cs         ← xUnit collection (no parallelism)
```

This is appropriate for Phase 1. The allocation tests are xUnit tests and belong with the rest of the correctness/regression suite.

---

## Proposed full Performance Wall structure

```
TKingEngine.Test/                              ← Correctness Wall + Allocation Wall (xUnit)
  Core/GcAllocation/                           ← Keep here — xUnit, CI-blocking

TKingEngine.Performance/                       ← NEW project group (Phase 2+)
  TKingEngine.Performance.Benchmarks/          ← BenchmarkDotNet microbenchmarks
	Allocation/                                ← Allocation-focused BDN benchmarks
	Messaging/                                 ← Event bus, diagnostics throughput
	Mathematics/                               ← Mat4x4, vector math hot paths

  TKingEngine.Performance.FramePipeline/       ← BenchmarkDotNet frame simulation
	Simulation/                                ← Synthetic frame pipeline cycles
	RendererManager/                           ← PrepareFrame, RenderFrame dispatch

  TKingEngine.Performance.GcSoak/             ← Extended GC soak / pressure tests
	Soak/                                      ← Long-running allocation pressure runs
	(can be xUnit with longer timeouts, or BDN MemoryDiagnoser)

  TKingEngine.Performance.Rendering/          ← Phase 3+ (requires GPU harness)
	(blocked on GPU CI and surface abstraction)

  TKingEngine.Performance.Shared/             ← Shared utilities
	Infrastructure/AllocationMeasurementHelper.cs  ← Mirror / promote from Test
	Infrastructure/AllocationBudgets.cs            ← Shared budgets (if BDN needs them)
```

### Key rules for the Performance project

1. **No BenchmarkDotNet inside xUnit tests.** BDN requires a dedicated console runner;
   mixing it with xUnit causes incorrect timings and process conflicts.
2. **`TKingEngine.Performance.*` projects are NEVER IsTestProject=true** unless they
   use a test runner (e.g., GcSoak may use xUnit).
3. **Benchmarks are never CI-blocking by default.** They run as optional scheduled
   pipeline steps or on demand.
4. **Allocation regression guards stay in `TKingEngine.Test`.** They are fast (< 2 s
   for the full GcAllocation suite), use zero external tooling, and are CI-safe.

---

## Decision: do NOT create TKingEngine.Performance for Phase 1

Phase 1 delivers only:
- Fixed allocation regression tests (done)
- `AllocationBudgets.cs` (done)
- Improved `AllocationMeasurementHelper` documentation (done)

**The `TKingEngine.Performance` project group is not created until Phase 2 is approved.**
Creating the project structure ahead of any concrete benchmark would be proliferation
without value.

---

## Phase 2 prerequisites

Before expanding into CPU benchmarks, frame-pipeline measurements, or soak testing:

1. **Architectural approval** for the `TKingEngine.Performance` project group (this proposal).
2. **BenchmarkDotNet integration decision** — which version, global.json pin, whether
   the performance projects share a separate `global.json` to avoid SDK churn.
3. **CI step design** — whether performance runs are manual-trigger, nightly, or PR-gated
   (and with what regression threshold). Do not add BDN to the existing test step.
4. **Frame-pipeline harness scope** — synthetic FrameContext loop vs. real
   `RendererManager.PrepareFrame` integration. Requires defining what "a frame" is
   in an isolated benchmark context (no Vulkan, no window).
5. **GcSoak timeout policy** — how long soak tests run in CI vs. local.
6. **Rendering benchmark prerequisite** — GPU CI runner availability, surface/backend
   mock strategy, and whether rendering benchmarks run headless.

---

## Release measurement evidence (Phase 1 baseline)

Runtime: net10.0 · .NET 10.0.14 · Release x64 · Windows · 2026-11-10

| Candidate | Measured | Budget | Notes |
|---|---|---|---|
| DiagnosticsStore.Publish* | 256 bytes/call | 320 | Intentional: EngineDiagnosticsSnapshot |
| EnterRole(Platform) | 80 bytes/call | 128 | Intentional: RoleFrame + RoleScope |
| FrameContextSnapshot.Capture | 264 bytes/call | 320 | Intentional: cross-thread handoff |
| new RenderFrame() | 120 bytes/call | 160 | Intentional: frame transfer object |
| IsEnabled (level below min) | 0 bytes/call | 0 | Eliminated early |
| IsEnabled (cached category) | 0 bytes/call | 0 | Category string cached |
| Single $"..." Trace disabled | 0 bytes/call | 0 | Handler short-circuits |
| Guarded LogDiagnosticTiming | 0 bytes/call | 0 | `if (traceEnabled)` guard works |
| Multi-part $"..."+"..." Trace | 0 bytes/call | N/A | JIT-eliminated (NullLoggerBase stub)* |
| $"..." stage parameter | 56 bytes/call | N/A | String param materializes before call |
| 3× ToArray (200v/300i/8c) | 1504 bytes/call | N/A | Baseline only; architectural |

*The multi-part concat baseline measures 0 bytes in Release because the JIT devirtualizes
NullLoggerBase.Trace (empty body) and eliminates the string-building as dead code. In
production with a non-trivial logger the allocation occurs. See AllocationMeasurementHelper
JIT warning.
