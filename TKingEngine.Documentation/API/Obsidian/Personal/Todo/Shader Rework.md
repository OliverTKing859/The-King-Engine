# TKingEngine – SHADER REWORK

**Document Type:** Architectural Foundation  
**Status:** Foundation – Architecture Planning  
**Scope:** TKingEngine Shader System  
**Implementation Status:** Not Started

---

# 1. Vision

The TKingEngine Shader System is intended to become a general-purpose, extensible and backend-independent shader management and processing system.

It must not be designed as a thin shader compiler wrapper or as a Vulkan-specific shader loading mechanism.

The Shader System must provide a unified foundation for traditional graphics rendering, compute workloads, GPU-driven rendering and future graphics execution models.

The architecture must support the long-term evolution of TKingEngine without forcing shader functionality into the Graphics abstraction, compiler wrappers, renderer or game-specific systems.

The Shader System should provide a coherent workflow from shader source discovery and processing to compilation, program composition, validation, artifact management, pipeline integration and hot reload.

## 1.1 Core Goals

- Support traditional 2D and 3D rendering.
- Support combined 2D and 3D rendering workflows.
- Support Compute Shaders as first-class shader programs.
- Enable GPU-driven workloads, including GPU-based voxel meshing.
- Support multiple graphics APIs and compiler technologies.
- Provide a backend-neutral logical shader model.
- Support shader variants and multiple entry points.
- Support reflection and shader interface validation.
- Support thread-safe shader processing and compilation.
- Support dependency-aware hot reload.
- Provide a developer-friendly public API.
- Allow future modding and shader extensibility.
- Preserve clear architectural ownership and lifecycle boundaries.

# 2. Architectural Principles

## 2.1 Separation of Responsibilities

Shader source assets, compiler technologies, logical shader programs, GPU resources and execution systems must remain separate responsibilities.

The Shader System must orchestrate shader-related workflows without becoming responsible for general graphics execution, GPU memory management or rendering.

## 2.2 Backend Independence

The logical Shader System must not depend on a specific graphics API.

Vulkan, OpenGL and DirectX 12 must be integrated through the Graphics infrastructure and backend-specific implementations.

Shader processing and logical program management must not be designed around Vulkan-specific assumptions.

## 2.3 Compiler Independence

The Shader System must not be permanently bound to one compiler implementation, source language or output format.

Compiler integrations must be replaceable and extensible.

Compiler capabilities, targets, formats and limitations must be represented explicitly rather than assumed.

## 2.4 First-Class Compute Support

Compute Shader workflows must not be treated as an extension of a vertex/fragment-only graphics pipeline.

Graphics Programs and Compute Programs must have distinct logical representations and validation requirements while sharing common shader infrastructure where appropriate.

## 2.5 Thread Safety and Thread Ownership

Shader processing, compilation, logical registry updates and GPU resource operations must follow TKingEngine's thread ownership model.

Thread-safe operations must be separated from operations requiring graphics-thread affinity.

Compilation must not unnecessarily block the render thread.

## 2.6 Extensibility Without Premature Complexity

The architecture must allow future compiler implementations, graphics APIs, execution models, shader variants and developer workflows.

However, future extensibility must not justify unnecessary projects, abstractions or implementations before their requirements are established.

# 3. Architectural Ownership

## 3.1 TKE.Assets

The Asset System owns asset discovery, mounting, logical asset identity, source access, provenance, content information and generic asset change detection.

It provides the Shader System with access to shader source assets and their dependencies.

Asset ownership includes engine-owned, game-owned and potentially mod-owned assets.

The Asset System must not own shader compilation, shader program composition, GPU pipeline creation or shader-specific reload policies.

## 3.2 TKE.Modules.Shader

The Shader Module is the central Shader System.

It owns the logical shader workflow and orchestration.

Responsibilities include:

- Shader asset and source management coordination.
- Shader processing orchestration.
- Compilation request management.
- Compiler selection and resolution coordination.
- Compiled artifact management.
- Artifact registry and identity.
- Shader program composition.
- Graphics and compute program management.
- Shader variants.
- Reflection coordination.
- Shader interface validation.
- Shader dependency management.
- Shader-specific hot reload.
- Compilation generations and stale-result handling.
- Developer-facing shader access and workflow.
- Shader System lifecycle and coordination.

The Shader Module must remain independent of concrete compiler implementations and native graphics API objects.

