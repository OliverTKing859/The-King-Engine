# TKingEngine Phase 2 - Window System Overhaul

## Zweck und Ergebnis

Das Window-System verwaltet jetzt mehrere unabhängige Window-Instanzen. Ein Window ist eine eigene Ressource mit eigener Identität, eigenem Backend, eigenem Context, eigenem Zustand und eigenen Events. Das Schließen eines Windows löst nicht mehr automatisch den globalen Modul-Dispose aus.

Die vollständige GameInstance- und Multi-Loop-Architektur bleibt bewusst offen. Der aktuelle EngineLoop verwendet weiterhin eine explizite `LegacyWindowId`, damit der bestehende Runtime-Pfad inkrementell weiterlaufen kann.

## A. Vorher

Vor Phase 2 erzeugte `WindowModule.Wire` genau ein Backend und hielt es in den Feldern `Backend`, `Context`, `Facade` und `Window`. `EngineBootstrap` holte dieses einzelne Window aus dem Modulkontext und verwendete es für:

- `EngineLoop`
- `GameContext`
- `Window.Loaded` als Aktivierungs- und Game-Initialisierungsereignis
- `Window.OnClose` als Auslöser für `EngineOrchestrator.RunDisposePhase`

`IWindow` hatte keine eigene Engine-Identität und keine explizite State-, Minimize- oder Extent-Semantik. `Size` war die einzige Größeninformation. Das native Silk.NET-Objekt implementierte zugleich Window-, WindowContext- und InputContext-Zugänge.

Input, Cursor und Graphics verdrahteten jeweils den Context und das Window aus genau diesem einen `WindowModule`. Diese Module sind deshalb in dieser Phase noch nicht vollständig pro GameInstance instanziiert; sie sind aber an den konkreten Context der expliziten Legacy-ID gebunden und nicht an einen globalen Window-Singleton.

## B. Nachher

Die Struktur lautet jetzt:

```text
WindowModule
    -> WindowRegistry
        -> WindowInstance A
            -> WindowFacade
            -> WindowContext
            -> IWindowBackend
                -> Native Window Backend
        -> WindowInstance B
            -> WindowFacade
            -> WindowContext
            -> IWindowBackend
                -> Native Window Backend
```

`WindowRegistry` besitzt eine Dictionary-Registry von `WindowId` zu `WindowInstance`. Jeder Aufruf von `Create()` erzeugt:

1. eine neue `WindowId`,
2. ein neues Backend über den vorhandenen Resolver,
3. einen eigenen `WindowContext`,
4. eine eigene `WindowFacade`,
5. einen eigenen Backend-/Native-Ressourcenbesitz.

Die aktuelle Root-Komposition speichert die ID des für den Legacy-Loop erzeugten Windows als `LegacyWindowId`. Diese ID ist kein allgemeines Primary-Window-Konzept und erzeugt keine Auswahlregel für zukünftige GameInstances. Weitere Fenster bleiben unabhängig in der Registry registriert.

## C. Ownership

| Objekt | Besitzer | Verantwortung |
| --- | --- | --- |
| `WindowModule` | Engine Composition | Modul-Lifetime und Zugriff auf den Manager |
| `WindowRegistry` | `WindowModule` | Erstellen, Indexieren, Finden, Schließen, Entfernen und Disposen von Window-Instanzen |
| `WindowInstance` | `WindowRegistry` | Zusammenhalt einer konkreten Instanz aus ID, Facade, Context und Backend |
| `WindowFacade` | `WindowInstance` | Öffentliche, backend-neutrale Weitergabe von Zustand, Operationen und Events |
| `WindowContext` | `WindowInstance` | Interner Zugriff auf Handle und windowgebundenen InputContext |
| `IWindowBackend` | `WindowInstance` | Backend-Lifetime und Kapselung nativer Ressourcen |
| Native Handle | konkretes Backend | Plattforminformation; bleibt außerhalb von API und Game-Verträgen |
| Window State | konkretes Window | Zustand einer einzelnen Instanz, nicht globaler Modulzustand |

Die Registry disposed keine Engine, keine GameInstance und keine fremden Module. `WindowRegistry.Remove(id)` disposed ausschließlich die entfernte Window-Instanz. `WindowRegistry.Dispose()` disposed nur seine eigenen Windows.

## D. Mehrfachinstanzierung und Identität

`WindowId` ist ein neutrales `readonly record struct` im API-Projekt. Die ID wird von der `WindowRegistry` vergeben und ist nicht der native Handle. Das Backend erhält die ID beim Resolver-Aufruf; der native Handle bleibt in `INativeWindowHandle` und den Infrastrukturadaptern.

Die Registry ist pro `WindowModule`-Komposition instanzbezogen. Es gibt keine statische Window-Liste und keinen globalen Window-Singleton.

