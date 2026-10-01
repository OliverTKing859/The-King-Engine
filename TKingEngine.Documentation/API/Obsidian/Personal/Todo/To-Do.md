# TKE.API

- IMesh
    - Verantwortungen zerteilen
    - MeshVertexElement Location auf Backend-Neutralität prüfen

# TKE.Graphics

- ShaderCShaderCompiler hat SilkNet, dass ist Architekturbruch.
- Was ist im Backend, warum gibt es Factory?

## Binding

- GraphicsBinding & GraphicsBufferBinding

    - GraphicsBinding
        - Was ist seine Verantwortung, hinterfragen

    - GraphicsBufferBinding
        - Was ist seine Verantwortung, hinterfragen
            - Besonders ShaderPath

- GraphicsResourceLayout
    - Dispose macht keinen sinn.
    - unnötig kompliziert, das geht einfacher

- GraphicsResourceSet & GraphicsTextureResource

    - GraphicsResourceSet
        - Dispose macht keinen sinn.
        - Warum hat es selbst Device?

    - GraphicsTextureResource
        - gehört raus und als eigene Class und vielleicht als eigenen Namespace

## Commands

- GraphicsCommandEncoder
    - prüfen ob Zustände sauber als State MAchine gehandhabt werden, Code Verstärkung.

- GraphicsDrawCommand
    - Overlay gehört Verantwortungsgemäß nicht dort rein.
    - Am besten:
        - GraphicsDrawCommand
        - GraphicsOverlayCommand
    - Braucht das Command wirklich alle vier?
        - Model
        - View
        - Projection
        - ViewProjection (FRAGWÜRDIG?)

```text
Denn record struct bedeutet hier: Diese ganzen Daten werden Bestandteil des Value Types.

Je nach Größe deiner Mat4x4<float> kann eine GraphicsDrawCommand ziemlich groß werden.

Das kann bei:

draws.Add(command);

und später:

Draws.ToArray()

durch die Gegend kopiert werden.

Bei wenigen Commands egal.

Bei zehntausenden Draws pro Frame plötzlich durchaus relevant.
```

```text
Und hier kollidiert es mit unserem Binding

Das ist gerade der wichtigste Fund.

Vorher hatten wir:

GraphicsBufferBinding(
    VertexBuffer,
    IndexBuffer,
    VertexCount,
    IndexCount,
    VertexLayout,
    Resources,
    ShaderPath)

und jetzt:

GraphicsDrawCommand(
    VertexCount,
    IndexCount,
    Binding,
    ...
)

Damit haben wir:

VertexCount
    ↓
Binding

IndexCount
    ↓
Binding

VertexCount
    ↓
DrawCommand

IndexCount
    ↓
DrawCommand
🔴 Das ist echte Redundanz.

Ein Draw kann theoretisch sagen:

Binding:
    VertexCount = 36

Command:
    VertexCount = 24

Und dann stellt sich die Frage:

Wer hat Recht?

Das ist genau das Zeug, das wir beim Refining eliminieren wollen.
```

- GraphicsRenderEncoder
    - Überbleibsel aus einer Migration.
    - Hinterfragen und in der Theorie umändern:
        - Draw(GraphicsDrawCommand command);
        - DrawOverlay(GraphicsOverlayCommand command);

- GraphicsOverlayCommand, GraphicsScissor & GraphicsIndexFormat

    - GraphicsOverlayCommand
        - IMGUI zwar unter Internal, aber UI sollte und ist ein reiner Engine Code geschichte, ImGui ist Infrastructure und holt die Daten zur verwendung. NICHT NEUTRAL IST DAS.
        - Am besten eher ein neutrales TKE.Graphics.UI

    - GraphicsScissor
        - Sollte ein eigene Klasse sein anstatt in einer integriert zu sein.

    - GraphicsIndexFormat
        - Sollte ein eigene Klasse sein anstatt in einer integriert zu sein.

- GraphicsSubmission
    - Hinterfragen warum gibt es das hier?

- RecordingGraphicsCommandEncoder, RecordingGraphicsRenderEncoder & RecordingGraphicsSubmission

    - RecordingGraphicsCommandEncoder
        - BUG Finish() prüft nix Lifecycle Bug 
        - BeginRender() kann mehrfach geöffnet werden
            - Wenn dein Modell nur einen aktiven Render-Encoder erlaubt, muss die Engine das auch verhindern.

    - RecordingGraphicsRenderEncoder
        - klare Definition, State Machine, Finish(), Parent weiß von nix.
        - echtes Produktions-Backend, Performance kritik (Siehe Text)

    - RecordingGraphicsSubmission
        - In eine eigene Klasse stecken

```text
List allocation
   ↓
potential growth allocations
   ↓
ToArray()
   ↓
second array allocation + copy

Als Recording/Test Backend vollkommen akzeptabel.

Als echtes Produktions-Backend wäre ich damit deutlich skeptischer.
```

## Device

- GraphicsAdapter
    - Siehe Text

```text
Vendor als string ist relativ frei:

"AMD"
"Advanced Micro Devices"
"AMD Corporation"

Wenn du das später für Hardware-Erkennung, Logging oder Capability-Auswahl nutzt, könnte ein stabilerer Identifier sinnvoll sein.
```

- GraphicsCapabilities
    - Was ist seine Verantwortung? Hinterfragen.
    - Warum nicht Echte?
        - GraphicsCapabilities
        - MaxTextureSize
        - MaxBufferSize
        - MaxSamples
        - SupportsCompute
        - SupportsGeometryShaders
        - SupportsTessellation
        - SupportsRayTracing
        - SupportsIndirectDraw
        - SupportsMultiDraw
        