## 3.3 TKE.Infrastructure.ShaderCompiler

The Shader Compiler Infrastructure provides technology-specific compiler wrappers and integrations.

It is responsible for interfacing with concrete shader compiler technologies, their native APIs, libraries and associated resources.

Initial and potential integrations include:

- Shaderc.
- DXC.
- Future compiler technologies where justified.

Responsibilities include:

- Concrete compiler wrappers.
- Native compiler API integration.
- Compiler-specific resource handling.
- Compiler-specific option translation.
- Compiler-specific diagnostics integration.
- Compiler context and native resource handling where applicable.
- Exposing supported capabilities to the Shader System through defined contracts.

The Shader Compiler Infrastructure does not own the logical Shader System, shader program management, variant management, hot reload policy or GPU pipeline creation.

The actual compilation workflow, compiler orchestration, compilation requests, compiler selection policy and logical compiler service belong to TKE.Modules.Shader.

## 3.4 TKE.Graphics

TKE.Graphics provides backend-neutral GPU and graphics abstractions.

Shader-related responsibilities may include:

- GPU shader module abstractions.
- Resource binding concepts.
- Resource layout descriptions.
- Pipeline layout descriptions.
- Graphics pipeline descriptions.
- Compute pipeline descriptions.
- Backend-neutral GPU execution interfaces.
- Shader-related GPU contracts required by graphics integrations.

TKE.Graphics must not own:

- Shader compiler implementations.
- Shader source loading.
- Asset mount resolution.
- Shader preprocessing.
- Compiler selection.
- Shader variant orchestration.
- Shader-specific hot reload.
- Game-specific shader workflows.

TKE.Graphics must not assume SPIR-V as its universal shader representation.

## 3.5 TKE.Infrastructure.Graphics.Integration

The Graphics Integration layer provides concrete graphics API implementations.

Supported and planned integrations include:

- Vulkan.
- OpenGL.
- DirectX 12.

Responsibilities include:

- Native shader module creation.
- Native resource and binding layout translation.
- Native pipeline layout creation.
- Native graphics pipeline creation.
- Native compute pipeline creation.
- API-specific pipeline management.
- API-specific synchronization.
- API-specific resource lifetime.
- Native GPU resource replacement.
- API-specific shader and pipeline validation where required.

Graphics Integration consumes backend-neutral graphics contracts and suitable compiled shader inputs.

It must not become the owner of shader source processing, general compilation orchestration or shader asset identity.

## 3.6 Renderer and Compute Systems

The Renderer and dedicated Compute Systems own shader usage and GPU execution workflows.

Responsibilities may include:

- Render pipeline usage.
- Material integration.
- Render pass and rendering workflow integration.
- Compute dispatch scheduling.
- Command recording.
- GPU resource usage.
- Synchronization.
- Work scheduling.
- GPU-driven execution workflows.
- Mesh generation workflows.

These systems consume Shader System capabilities but must not absorb the logical Shader System itself.

## 3.7 Root and Composition

Root remains responsible for composition and lifecycle wiring.

It must not implement shader processing, compiler selection, artifact management, shader program logic or hot reload behavior.

Concrete compiler integrations and required services must be wired through the established TKingEngine composition architecture.

# 4. Shader System Conceptual Model

The architecture must distinguish the following logical concepts:

## 4.1 Shader Source Asset

Represents the source asset and its logical identity.

Examples:

- `engine://shaders/ui/ui.vert`
- `game://shaders/voxel/mesh.comp`

Source ownership and provenance must remain independent of the compilation target.

## 4.2 Shader Source Unit

Represents processed or processable shader source content, including relevant source information, dependencies, language and source identity.

## 4.3 Compilation Request

Represents the complete compilation intent.

It must be capable of expressing the required source, stage, entry point, target, compiler requirements, options and relevant configuration.

## 4.4 Compiled Shader Artifact

Represents immutable compiler output.

An artifact must have a meaningful identity and sufficient metadata to distinguish different compilation results.

It must not be identified solely by a file path or shader stage.

## 4.5 Shader Program

Represents a logical executable composition of shader stages or entry points.

Graphics Programs and Compute Programs must be distinguishable.

The architecture must not enforce a universal Vertex/Fragment-only program model.

## 4.6 Shader Variant

Represents a distinct shader/program configuration resulting from relevant defines, specialization, options or other variant-defining configuration.