Die aktuelle `WindowRegistry` verwendet für neu erzeugte Windows die konfigurierte Window-Settings-/Config-Kombination des Moduls. Eine spätere Composition kann pro Window eigene Konfigurationen ergänzen, ohne die Identitäts- und Ownership-Struktur zu ändern.

## E. Input und Cursor

`IWindowInputContext` trägt jetzt die `WindowId` des zugehörigen Windows. Der Silk.NET-InputContext wird beim jeweiligen Window-Load mit dieser ID erzeugt. Damit ist die Zuordnung im Backend-Kontext explizit und kann bei der späteren Input-Fan-out-/GameInstance-Komposition verwendet werden.

Der aktuelle `InputModule` und `CursorModule` binden weiterhin den Context der `LegacyWindowId`. Das ist bewusst eine noch bestehende Übergangskante für Phase 3, aber keine versteckte globale Window-Annahme mehr: die Quelle ist ein konkretes `WindowInstance`-Objekt.

Für den späteren Ausbau gilt:

- Input-State, Keyboard, Mouse und Focus werden pro Window- bzw. Consumer-Kontext registriert.
- Cursor-State, Capture und Visibility werden pro Window geführt.
- Focusverlust muss Cursor-Capture lösen und aktive Kamera-/Input-Aktionen für dieses Window neutralisieren.
- Ein Input-Ereignis darf nur an Consumer des zugehörigen `WindowId` weitergegeben werden.

Es wurde kein globaler EventBus für Window-Input eingeführt.

## F. Window-Lifecycle

`WindowState` ist ein expliziter API-Enum:

```text
Created
 -> Configured
 -> Ready
 -> Active
 -> Suspended
 -> Closing
 -> Closed
 -> Disposed
```

Nicht jede Instanz muss jede Zwischenstufe beobachten. Der Silk.NET-Adapter setzt:

- `Created` beim Beginn der Konstruktion,
- `Configured` nach Erstellung des nativen Window-Objekts,
- `Ready` nach dem nativen Load inklusive InputContext,
- `Active` beim Start des nativen Loops bzw. nach normalem Resize,
- `Suspended` bei `0 x 0`,
- `Closing` und danach `Closed` im Close-Callback,
- `Disposed` bei Backend-Dispose.

`OnClose` ist jetzt ein Window-Event. Es ist nicht mehr an `EngineOrchestrator.RunDisposePhase` gebunden. Das Schließen eines Windows bedeutet daher nicht automatisch das Beenden der Engine oder anderer Windows.

Der aktuelle EngineLoop disposed beim Close weiterhin seine registrierten Runtime-Systeme. Das ist eine noch bestehende Legacy-Window-/Loop-Kopplung und wird in der GameInstance-/Loop-Phase ersetzt. Die Modul-Lifetime wird durch einen Window-Close nicht mehr implizit disposed.

## G. Resize, Minimize und Zero Extent

`IWindow` liefert nun getrennt:

- `ClientExtent`
- `FramebufferExtent`
- die bestehende Kompatibilitätsansicht `Size`
- `IsMinimized`
- `HasPendingResize`

Der aktuelle Silk.NET-Adapter verwendet mangels separater Plattformabfrage zunächst die gemeldete Window-Größe für beide Extents. Die Trennung der Verträge ist trotzdem vorhanden und kann später mit echter DPI-/Framebuffer-Abfrage präzisiert werden.

Eine Größe von `0 x 0` ist gültig. Sie setzt `IsMinimized` und führt zu `Suspended`; das Window bleibt geöffnet und wird nicht disposed. Der Window-Layer erzeugt keine Graphics-Surface und keine Swapchain. Graphics muss den Zustand über die Extent-/Minimize-Daten auswerten und Rendering/Resize entsprechend überspringen oder verzögern.

`WindowResizedEvent` enthält jetzt `WindowId` und `IsMinimized`. Damit kann ein späterer Graphics-/GameInstance-Consumer das Ereignis eindeutig zuordnen.

## H. Thread-Affinität

| Operation | Affinität |
| --- | --- |
| Native Window creation, `Run`, `Center`, `Close` | Main-Thread bzw. Plattform-Window-Thread |
| Native event callbacks | Plattform-/Window-Thread; Weiterleitung muss kontrolliert werden |
| `WindowId`, State- und Extent-Lesen | logisch instanzbezogen; aktuell nicht als vollständig lock-free/thread-safe Vertrag behauptet |
| Manager Registry mutation | Composition-/Window-Thread-only |
| InputContext und Cursor native calls | Window-/Main-Thread-affin |
| Native Handle-Auslesen | nach Load, Backend-/Window-Thread-Kontext beachten |

