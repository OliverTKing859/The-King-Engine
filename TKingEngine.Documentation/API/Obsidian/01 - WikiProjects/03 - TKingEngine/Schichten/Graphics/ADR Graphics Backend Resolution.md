---
Datum: 08.12.2026
Status: Accepted
Siehe auch:
  - "[[Graphics Layer (WIP)]]"
  - "[[GraphicsModule]]"
Tags:
  - ADR
  - Architecture
  - Graphics
  - Backend
  - TKE
---

# ADR: Graphics Backend Resolution Architecture

## Kontext

Die TKingEngine benoetigt eine Architektur, um das konkrete GPU-Backend (z. B. Vulkan, OpenGL) zur Laufzeit auszuwaehlen und zu erstellen. Die Auswahl muss:

- von der neutralen Graphics-Abstraktion (`TKingEngine.Graphics`) entkoppelt bleiben,
- von der Laufzeit-Nutzung des Backends (`IGraphicsBackend`) getrennt sein,
- erweiterbar fuer weitere Backends bleiben,
- ohne zyklische Abhaengigkeiten zwischen Assemblies auskommen.

Waehrend der Entwicklung existierte ein unbenutztes Interface `IGraphicsBackendFactory`, das einen alternativen Erstellungsweg andeutete, aber nie implementiert wurde.

## Entscheidung

Die Backend-Auswahl und -Erstellung erfolgt ueber **`GraphicsBackendServices`, `GraphicsBackendContext` und `GraphicsBackendResolver`**. Eine separate Factory-Abstraktion (`IGraphicsBackendFactory`) wird nicht verwendet.

### Erstellungskette

```text
ServiceRegistration
	-> IGraphicsBackendServices registriert

GraphicsModule.Wire
	-> _backendServices = services.Get<IGraphicsBackendServices>()

GraphicsModule.Activate
	-> resolver = _backendServices.CreateResolver(surface, config, logger)
		 -> new GraphicsBackendContext(surface, config)
		 -> new GraphicsBackendResolver(logger, context)
	-> backend = resolver.Resolve(settings)
		 -> settings switch { VulkanSettings -> new VulkanBackend(...) }
	-> _binding.AttachBackend(backend, initialExtent)

GraphicsManager.Initialize (Render-Thread)
	-> _binding.PrepareBackend()  // Shader-Attachment
	-> _backend.Initialize()      // GPU-Initialisierung
```

### Verantwortlichkeiten

| Komponente | Verantwortung |
|---|---|
| `IGraphicsBackendServices` / `GraphicsBackendServices` | Erstellt Resolver-Instanzen; baut `GraphicsBackendContext` aus den uebergebenen Laufzeit-Abhaengigkeiten |
| `GraphicsBackendContext` | Buendelt `PresentationDescription` (surface) und `GraphicsConfig` als Konstruktionskontext |
| `IGraphicsBackendResolver` / `GraphicsBackendResolver` | Waehlt anhand des konkreten `GraphicsSettings`-Typs das passende Backend und erzeugt es |
| `IGraphicsBackend` | Backend-neutraler Laufzeit-Contract fuer GPU-Operationen; implementiert von `VulkanBackend` |
| `GraphicsManager` | Koordiniert den Backend-Lifecycle (Init, Submit, Resize, Dispose) |
| `GraphicsModule` | Composition Root: besitzt die Lifetime des Backends, fuehrt Backend-Auswahl in `Activate` durch |

## Begruendung

**Die vorhandene Struktur ist funktional und besitzt klare Verantwortungsgrenzen.**

- `GraphicsBackendServices` kapselt die Erstellung des Resolver-Kontexts. Der Consumer (`GraphicsModule`) muss `GraphicsBackendContext` nicht selbst bauen.
- `GraphicsBackendResolver` lokalisiert das gesamte Backend-spezifische Wissen (welcher Settings-Typ → welches Backend) an einer Stelle. Neue Backends erfordern ausschliesslich eine Erweiterung des `switch`-Ausdrucks im Resolver.
- `IGraphicsBackendServices` als Service ermoeglicht testbare Komposition ohne statische Kopplung zwischen `GraphicsModule` und dem konkreten Resolver.

**Eine zusaetzliche Factory bietet aktuell keinen ausreichenden architektonischen Mehrwert.**

- Der Resolver uebernimmt bereits die Auswahl- und Erstellungsverantwortung.
- Eine weiterer Abstraktionsschicht (`IGraphicsBackendFactory`) wuerde dieselbe Verantwortung verdoppeln ohne eine neue Entkopplungsebene einzufuehren.

**Die bestehende Struktur laesst sich bei Bedarf weiterentwickeln.**

- Werden mehrere gleichzeitige Backend-Instanzen benoetigt, kann `GraphicsBackendServices` erweitert werden.
- Werden testbare Backend-Stubs benoetigt, kann `IGraphicsBackendResolver` durch eine Testimplementierung ersetzt werden.

## Konsequenzen

**Unmittelbar:**

- Das ungenutzte Interface `IGraphicsBackendFactory` wurde entfernt (Datei geloescht, Build bestaetigt fehlerfrei).
- `GraphicsBackendServices`, `GraphicsBackendContext`, `GraphicsBackendResolver` und `IGraphicsBackend` bleiben unveraendert erhalten.
- Die Dokumentation wurde an den tatsaechlichen Architekturzustand angepasst.

**Langfristig:**

- Neue Backends (z. B. OpenGL, DirectX 12) werden im `switch`-Ausdruck von `GraphicsBackendResolver` ergaenzt. Voraussetzung ist ein konkreter `GraphicsSettings`-Subtyp sowie eine Backend-Implementierung in `TKingEngine.Infrastructure.Graphics.Integration`.
- `GraphicsBackendBinding` ist explizit als transitionale Bruecke markiert und kann in einem separaten Schritt ueberarbeitet werden. Diese Entscheidung ist nicht Bestandteil dieses ADR.

## Architekturgrenzen (unveraendert)

- `TKingEngine.Graphics` bleibt unabhaengig von `TKingEngine.Infrastructure`.
- Backend-neutrale Contracts (`IGraphicsBackend`, `GraphicsDevice`, `GraphicsPresenter`) gehoeren in `TKingEngine.Graphics`.
- Backend-Auswahl und konkrete Implementierungen gehoeren in `TKingEngine.Infrastructure`.
- `GraphicsManager` koordiniert den Backend-Lifecycle, besitzt aber kein Backend-spezifisches Wissen.
- `GraphicsModule` ist der einzige Ort, der Backend-Auswahl und Composition-Logik vereint.

## Verworfene Alternativen

**Direkte Factory-Injektion in `GraphicsModule`**: Eine `IGraphicsBackendFactory` im Konstruktor von `GraphicsModule` haette die Erstellung vereinfacht, aber den Unterschied zwischen Composition-Zeit (Auswahl) und Activation-Zeit (Erstellung mit native handles) verwischt. Die surface-Information steht erst in `Activate` zur Verfuegung, nicht beim Modul-Bau.

**Vereinfachung auf einen direkten Konstruktoraufruf**: `GraphicsModule.Activate` koennte `new VulkanBackend(...)` direkt aufrufen. Dies wuerde das Backend-spezifische Wissen in `GraphicsModule` (Root) einziehen und die Trennung zwischen Composition Root und Infrastructure auflosen.