- GraphicsDevice
    - Könnte zu einer God Class werden, das ist nicht wirklich gut
    - Gerade wenn es später erweitert wird:
        - CreatePipeline()
        - CreateDescriptorSet()
        - CreateShader()
        - CreateFramebuffer()
        - CreateQueryPool()
        - CreateFence()
        - CreateSemaphore()
    - CreateBuffer(... data), PERFORMANCE (Siehe Text)
    - WaitIdle ist ein Performance Killer
        - Denn: Frame -> WaitIdle() -> weiter
        - Tötest man möglicherweise genau die GPU/CPU-Parallelität, die du eigentlich willst.
        - WaitIdle() ist Lifecycle-/Shutdown-/Recovery-Werkzeug, kein normaler Rendermechanismus. Guter Kandidat für Benchmark Testing


```text
Das ist bequem:

CreateBuffer
    ↓
Buffer + initial data

Aber du machst damit implizit die Annahme:

Buffer-Erstellung und Dateninitialisierung gehören zusammen.

Für einen modernen Renderer muss das nicht optimal sein.

Du wirst später wahrscheinlich Sachen benötigen wie:

Buffer erstellen
      ↓
GPU Upload separat
      ↓
Staging
      ↓
async transfer

insbesondere bei:

Streaming
Chunk-Generierung
Mesh-Uploads
Multithreading
persistenten Buffern
dynamischen Buffern

Deshalb würde ich die API jetzt noch nicht ändern, aber dick markieren:

🟡 Performance-/Ownership-Review erforderlich

Denn vielleicht ist:

CreateBuffer(descriptor)
Upload(...)

langfristig stärker als:

CreateBuffer(descriptor, data)

Andererseits ist dein derzeitiger Overload für kleine statische Ressourcen sehr praktisch.

Es könnte später also durchaus beides geben.

6. Dasselbe gilt für CreateImage
CreateImage(
    GraphicsImageDescriptor descriptor,
    ReadOnlySpan<byte> data
);

Hier sogar noch stärker.

Eine Texture-Erstellung kann irgendwann bedeuten:

CPU data
 ↓
staging buffer
 ↓
transfer
 ↓
GPU image
 ↓
layout transition

Wenn CreateImage() das alles intern synchron macht, kann das für deine späteren Streaming-/Multithreading-Pläne problematisch werden.

Das ist kein aktueller Fehler aus diesem Code alleine, aber definitiv etwas, das wir beim Vulkan-Review testen müssen.
```

## Pipeline

- GraphicsPipeline
    - Warum muss es Device kennen?

- GraphicsPipelineDescription
    - Warum gibt es überhaupt diese Klasse, wenn es keine Funktion aufweist?

- GraphicsVertexLayout
    - Stride Semantik prüfen
    - Hot Path überprüfen, nicht das es ein Performance Killer ist.

# TKE.Infrastructure

- Brauchen wir wirklich `BackendContext`?
- Brauchen wir `BackendServices`?
- Brauchen wir `Factory`, wenn es bereits `IBackend` gibt?
- Ist `Resolver` wirklich notwendig?
- Ist `API` der richtige Begriff?
- Gibt es ein allgemeineres Muster, das für Graphics, Audio, Input usw. funktioniert?
- Wo sollte die konkrete Implementierung liegen?
- Wer erzeugt eigentlich die Implementierung?
- Wer besitzt deren Lifetime?
- Wer darf welches Wissen kennen?

## Notizen

- Configuration ist ein Fragwürdige Verantwortung, da es Source Code ist und man den in der Theorie auch unter TKE.Modules setzen kann, es nimmt kein Wrapper Code an.

- Logger gehört in der Theorie auch zu Source Code unter TKE.Modulen. Logger soll ein Module werden mit Facade und LoggerModule.

- Text Namespace umändern auf etwas präziseres
    - Unter Text ist Configuration Code was unter TKE.Modules gehört. Toml, Yaml, Json5, diese daten um diese zu lesen und schreiben zu können, gehört unter Infrastructure
      als unabhängiges Ding unter der Engine, sodass Configs oder andere Szenarien sie lesen und bearbeiten können, wie das Game,
      wenn es eigene Modell Codes hat um diese zu lesen oder zu erstellen.

    - AKA: Minecraft-Like mit den
    - BlockStates/Models oder Language Dateien
        - Public API ???

- SerializationModule anstatt Text, dass es ein eigenes Module wird, den zum Beispiel ConfigModule zur nutze machen kann.
    - Serialization (Text, Toml) trennen von Config und beide Unabhängig machen


# TKE.Roots

## Notizen

- Der ModuleRegistration und generell Module, müssten so Programmiert sein, dass man mit leichtigkeit neue Module Skelette erstellen kann. Das man mit einem IDE per Autovervollständigung,
  THemaModule, ThemaFacade, IThema, ThemaManager erstellen kann. Und es soll für andere Fremdnutzer erweiterbar sein,
  wenn sie sozusagen neue Plugins oder so ähnlich für TKE hinzufügen wollen bzw programmieren wollen

- Die reinen Module wie RendererModule und Co. diese gehören im normalfall unter den Modulen selbst. Also TKE.Modules.Renderer.RendererModule anstatt TKE.Root.Modules.RendererModule


# Instanzhaltung

- Tests einbauen, wo es relevant ist
- Logger einbauen, wo es nötig ist
- Code Struktur Konsistent anpassen
- Code nach Performance schwächen prüfen
- XML Dokumentation
- Markdown Dokumentation

# Nebenbei

- TKE.API Core: Fragen was wirkich zur Public API dazu gehört.

- Config(Window Title in Engine, nicht vorhaben)

- Alle Module sollen eine neue explizite Lifecycle Funktion bekommen, zwischen Runtime() und Disposed(), Shutdown().

- RenderThread wird nicht mit Vulkan richtig disposed.