Variant identity and management must be explicit and must avoid uncontrolled variant growth.

## 4.7 Pipeline

Represents the GPU execution configuration created around a logical program and its required graphics or compute state.

Pipeline creation and native pipeline lifetime belong to Graphics Integration.

## 4.8 Native GPU Resource

Represents an API-specific GPU object such as a Vulkan shader module or pipeline, OpenGL program or DirectX 12 pipeline state object.

Native GPU resources must remain distinct from source assets, compiled artifacts and logical programs.

# 5. Compilation Architecture

The Shader System must provide a compiler-independent compilation workflow.

Compilation requests must be capable of representing:

- Source language.
- Shader stage.
- Entry point.
- Target API.
- Target format.
- Target profile or shader model.
- Defines.
- Include configuration.
- Compiler options.
- Optimization configuration.
- Debug information configuration.
- Relevant compilation policy.
- Cancellation.
- Required diagnostics.
- Relevant dependency information.

Compiler integrations must expose or provide queryable capabilities.

The Shader System must be capable of selecting an appropriate compiler implementation based on the request, supported capabilities, configuration and availability.

Unsupported compilation requests must be rejected explicitly rather than silently producing incompatible output.

Compiler implementation details must remain isolated within their infrastructure integration.

# 6. Artifact Identity and Management

Compiled artifacts must be immutable logical results of a defined compilation request.

Artifact identity must account for relevant inputs, including:

- Source content.
- Transitive dependencies.
- Source language.
- Shader stage.
- Entry point.
- Target API.
- Target format.
- Target profile.
- Defines.
- Compiler identity and version.
- Compiler options.
- Variant configuration.
- Relevant compilation environment.

The Shader System must eventually support artifact caching and reuse.

Cache identity must be deterministic and must not rely solely on timestamps or physical file paths.

The architecture must allow memory-based caching, disk-based caching and packaged precompiled artifacts where appropriate.

Caching implementation is not a prerequisite for the initial architectural foundation.

# 7. Shader Programs and Execution Models

## 7.1 Graphics Programs

Graphics Programs represent logical shader compositions used for traditional graphics pipelines.

The architecture must not permanently limit Graphics Programs to Vertex and Fragment stages.

Additional stages may be introduced where supported by the relevant graphics API and Shader System.

## 7.2 Compute Programs

Compute Programs are first-class logical shader programs.

They must support the compilation, artifact, reflection, validation and pipeline workflows required for GPU compute execution.

Compute Programs must not be represented as incomplete Graphics Programs.

## 7.3 Future Execution Models

The architecture must remain open to future execution models such as:

- Mesh and Task Shaders.
- Ray Tracing shader groups.
- Other GPU execution models supported by future graphics API integrations.

These execution models are architectural future considerations, not immediate implementation requirements.

# 8. Reflection and Shader Interface Validation

The Shader System must eventually provide a coherent approach to shader reflection and logical interface validation.

Reflection and validation may provide information about:

- Resource bindings.
- Descriptor/resource requirements.
- Shader stage interfaces.
- Entry points.
- Specialization constants.
- Resource layouts.
- Relevant execution requirements.

The architecture must distinguish logical reflection information from API-specific native resource layout representations.

The initial implementation must not prematurely establish a reflection model that cannot accommodate different compiler technologies and graphics APIs.

Reflection and validation should be introduced incrementally as the program and graphics integration architecture becomes established.

# 9. Hot Reload

Hot Reload is a first-class Shader System responsibility.

The Asset System provides generic source change information.

The Shader Module owns the shader-specific reload workflow.

The architecture must support:

- Source change detection.
- Dependency-aware invalidation.
- Compilation generations.
- Cancellation of superseded work.
- Background compilation.
- Stale-result rejection.
- Artifact validation.
- Program/interface validation.
- Render-thread replacement coordination.
- Safe native resource replacement.
- Deferred destruction of resources in use.
- Last-known-good behavior.

Failed compilation, validation or pipeline replacement must not unnecessarily invalidate the currently working shader or pipeline.

Hot Reload must not be owned by the Asset Module or implemented as a filename-convention-based graphics backend mechanism.

# 10. Thread Safety and Lifecycle

The Shader System must integrate with the TKingEngine threading model.

The architecture must distinguish:

