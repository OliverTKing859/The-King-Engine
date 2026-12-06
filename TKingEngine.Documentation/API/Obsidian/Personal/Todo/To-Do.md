# TKE.API

- IMesh
    - Verantwortungen zerteilen
    - MeshVertexElement Location auf Backend-Neutralität prüfen

# TKE.Graphics

- Was ist im Backend, warum gibt es Factory?
- Tke.Graphics.Resources - ob man da nicht eine bessere Ordnung schaffen kann.

# Zusammenfassung

```text
Gesamtbild

Die Engine-seitige Graphics-Architektur ist nicht kaputt. Die Grundstruktur ist überwiegend sauber. Wir finden bisher vor allem Stellen, an denen Verantwortungen noch nicht ganz konsequent getrennt sind, unnötige Abstraktionen existieren oder später Performance-/Lifetime-Probleme entstehen könnten.

🟢 = aktuell gut / wenig auffällig
🟡 = prüfen / möglicherweise verbessern
🟠 = deutlicher Refining-Kandidat
🔴 = konkreter Architekturfehler / Leak
1. Pipeline
GraphicsPipeline

🟢 Gute, kleine Abstraktion.

Device
Dispose

Verantwortung klar. Device später global darauf prüfen, ob wirklich jede GPU-Ressource diese Referenz braucht.

GraphicsPipelineDescription

🟡 Abstrakte leere Basisklasse.

Frage:

Warum muss sie abstrakt sein und was garantiert sie tatsächlich?

Erst konkrete Pipeline-Descriptions anschauen, bevor etwas geändert wird.

GraphicsVertexLayout

🟢 Insgesamt sauber.

Gut:

defensive Kopie der Elements
IReadOnlyList
Value Equality
kein Backend-Leak

🟡 Prüfen:

Abhängigkeit auf MeshVertexElement
Bedeutung von Stride
Location in MeshVertexElement auf echte Backend-Neutralität prüfen
2. Mesh-Abhängigkeit
MeshVertexElement

🟢 Sehr ordentliche neutrale Value-Struktur.

Semantic
ComponentCount
Format
Offset
Location

🟡 Location könnte langfristig zu API-spezifisch sein.

MeshVertexElementFormat

🟢 Neutral.

IMesh

🟡 Hier steckt möglicherweise eine wichtigere Designfrage:

IMesh ist momentan gleichzeitig

Mesh-Daten
+
Create/Get/Remove

Das könnte eigentlich IMesh + IMeshManager sein.

Noch nicht entschieden, aber auf die Refining-Liste.

3. Binding

Hier fanden wir bisher einiges.

GraphicsBinding

🟡 Leere abstrakte Basisklasse.

Wie bei GraphicsPipelineDescription muss geprüft werden, ob sie tatsächlich einen Vertrag darstellt.

GraphicsBufferBinding

🟠 Stark hinterfragen.

Es enthält gleichzeitig:

VertexBuffer
IndexBuffer
VertexCount
IndexCount
VertexLayout
Resources
ShaderPath

Das vermischt wahrscheinlich:

Ressourcen
+
Geometrie
+
Draw-Information
+
Shader/Asset-Wissen

Besonders:

string ShaderPath

ist verdächtig.

Und wir haben eine konkrete Redundanz gefunden:

VertexCount / IndexCount

stehen sowohl in GraphicsBufferBinding als auch in GraphicsDrawCommand.

🔴 Das kann widersprüchliche Zustände erzeugen.

GraphicsResourceLayout

🔴 IDisposable ist aktuell unnötig.

Dispose() ist leer und die Klasse besitzt keine Ressource.

GraphicsResourceSet

🟡 Grundidee sinnvoll, insbesondere als non-owning reference.

Aber ebenfalls:

🔴 IDisposable mit leerem Dispose() ist momentan unnötig.

Ownership ist hier eigentlich schon gut:

TextureManager owns resources
ResourceSet references them
GraphicsTextureResource

🟢 Schöne, einfache Bündelung:

Image
ImageView
Sampler
4. Commands
GraphicsCommandEncoder

🟢 Grundmodell ist gut:

Create
↓
BeginRender
↓
RenderEncoder
↓
Finish
↓
Submission

🟡 State/Lifecycle muss später stärker geprüft werden.

GraphicsRenderEncoder

🟢 Grundsätzlich sinnvoll.

Aber:

DrawOverlay(GraphicsDrawCommand command)

ist verdächtig.

Du hast bereits:

GraphicsOverlayCommand

Daher sehr wahrscheinlich falscher Typ.

GraphicsDrawCommand

🟠 Sehr wichtiger Refining-Kandidat.

Momentan:

VertexCount
IndexCount
Binding
Model
View
Projection
ViewProjection
Overlay

Probleme:

Overlay gehört wahrscheinlich nicht in normalen DrawCommand
Counts doppeln sich mit GraphicsBufferBinding
vier Matrizen könnten teilweise redundanter Frame-State sein
große record struct-Instanzen könnten bei sehr vielen Draws relevant werden

Besonders View + Projection wirken eher wie Frame-/Render-Kontext als per-Draw-Daten.

GraphicsOverlayCommand

🔴 Klarer Architektur-Leak:

using TKingEngine.Internal.Core.ImGui;
ImGuiTextureHandle

Damit kennt der allgemeine Graphics-Command-Layer ImGui.

Wahrscheinlich sollte die ImGui-Integration eher von außen auf Graphics aufsetzen:

ImGui Integration
      ↓
Graphics

statt:

Graphics
   ↓
ImGui
GraphicsScissor

🟢 Saubere neutrale Primitive.

GraphicsIndexFormat

🟢 Saubere kleine Abstraktion.

GraphicsSubmission

🟡 Momentan sehr dünn.

Aktuell eigentlich nur:

FrameId

Darum prüfen, ob die Basisklasse wirklich einen eigenen Vertrag darstellt.

RecordingGraphicsCommandEncoder

🟢 Produktions-Encoder (einzige Implementierung). State Machine vollständig korrekt abgesichert.

🟢 Finish(), BeginRender() und Parent-Child-Lifecycle korrekt implementiert. Child wird bei Parent-Dispose invalidiert.

⚡ List → ToArray() produziert pro Frame kurzlebige GC-Objekte. Bei aktueller Szenengröße akzeptabel; bei höherem Draw-Count überwachen.

5. Device
GraphicsAdapter

🟢 Sehr sauber.

Kleine neutrale Description.

GraphicsCapabilities

🟡 Aktuelle Booleans wirken teilweise nicht wie echte GPU-Capabilities.

SupportsGraphics
SupportsPresentation
SupportsPipelines
...

Die Frage ist:

Beschreiben sie Hardware-Fähigkeiten oder einfach, was TKE implementiert?

Für echte Capabilities wären Dinge wie Max-Texture-Size, Compute, Raytracing, Indirect Draw usw. langfristig wesentlich interessanter.

GraphicsDevice

🟢 Grundsätzlich eine gute zentrale Abstraktion.

Adapter
Capabilities
CreateBuffer
CreateImage
CreateImageView
CreateSampler
CreateCommandEncoder
WaitIdle
Dispose

Aber drei große Prüfstellen:

🟡 Device könnte langfristig zum God Object werden.

🟡 CreateBuffer(..., data) und CreateImage(..., data) müssen hinsichtlich Upload/Streaming/Multithreading geprüft werden.

🟡 WaitIdle() muss aus normalen Renderpfaden herausgehalten werden.

6. Presentation
GraphicsNativeWindowHandle

🟢 Grundidee gut.

Backend-/plattformneutraler Native-Handle-Container.

🟡 Langfristig könnte die große Sammlung optionaler Handles stärker typisiert werden.

PresentationDescription

🟢 Saubere Creation-Description.

GraphicsSurface

🟢 Sehr klare Verantwortung.

Interessant und wahrscheinlich richtig, dass die Surface nicht direkt ein Device besitzt.

GraphicsPresenter

🟢 Grundmodell plausibel.

Device
Surface
Extent
Resize
Present

Aber wichtige Prüfstellen:

🟡 Bedeutet Present() wirklich nur Presentation oder macht es eigentlich:

Acquire
Submit
Synchronisation
Present

🟡 Wer besitzt die Submission-Ausführung?

🟡 Resize() + Swapchain Recreation + Threading ist extrem wichtig.

Gerade wegen deines beobachteten Problems:

3 → 73 → 154 ...

ist Presentation aktuell einer der wichtigsten Bereiche für den Vulkan-Review.

7. Primitive
GraphicsExtent2D

🟢 Würde ich so lassen.

Width
Height
IsEmpty

Sehr sauber.

Und 0 × 0 darf hier sinnvollerweise existieren, weil ein minimiertes Fenster genau diesen Zustand erzeugen kann.

8. Resources
Buffer
GraphicsBuffer

🟢 Gute Basisabstraktion.

GraphicsBufferDescriptor

🟢 Beschreibt jetzt Größe, kombinierbare GPU-Nutzung, CPU-Zugriff sowie optionale Update- und Speicherpräferenzen.

`GraphicsBufferUsage` und die getrennten Descriptor-Eigenschaften halten GPU-Nutzung, CPU-Zugriff und Backend-Speicherstrategie auseinander.

Image
GraphicsImage

🟢 Gute Abstraktion.

GraphicsImageDescriptor

🟢 Sauber.

IsValid ist hier sinnvoller als beim Window-Extent.

GraphicsImageFormat

🟢 Richtige Richtung.

Kein Vulkan-/OpenGL-Enum nach außen.

Später muss daraus eventuell eine deutlich vollständigere Formatabstraktion werden.

Image View
GraphicsImageView

🟡 Grundidee korrekt.

Aber wichtig:

Image
↓
ImageView

Lifetime muss sauber geregelt sein.

Das ist später für Swapchain-Ressourcen besonders kritisch.

GraphicsImageViewDescriptor

🟠 Aktuell verdächtig.

Du hast:

GraphicsImageView.Image

und

GraphicsImageView.Descriptor.Image

also dieselbe Information doppelt.

Außerdem beschreibt der Descriptor aktuell praktisch nur die Beziehung zum Image, nicht wirklich eine View-Konfiguration.

Sampler
GraphicsSampler

🟢 Gute Abstraktion.

GraphicsSamplerDescriptor

🟢 Gute Richtung.

🟡 Aktuell nur TextureFilter; später wird ein moderner Sampler wahrscheinlich deutlich mehr Eigenschaften brauchen.

Shader
GraphicsShaderModule

🟢 Sehr sauber.

Kein Silk.NET, kein Vulkan, kein Shaderc-Leak.

Das geplante Modell:

Shader Source
↓
IShaderCompiler
↓
compiled artifact
↓
GraphicsShaderModule

passt grundsätzlich gut.

Aber den konkreten Shaderc-Code müssen wir noch korrigieren, weil du dort bereits einen Silk.NET-Leak entdeckt hast.

🚨 Die drei größten bisher gefundenen Architekturprobleme

Wenn ich alles bis jetzt zusammenziehe:

🔴 1. ImGui-Leak
TKE.Graphics.Commands
   ↓
TKE.Internal.Core.ImGui

Das sollte sehr wahrscheinlich umgekehrt werden.

🔴 2. Redundante Draw-Daten
GraphicsBufferBinding
    VertexCount
    IndexCount

GraphicsDrawCommand
    VertexCount
    IndexCount

Das muss irgendwann eindeutig aufgelöst werden.

🔴 3. Fake-Lifecycles
GraphicsResourceLayout : IDisposable
GraphicsResourceSet    : IDisposable

mit leerem Dispose().

Das ist keine echte Ressourcenverwaltung und sollte vermutlich weg.

⚠️ Und unser größter technischer Verdacht

Dein bisher beschriebenes Verhalten:

Memory steigt
GC arbeitet immer mehr
Shutdown crasht

plus:

Swapchain/Minimize/Restore
3 → 73 → 154 → ...

macht Resource Lifetime / Swapchain Recreation / Synchronisation zu einem Hauptprüfbereich für Vulkan.

Wir haben es aber noch nicht bewiesen.
```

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
