# Plan – Game API, Time & Renderer

### Phase 1 – Texture Asset Loading

Ziel:

```
var texture = game.Assets.Load<ITexture>(
    "textures/blocks/dirt.png");
```

Der Weg soll analog zum Shader sein:

```
IAssets
   ↓
AssetsModule
   ↓
AssetRegistry
   ↓
TextureLoader
   ↓
Texture
```

Dabei erstmal **nur das Asset-System vervollständigen**.

Noch keine Descriptor-Sets, kein Vulkan-Rendering, kein UV-System.

**Ergebnis:**  
`IAssets.Load<ITexture>()` funktioniert und liefert eine Engine-Texture.

---

### Phase 2 – Texture Public API + Engine-Datenmodell

Dann schauen wir uns an:

```
TKE.API
    ITexture
    IAssets
    IMaterial
```

und die internen Texture-Typen.

Ziel ist, dass die API alles ausdrücken kann, was wir für den Quad benötigen, ohne Vulkan-Typen nach außen zu bringen.

Zum Beispiel konzeptionell:

```
ITexture
    ↓
Texture
    ├── Width
    ├── Height
    ├── Format
    └── ...
```

`IMaterial.SetTexture("Albedo", texture)` existiert bereits und sollte dabei **nicht unnötig neu erfunden** werden.

---

### Phase 3 – UV-fähiges Mesh / Graphics Vertex Layout

Jetzt fehlt dem Triangle-Pfad die Information:

```
Position + Color
```

für den Quad brauchen wir:

```
Position + UV
```

Also:

```
MeshData
   ↓
GraphicsVertexLayout
   ↓
GraphicsPipeline
   ↓
Vulkan Vertex Input
```

Hier würde ich besonders darauf achten, **das vorhandene `MeshVertexElement`-/Layout-System tatsächlich zu nutzen**, anstatt ein zweites Vertex-System zu bauen.

Ziel:

```
Position
UV
```

kann vom Game bis Vulkan transportiert werden.

---

### Phase 4 – Texture → Graphics

Jetzt kommt der große fehlende Teil:

```
Texture
   ↓
GraphicsImage
   ↓
GraphicsImageView
   ↓
GraphicsSampler
```

und vor allem:

```
Texture-Daten
   ↓
GPU Upload
   ↓
Vulkan Image
```

Dazu gehören je nach bestehender Architektur:

- Staging Buffer
- Copy Buffer → Image
- Image Layout Transitions
- ImageView
- Sampler
- korrektes Resource-Lifetime-Handling

Das Ganze aber **neutral in TKE.Graphics**, Vulkan-spezifische Details bleiben im Backend.

---

### Phase 5 – Material → Graphics Binding

Hier wird dann das bereits existierende

```
material.SetTexture("Albedo", texture);
```

endlich funktional.

Aktuell:

```
Material
   ↓
Dictionary<string, ITexture>
```

und dann endet die Reise.

Danach soll es ungefähr werden:

```
Material
   ↓
RenderObject
   ↓
GraphicsBinding
   ↓
Texture/Image/Sampler
   ↓
Graphics Resource Set
```

Damit die Texture tatsächlich Teil der Submission wird.

---

### Phase 6 – Vulkan Descriptor / Binding

Jetzt darf Vulkan seine Arbeit machen:

```
Graphics Resource
        ↓
Vulkan Descriptor Set
        ↓
VkImageView
VkSampler
        ↓
Fragment Shader
```

Also insbesondere:

```
VkDescriptorSetLayout
VkDescriptorPool
VkDescriptorSet
VkWriteDescriptorSet
```

Aber nur soweit es für unseren ersten Textured Quad notwendig ist.

**Kein komplettes Material-System bauen.**

---

### Phase 7 – Texture Shader + Pipeline

Dann:

```
Vertex:
    Position → gl_Position
    UV       → Fragment

Fragment:
    sampler2D Albedo
    texture(Albedo, UV)
```

Damit entsteht der komplette Pfad:

```
Game
 ↓
IAssets.Load<ITexture>
 ↓
Texture
 ↓
Material.SetTexture()
 ↓
Renderer.Submit()
 ↓
GraphicsBinding
 ↓
GraphicsImage / ImageView / Sampler
 ↓
Descriptor
 ↓
Vulkan Pipeline
 ↓
Texture Shader
 ↓
GPU
```

---

# 🎯 Endziel

Am Ende von Phase 7 wollen wir **genau einen sichtbaren Textured Quad** haben:

```
        ┌───────────────┐
        │   dirt.png    │
        │               │
        │   🟫 Texture  │
        │               │
        └───────────────┘
```

Und der Game-Code soll ungefähr so simpel bleiben:

```
var texture =
    game.Assets.Load<ITexture>(
        "textures/blocks/dirt.png");

var shader =
    game.Assets.Load<IShader>(
        "shaders/texture/texture");

var mesh =
    game.Mesh.Create(
        "TexturedQuad",
        vertexData,
        indexData);

var material =
    game.Material.Create(
        "Dirt",
        shader);

material.SetTexture(
    "Albedo",
    texture);

game.Renderer.Submit(
    mesh,
    material);
```

**Das wäre für mich ein sehr guter nächster großer Meilenstein.**