- Source access and processing.
- Compiler execution.
- Logical registry updates.
- Artifact publication.
- Program updates.
- GPU resource creation.
- Pipeline replacement.
- Native resource destruction.

Compilation and suitable shader processing operations should execute on worker threads where appropriate.

GPU resource creation and destruction must respect graphics thread ownership and backend requirements.

The Shader System must not introduce uncontrolled background task execution or a separate unmanaged scheduling model.

Compilation results must be published through controlled ownership and generation-aware workflows.

Shader System lifecycle behavior must align with TKingEngine's established lifecycle:

Build → Config → Wire → Validate → Activate → Runtime → Shutdown → Dispose

The lifecycle must account for compiler resources, pending compilation work, watchers, registries, logical programs and graphics-owned resources without violating ownership boundaries.

# 11. GPU-Driven Workloads and Voxel Meshing

The Shader System must provide the foundation for future GPU-driven workloads.

A primary long-term use case is GPU-based voxel meshing.

The Shader System must support the requirements of such workflows through:

- Compute shader compilation.
- Compute program management.
- Compute artifact management.
- Resource interface information.
- Reflection.
- Validation.
- Compute pipeline integration.
- Shader variants.
- Hot Reload.

The Shader System does not own voxel data, chunk scheduling, meshing algorithms, mesh buffers, dispatch scheduling, GPU resource allocation or synchronization.

These responsibilities belong to dedicated Compute, Mesh, Graphics and Renderer systems.

The Shader System provides the shader capabilities required by these systems.

# 12. Developer API and Extensibility

The Shader System must provide a developer-friendly workflow for game and engine developers.

The basic workflow should not require knowledge of concrete compiler technologies or native graphics API objects.

Advanced workflows may provide explicit control over compilation configuration, variants, targets and relevant shader capabilities.

The public API must be designed only after the logical architecture and ownership boundaries have been sufficiently established.

The architecture must support future game-owned and mod-owned shader assets through the Asset System.

Mod support must account for appropriate source isolation, include restrictions, compiler capabilities, validation and resource safety.

Mod support is a future architectural consideration and must not unnecessarily complicate the initial implementation.

# 13. Implementation Strategy

The Shader Rework must be implemented incrementally.

Each implementation phase must be based on verified repository architecture, explicit responsibilities and defined acceptance criteria.

The initial implementation roadmap should be established after the architectural foundation and relevant design decisions have been reviewed.

The rework must avoid:

- Premature creation of numerous projects.
- Unnecessary duplication of abstractions.
- Immediate implementation of all future graphics APIs.
- Premature public API finalization.
- Unnecessary renderer or graphics redesign.
- Implementing future execution models before their requirements are established.
- Mixing shader compilation with GPU execution.
- Making transitional architecture permanent.

Existing infrastructure should be reused where appropriate, but transitional constraints must not dictate the future architecture.

# 14. Architectural Invariants

The following principles must remain true throughout the Shader Rework:

1. TKE.Graphics remains backend-neutral.
2. Compiler implementations remain infrastructure integrations.
3. The Shader Module owns shader workflow orchestration.
4. Assets own generic asset discovery, source access and source ownership.
5. Graphics Integration owns native GPU shader and pipeline implementation.
6. Shader source assets, compiled artifacts, logical programs, pipelines and native resources remain distinct concepts.
7. Graphics Programs and Compute Programs are first-class, distinct execution models.
8. Shader compilation must not unnecessarily block the render thread.
9. GPU resource operations must respect graphics thread ownership.
10. Hot Reload is shader-domain behavior.
11. Hot Reload must be dependency-aware and generation-aware.
12. Failed shader updates must preserve working resources whenever possible.
13. Compiler and target capabilities must be explicit.
14. Shader System architecture must not be permanently bound to Vulkan or SPIR-V.
15. Future extensibility must not become a justification for premature complexity.
16. Root remains composition-only.
17. Renderer and Compute Systems consume shader capabilities rather than owning shader orchestration.
18. Architectural decisions must be verified against the actual repository before implementation.

# 15. Foundation Status

This document establishes the architectural vision, principles, ownership boundaries and long-term direction of the TKingEngine Shader Rework.

It does not define every implementation detail, interface, class, project structure or compilation strategy.

Those decisions must be developed through dedicated architecture and implementation planning.

This Foundation is the reference point for subsequent Shader Rework discussions, audits, design decisions and implementation phases.