Die Architektur trennt jetzt den beobachtbaren Window-State vom Backend-Objektgraphen. Sie implementiert noch keine Synchronisationsprimitive und keine asynchrone Native-Command-Queue. Das ist Absicht und bleibt Teil der späteren MultiThread-Ready Foundation.

## I. EngineLoop

Entfernt wurden:

- die direkte `WindowModule.Window`-Einzelfeldstruktur,
- die implizite Modulstruktur `WindowModule -> ein Backend/Context/Facade`,
- die globale Interpretation von `Window.OnClose` als Modul-Dispose-Signal.

Bewusst erhalten bleibt:

- `EngineLoop` verarbeitet im aktuellen Legacy-Runtime-Pfad das Window der expliziten `LegacyWindowId`.
- `GameContext` enthält weiterhin ein einzelnes `IWindow`.
- Input, Cursor und Graphics verwenden vorerst den Context der `LegacyWindowId`.

Diese Punkte gehören in die GameInstance- und Loop-Phasen. Sie sind jetzt explizite Übergangspunkte statt versteckter `window.Window`-Zugriffe. Ein vollständiger Multi-Window-Message-Pump oder ein Loop pro GameInstance wurde nicht vorweggenommen.

## J. Änderungen

### API

- `TKingEngine.API/Module/Window/WindowId.cs`: neutrale Window-Identität.
- `TKingEngine.API/Module/Window/WindowState.cs`: expliziter Window-Lifecycle-State.
- `TKingEngine.API/Module/Window/IWindow.cs`: Identität, Extents, Minimize-, Resize- und State-Verträge.

### Internal Contracts

- `TKingEngine.Internal/Window/InputContext/IWindowInputContext.cs`: Window-Zuordnung des InputContext.
- `TKingEngine.Internal/Window/Event/WindowResizedEvent.cs`: Window-ID und Minimize-Information.

### Window Module und Root

- `WindowRegistry.cs`: Registry und Lifetime-Verwaltung mehrerer Instanzen.
- `WindowInstance.cs`: Besitzobjekt für eine konkrete Window-Ressource.
- `WindowModule.cs`: ersetzt Einzelfelder durch Registry und explizite Legacy-ID.
- `EngineBootstrap.cs`, `InputModule.cs`, `CursorModule.cs`, `GraphicsModule.cs`: lösen die Legacy-ID explizit über die Registry auf.
- `EngineBootstrap.cs`: entfernt die Kopplung `Window.OnClose -> RunDisposePhase`.

### Backend

- `IWindowBackend` ist disposable und besitzt damit die Backend-Lifetime einer Instanz.
- Resolver und Silk.NET-Backend akzeptieren `WindowId`.
- `SilkNetWindowDevice` modelliert Zustand, Extents, Minimize und Pending Resize pro Instanz.
- `SilkNetWindowInputContext` trägt die konkrete Window-ID.

Es existiert kein Testprojekt im Repository. Deshalb wurden keine künstlichen Testprojekte hinzugefügt. Die relevanten Manager-/Vertragsänderungen wurden kompiliert; echte native Multi-Window-Tests benötigen eine Plattform-Testumgebung und gehören als nächster Testschritt in die Window-/GameInstance-Testinfrastruktur.

## K. Übergabe an Phase 3: GameInstance

Phase 3 kann jetzt auf folgenden Grundlagen aufbauen:

1. Eine Engine-Komposition kann mehrere `WindowInstance`-Objekte besitzen.
2. Jede Window-Instanz hat eine stabile neutrale Identität.
3. Input-Kontexte können ein konkretes Window identifizieren.
4. Window State, Focus, Resize und Minimize sind nicht mehr nur implizite Backenddetails.
5. Window-Backend-Lifetime ist von der Engine-/Modul-Lifetime unterscheidbar.
6. Ein Window-Close beendet nicht mehr automatisch alle Window-/Modulressourcen.
7. `LegacyWindowId` markiert den verbleibenden Legacy-Pfad eindeutig, statt eine globale `Window`-Eigenschaft zu simulieren.

Vor der vollständigen GameInstance-Nutzung müssen noch entschieden werden:

- ob eine GameInstance ein oder mehrere Windows besitzt,
- wie Input- und Cursor-Contexts einer GameInstance zugeordnet werden,
- ob ein EngineLoop mehrere Windows pumpt oder ein WindowHost pro Scope entsteht,
- wann geschlossene Windows aus einer GameInstance entfernt werden,
- wie Graphics-Surfaces pro Window und GameInstance entstehen.

Der zentrale Architekturgrundsatz lautet:

```text
Window A != Window B
Window ist eine Ressource/Instanz, keine Engine.
Window.Close() beendet nicht automatisch die Engine.
```
