# CyA – Next Steps & Technical Roadmap

> **Status:** First JSON-driven block-to-chunk pipeline is working.  
> **Purpose:** Capture the next architectural decisions, experiments and content goals while preserving the momentum from the first rendered chunk.

---

## 1. Current milestone – what is already working

The first end-to-end block pipeline has been implemented and verified to a useful degree.

### Implemented

- Shared `ResourceId` and typed registries in TKE.
- Block, material and model definitions.
- JSON-driven registration of the initial blocks:
  - `createyouradventure:air`
  - `createyouradventure:stone`
  - `createyouradventure:dirt`
  - `createyouradventure:grass_block`
- Automatically assigned runtime block IDs.
- Existing chunk storage remains `ushort[16,16,16]`.
- Model-driven chunk mesh generation with material grouping.
- Face culling between neighboring opaque/full-occlusion blocks, including loaded chunk boundaries.
- Engine-owned debug texture fallback, with a CyA override.
- World palette/codec groundwork that preserves resource IDs and optional state JSON through a tested missing-mod/reinstall scenario.
- CyA loads the layered 16×16×16 test chunk.
- Workspace build passed; 718 TKE tests and 4 CyA tests passed.
- CyA rendered the test chunk with **1,536 faces in four material sections**.

### Current limitations (do not assume these are finished)

- Content definitions are loaded explicitly from `CyAGame.Initialize()`; automatic content discovery is not implemented.
- Missing-model/material fallback rendering is not finished; currently these cases produce finalization diagnostics.
- The world palette codec is not yet connected to CyA chunk save/load.
- Missing-mod blocks are not yet integrated into CyA chunks with distinct rendered placeholders.
- The top and bottom faces and debug fallback were not visually verified in the reported capture.
- Current face culling uses the block's `occlusion` setting. It does not yet support per-face model culling rules.
- `opaque` and `solid` exist as definition properties but do not currently drive this face-culling decision.
- The current model pipeline is primarily for opaque cube models.

---

## 2. Content architecture – separate gameplay definitions from presentation

### Goal

Make it straightforward to add and experiment with blocks through mods, while allowing texture packs to change presentation without taking ownership of gameplay rules.

### Proposed responsibility split

| Concern | Owner | Examples |
|---|---|---|
| Gameplay/block definition | Game or gameplay mod | hardness, resistance, solid, replaceable, collision, occlusion |
| Model/presentation definition | Game, mod, or permitted resource pack | geometry, parent model, UVs, face/material slots, variants |
| Texture assets | Game, mod, or texture pack | albedo, overlays, texture variations |
| Material/render configuration | Engine-facing content definition, with controlled overrides | shader/material features, render pass, blending, emission parameters |
| Runtime rendering objects | TKE runtime | GPU textures, atlas pages, descriptors, render resources |

**Important design rule:** a texture pack should not silently change gameplay properties such as collision, hardness, solidity or block identity. It should only override explicitly permitted presentation resources.

Do not expose every technical property to every pack type. Define a capability/override policy for content providers.

### To decide

- [ ] Define provider types and their permissions: base game, gameplay mod, model/resource pack, texture pack.
- [ ] Define which JSON fields are gameplay-owned, presentation-owned, or engine-internal.
- [ ] Decide whether render-related fields such as `opaque`, `solid`, `occlusion`, render pass and blending belong in block definitions, model definitions, material definitions, or a combination.
- [ ] Keep gameplay collision/solidity separate from visual opacity and face occlusion. They are related concepts, not interchangeable flags.
- [ ] Define override precedence and conflict diagnostics when multiple packs provide the same resource ID.
- [ ] Ensure pack overrides cannot change protected gameplay fields.

---

## 3. Texture organization and automatic atlas generation

### Current observation

Block JSON currently contains material references, and material definitions resolve texture paths. This works, but it can become cumbersome if every block/material has to manually declare individual texture paths.

### Proposed direction

Investigate a folder-based texture discovery and atlas pipeline, inspired by the resource organization used by Minecraft, but designed around TKE's resource system.

A possible content layout:

```text
assets/
└── base/
    ├── blocks/
    ├── models/
    │   └── blocks/
    ├── materials/
    │   └── blocks/
    └── textures/
        └── blocks/
            ├── stone.png
            ├── dirt.png
            ├── grass_block_top.png
            ├── grass_block_side.png
            └── overlays/
```

The folder structure should define a predictable resource namespace/path. JSON should refer to resource identifiers rather than arbitrary filesystem paths.

### Atlas pipeline – investigation and implementation

