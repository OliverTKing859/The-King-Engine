# Shader Rework – Phase 10: TKE.Graphics Shader & Pipeline Contracts

Phase 10 etabliert backend-neutrale GPU-Beschreibungen innerhalb von `TKE.Graphics`.

## Trennung der Verantwortlichkeiten

Das Shader Module bleibt Eigentümer von Source Processing, Compilation, Artifacts, Logical Programs,
Variants, Reflection und logischer Interface Validation. `TKE.Graphics` konsumiert daraus abgeleitete
stabile Referenzen und beschreibt die GPU-relevante Verwendung.

`GraphicsShaderModuleDescription` ist eine Beschreibung eines Artifact-Snapshots. Das bestehende
`GraphicsShaderModule` bleibt ein getrenntes, zukünftiges Runtime-/GPU-Objekt.

## Resource und Pipeline Layouts

Resource Bindings und Resource Layout Descriptions sind von den bestehenden Runtime-
`GraphicsResourceSet`-Strukturen getrennt. Push Constants werden als eigene Requirements modelliert.
`PipelineLayoutDescription` kombiniert Resource Layouts und Pipeline-weite Push-Constant-Anforderungen.

## Graphics und Compute

Graphics- und Compute-Pipelines besitzen getrennte Beschreibungen. Graphics-Konfigurationen enthalten
Vertex Input, Primitive Topology, Rasterization, Depth/Stencil, Multisampling, Blend und Attachment-
Anforderungen. Compute-Konfigurationen enthalten ein Compute Program, Compute Shader Module, Pipeline
Layout und optionale Workgroup-Anforderungen.

Die Identitäten der Shader Artifacts, Programs, Reflection Results, Resource Layouts, Pipeline Layouts
und Pipeline Descriptions bleiben getrennt.

## Abgrenzung

Die bestehenden path-basierten Renderer-/Vulkan-Übergangslösungen bleiben erhalten. Native Vulkan-,
OpenGL- oder DirectX-Objekte, Resource Allocation, Pipeline Creation, Command Submission, Caching und
Scheduling sind nicht Bestandteil dieser Phase.
