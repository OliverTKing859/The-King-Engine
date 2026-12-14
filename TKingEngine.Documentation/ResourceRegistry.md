# Resource registration and voxel content

`IAssets.CreateContentRegistry()` creates an independent registration session. Load
version 1 JSON through `IAssets.LoadText`, then register textures, materials,
models, and blocks with provenance. Check every `RegistrationResult`. Call
`Finalize(airId)` before obtaining runtime block IDs. The chosen air definition
must be invisible, non-solid, non-occluding, non-colliding, and replaceable.
Air gets runtime ID zero; all other IDs are assigned by canonical resource ID.
The runtime IDs are specific to the finalized session and are not save IDs.

Resource IDs have the form `namespace:path`, are canonicalized to lowercase,
and reject empty or traversal path segments. Resource types have independent
registries. CyA authors block definitions under `assets/base/blocks/`, models
under `assets/base/models/blocks/`, materials under `assets/base/materials/blocks/`,
and texture metadata beside the images under `assets/base/textures/blocks/`.
The reusable cube model is engine-owned under `engine-assets/base/models/blocks/`.
Texture definitions map resource IDs to explicit asset-mount paths; the mount
identifies physical storage, not resource ownership.

The initial model format supports cube geometry, six named faces, normalized UV
rectangles, parent references, and per-face material slots. Parent resolution
occurs before finalization and reports missing parents and cycles. It does not
yet support arbitrary model elements, transformations, or animated textures.

`IAssets.ResolveTexture` reports a missing file and returns an engine-generated
magenta/black checkerboard. A game may supply an override with
`SetFallbackTexture`; this texture is not a gameplay block. Missing models and
materials currently prevent content finalization with diagnostics rather than
rendering a placeholder.

Use one `IWorldBlockSession` per loaded world. Its chunk snapshots serialize
versioned palette entries as resource IDs plus optional opaque JSON state and
cell palette indices. Unknown IDs receive world-scoped runtime handles, remain
distinct from registered blocks and other missing resources, and survive a
save/load/reinstall cycle. Preserve the palette indices when editing or saving;
runtime IDs alone cannot reconstruct per-entry state. This is a chunk codec,
not a complete world save manager: metadata, chunk coordination, and missing
block rendering remain to be integrated by a world system.