- [ ] Design deterministic texture discovery from configured asset roots.
- [ ] Convert discovered textures into stable resource identifiers.
- [ ] Generate one or more texture atlases from eligible texture groups.
- [ ] Generate and store UV rectangles/atlas coordinates for each texture.
- [ ] Support padding/gutters to reduce texture bleeding between atlas entries.
- [ ] Define atlas grouping rules (for example: compatible dimensions, formats, color spaces and material usage).
- [ ] Support textures that should remain standalone rather than entering an atlas.
- [ ] Ensure model/material resolution uses atlas metadata rather than hardcoded file paths.
- [ ] Make atlas generation deterministic so unchanged assets produce stable layouts where practical.
- [ ] Add diagnostics for duplicate IDs, unsupported dimensions and failed texture loads.

**GPU consideration:** an atlas can reduce texture bindings and simplify batching, but atlas size limits, mipmapping, filtering, texture-array alternatives and material compatibility must be evaluated. Do not assume one giant atlas is always optimal.

### Hot Reload / Texture Reload

- [ ] Add a development-time asset change detection mechanism.
- [ ] Add an explicit reload path for textures and atlas generation.
- [ ] Rebuild affected atlas data and UV metadata when source textures change.
- [ ] Update GPU resources safely on the correct render thread.
- [ ] Avoid invalidating unrelated block definitions or rebuilding all chunk meshes when only an unrelated texture changes.
- [ ] Track dependencies from texture → material → model/block render data → affected chunk meshes.
- [ ] Handle failed reloads safely: retain the last valid resources or use the debug fallback, with clear diagnostics.
- [ ] Provide an in-game or development command/button to trigger a full texture/content reload.

**Acceptance test:** edit and save a 16×16 texture while CyA is running; reload it without restarting the game and verify that the rendered chunk updates correctly.

---

## 4. Content discovery and mod experimentation

### Current state

CyA currently loads JSON files explicitly from `CyAGame.Initialize()`. Automatic discovery is not implemented.

### Next steps

- [ ] Design content-provider discovery for configured asset roots.
- [ ] Discover block, material, model and texture resources by folder/convention.
- [ ] Keep discovery separate from parsing, validation, registration and finalization.
- [ ] Define deterministic load order and override precedence.
- [ ] Report missing references and duplicate resource IDs with provider/file context.
- [ ] Support development reload without requiring a full application restart where safe.
- [ ] Keep TKE generic: CyA-specific folder conventions and content belong to CyA or its content provider.

### Modding workflow target

A developer should be able to add a new block by creating the appropriate content files and assets, then reload content in-game during development.

A texture/resource pack should be able to replace permitted model and texture resources without being able to rewrite protected gameplay definitions.

---

## 5. Face culling and render behavior

### Current behavior

- The mesh builder checks the neighbor for each cube face.
- If the neighbor occludes the face, that face is omitted.
- Loaded neighboring chunks are considered at chunk boundaries.
- An unloaded neighbor is currently treated like air, so the boundary face remains visible.
- Block-level `occlusion` currently controls this decision.
- Model JSON provides face bindings, UVs and material slots, but cannot currently specify per-face culling behavior.

### Next steps

- [ ] Document the distinction between voxel face culling and GPU backface culling.
- [ ] Separate gameplay solidity, visual opacity, render pass and occlusion semantics.
- [ ] Design per-face occlusion/culling rules or masks.
- [ ] Define behavior for transparent blocks, cutout foliage, glass, partial blocks and non-cube models.
- [ ] Define chunk-boundary behavior when neighbors are unloaded, loading or being rebuilt.
- [ ] Add tests for mixed opaque/transparent neighbors and partial occlusion.
- [ ] Preserve the current simple full-cube path as an efficient special case.

Greedy Meshing remains a later optimization. First make the visibility and occlusion rules correct for the intended block types.

---

## 6. Grass presentation – overlays and bushy grass

The first grass-block texture is in place and already works in the rendered chunk. The next visual goal is to make the terrain feel more organic and less like a bare cube grid.

### Grass overlays

- [ ] Design a separate grass overlay texture/asset.
- [ ] Decide whether overlays are applied through model geometry, a dedicated render layer, or another suitable mechanism.
- [ ] Define how overlay textures are referenced and overridden by resource packs.
- [ ] Check alpha handling, cutout behavior, mipmaps and atlas compatibility.
- [ ] Verify that overlays do not create z-fighting or unnecessary opaque geometry.

### Bushy / 3D grass

Reference direction: the dense, bushy appearance of the **Grassier Grass** mod.

- [ ] Research the visual structure and behavior to reproduce the desired general effect without copying assets.
- [ ] Define a foliage/grass model strategy: crossed planes, clustered cards, instanced meshes, or another suitable representation.
- [ ] Support variation in orientation, scale and appearance to avoid obvious repetition.
- [ ] Decide whether grass is a separate plant block, a surface decoration, or a generated visual attachment to a grass block.
- [ ] Keep collision and selection behavior independent from decorative geometry.
- [ ] Ensure foliage uses an appropriate cutout/alpha render path.
- [ ] Test density and overdraw in a representative scene.

### Wind interaction

- [ ] Define wind input as a reusable world/render parameter rather than hardcoding it into grass assets.
- [ ] Prototype vertex-shader or instance-data-driven bending.
- [ ] Add per-instance phase, strength and variation so all grass does not move identically.
- [ ] Consider interaction with stronger weather later.
- [ ] Keep the animation inexpensive and avoid rebuilding chunk meshes every frame.

---

## 7. Graphics Gate – instancing experiment

Use the existing **Graphics Gate** project as a focused rendering/technology testbed before integrating complex foliage into CyA.

### Experiment goals

- [ ] Create a representative bushy-grass test scene.
- [ ] Compare ordinary mesh submission with instanced rendering.
- [ ] Test instance transforms and per-instance variation.
- [ ] Test wind animation using shader parameters or instance attributes.
- [ ] Measure draw calls, CPU submission cost, GPU time and visible instance counts.
- [ ] Test frustum culling and distance-based density/LOD.
- [ ] Evaluate whether the existing TKE renderer can support the required instancing path cleanly.
- [ ] Record findings and the recommended integration approach.

Do not introduce a CyA-specific instancing implementation if the capability belongs in reusable TKE graphics infrastructure.

---

## 8. World persistence and missing resources

The resource palette/codec groundwork exists, but it is not fully integrated into CyA chunk persistence.

- [ ] Connect the world palette codec to CyA chunk save/load.
- [ ] Preserve original Resource IDs for missing mod content.
- [ ] Ensure distinct missing resources remain distinct.
- [ ] Render a clear missing-block placeholder in chunks.
- [ ] Restore the original block when the relevant mod becomes available again.
- [ ] Preserve optional state/property payloads through load/save cycles.
- [ ] Add end-to-end tests using an actual CyA chunk save/load path.

---

## 9. Suggested implementation order

| Priority | Work package | Why |
|---|---|---|
| P0 | Review and stabilize the current registry/content implementation | Protect the working milestone |
| P1 | Separate gameplay definitions from presentation overrides | Establish mod/resource-pack boundaries |
| P1 | Define resource folder conventions and content discovery | Remove explicit per-file loading |
| P1 | Design atlas generation and texture metadata | Establish scalable texture handling |
| P1 | Implement safe texture/content hot reload | Enable fast visual iteration |
| P2 | Connect persistence and missing-block placeholders | Complete mod compatibility path |
| P2 | Improve face occlusion rules | Prepare for non-cube and transparent blocks |
| P2 | Add grass overlays | Improve terrain appearance |
| P2 | Prototype bushy grass in Graphics Gate | Validate rendering strategy |
| P3 | Integrate instanced grass and wind into CyA | Bring the validated feature into the game |
| P3 | Greedy Meshing and broader mesh optimization | Optimize after correctness and profiling |

---

## 10. Definition of done – next major milestone

The next major milestone should be considered complete when:

- [ ] CyA discovers content resources without a manually maintained list of filenames.
- [ ] Gameplay definitions and presentation overrides have clear ownership and permissions.
- [ ] Texture assets are discovered and assigned resource identifiers consistently.
- [ ] An atlas is generated and used by the rendering path where appropriate.
- [ ] A texture can be edited and reloaded while the game is running.
- [ ] The layered test chunk still renders correctly after reload.
- [ ] Missing texture/model/material cases have predictable fallbacks and diagnostics.
- [ ] CyA chunk persistence preserves missing resource identities.
- [ ] The next grass-rendering prototype has a documented performance result.

---

## Guiding principle

**Make content easy to create, safe to override, fast to load and predictable at runtime.**

TKE owns reusable engine infrastructure. CyA owns its game rules and content. Mods can add gameplay resources. Resource packs can change only the presentation capabilities explicitly exposed to them.

The first rendered grass block proved that the pipeline works. The next step is to turn that pipeline into a comfortable content-creation and experimentation workflow.
"""

out = "/mnt/data/CyA_Next_Steps_TODO.md"
pypandoc.convert_text(md, "md", format="md", outputfile=out, extra_args=["--standalone"])
print(f"Created: {out}\nSize: {os.path.getsize(out):,} bytes")
