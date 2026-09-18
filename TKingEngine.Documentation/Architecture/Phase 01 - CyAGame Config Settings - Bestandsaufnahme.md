# Phase 01 - CyAGame.Config.Settings: Architektur und Bestandsaufnahme

Status: Analyse abgeschlossen. In dieser Phase wurden keine bestehenden Implementierungen umgebaut, geloescht oder migriert.

## Untersuchungsrahmen

Untersucht wurden die aktiven Quellen in `TKingEngine.API`, `TKingEngine.Infrastructure`, `TKingEngine.Internal`, `TKingEngine.Composition`, `TKingEngine.Root`, `TKingEngine.Modules` und `CyA`. `bin`-/`obj`-Artefakte und der im Arbeitsbaum bereits geloeschte alte Ordner `Create your Adventure` sind keine aktive Implementierungsgrundlage.

Ein Projekt oder Namespace `CyAGame.Config.Settings` existiert aktuell nicht. Der naechste vorhandene fachliche Bereich ist `CyA.Source.Configuration.Settings`.

## 1. Current Architecture

Die aktuelle Architektur unterscheidet zwischen:

- `Config`: externe, formatneutrale Aufbau- und Backend-Auswahl-Daten aus `Config/Engine.toml` und `Config/Game.toml`.
- `Settings`: externe Laufzeitdaten aus `Config/Settings/Engine.toml` und `Config/Settings/Game.toml`.
- typisierten internen Start-/Runtime-Objekten wie `WindowConfig`, `WindowSettings`, `GraphicsConfig` und `InputConfig`.
- spielseitigen Typen `CyAConfig` und `CyASettings`, die aus dem oeffentlichen `IGameConfiguration` erzeugt werden.

Der Einstieg ist `EngineBootstrap.Build` (`TKingEngine.Root/Engine/EngineBootstrap.cs:125-176`). Er registriert anhand von `GameConfig.ProjectRootPath` einen festen Satz von vier Quellen, laedt vorhandene Dateien und uebergibt das Ergebnis an `GameCompositionBuilder`. Der Builder konvertiert TOML-Dokumente ueber `ConfigurationDataAdapter` in formatneutrale `ConfigurationData`-Objekte. Module bekommen diese Daten als Konstruktorargumente.

Die Module interpretieren die Daten selbst:

- `WindowModule.Config` liest `Window` aus Engine Settings und erstellt daraus mutable `WindowSettings` sowie `WindowConfig`.
- `GraphicsModule.Config` liest `Graphics.VSync`.
- `InputModule.Config` liest die drei `Input.Enable*`-Werte aus Engine Config, nicht aus Engine Settings.
- `CursorModule` liest keine fachlichen Settings.
- CyA liest Game Config in `CyAConfig.From` und Game Settings in `CyASettings.From`.

Ein Runtime-Hot-Reload fuer genau zwei Settings-Dateien ist vorhanden. `SettingsFileWatcher` meldet Dateiereignisse, `SettingsReloadCoordinator` verarbeitet sie im `PreTick`-Zyklus. Engine Settings werden aktuell nur ueber `WindowModule.ReloadSettings` live angewendet. Game Settings werden an `IGameSettingsConsumer.ConfigureSettings` weitergereicht.

Ein expliziter Writer ist ebenfalls vorhanden. `TKingEngine.SaveEngineSettings()` schreibt den aus Window- und Graphics-Exporten gebildeten Engine-Settings-Datensatz. `TKingEngine.SaveGameSettings()` fragt einen `IGameSettingsProvider` ab und schreibt dessen Daten. Automatisches Speichern bei einer Runtime-Aenderung oder beim Shutdown ist nicht belegt.

## 2. Settings Components

| Component | Namespace / Project | Responsibility | Reads | Writes | Consumers | Status |
|---|---|---|---|---|---|---|
| `GameConfig` | `TKingEngine.API.Core.Game` / API | Instanzlokaler Kompositionsinput, insbesondere Root-Pfad und Requirements | keine Datei | keine Datei | `TKingEngine`, `EngineBootstrap` | Aktiv verwendet; oeffentliche API |
| `IGameConfiguration` | `TKingEngine.API.Core.Game` / API | Formatneutrale Lookup-Schnittstelle fuer Spielkonfiguration | keine Datei | keine Datei | CyA und Root-Adapter | Aktiv verwendet; oeffentliche API |
| `IGameSettingsConsumer` | `TKingEngine.API.Core.Game` / API | Optionaler Eingang fuer Game Settings | keine Datei | keine Datei | `GameRuntimeBuilder`, `CyAGame` | Aktiv verwendet; oeffentliche API |
| `IGameSettingsProvider` | `TKingEngine.API.Core.Game` / API | Expliziter Ausgang fuer Game-Settings-Persistierung | keine Datei | keine Datei | `EngineBootstrap`, `CyAGame` | Aktiv verwendet; oeffentliche API |
| `ConfigurationSource` | `TKingEngine.Infrastructure.Configuration.Sources` / Infrastructure | Vollqualifizierten Dateipfad kapseln | Pfad | keine Datei | Registry, Loader, Writer | Aktiv; intern |
| `FileConfigurationSourceReader` | `TKingEngine.Infrastructure.Configuration.Sources` / Infrastructure | Existenz pruefen und Datei als Stream oeffnen | TOML-/Config-Datei | keine Datei | `ConfigLoader` | Aktiv; intern |
| `ConfigLoader` | `TKingEngine.Infrastructure.Configuration.Loader` / Infrastructure | Source- und Parser-Orchestrierung | Stream der Source | keine Datei | `ConfigurationSourceRegistry` | Aktiv; kennt standardmaessig TOML |
| `TomlConfigurationParser` | `TKingEngine.Infrastructure.Configuration.Formats.Toml` / Infrastructure | Tomlyn-TOML in formatneutrales Modell konvertieren | TOML-Stream | keine Datei | `ConfigLoader` | Aktiv; intern |
| `ConfigurationValue`, `ConfigurationTable`, `ConfigurationArray`, `ConfigurationDocument` | `TKingEngine.Infrastructure.Configuration.Models` / Infrastructure | Formatneutrales Zwischenmodell | Parser-Ergebnis | keine Datei | Adapter, Writer | Aktiv; intern |
| `TomlConfigurationWriter` | `TKingEngine.Infrastructure.Configuration.Formats.Toml` / Infrastructure | Formatneutrales Modell als TOML schreiben | Dokument | TOML-Datei bzw. `.tmp` | `ConfigurationSourceRegistry` | Aktiv; explizit genutzt; intern |
| `SettingsFileWatcher` | `TKingEngine.Infrastructure.Configuration.HotReload` / Infrastructure | Eine Settings-Datei beobachten und Events debouncen | Dateisystemereignisse | keine Datei | `SettingsReloadCoordinator` | Aktiv; nur Settings, intern |
| `ConfigurationFileRegistration` | `TKingEngine.Composition.Configuration.Registration` / Composition | Owner/Kind/Source zusammenfassen | Source-Pfad | keine Datei | Registry, LoadResult | Aktiv; intern |
| `ConfigurationSourceRegistry` | `TKingEngine.Composition.Configuration.Registry` / Composition | Vier Quellen registrieren, laden, Settings laden und speichern | Config- und Settings-Dateien | Engine-/Game-Settings | Bootstrap, ReloadCoordinator, Builder | Aktiv; besitzt zu viele Orchestrierungsaufgaben |
| `ConfigurationDataAdapter` | `TKingEngine.Composition.Configuration.Adapter` / Composition | Infrastrukturmodell und internes/API-Modell konvertieren | `ConfigurationDocument`, `IGameConfiguration` | keine Datei | Builder, Registry | Aktiv; intern |
| `ConfigurationLoadResult` | `TKingEngine.Composition.Configuration.Results` / Composition | Geladene Documents nach Owner/Kind auffinden | Loader-Ergebnis | keine Datei | `GameCompositionBuilder` | Aktiv; intern |
| `ConfigurationData` | `TKingEngine.Internal.Configuration` / Internal | Formatneutrale Daten fuer Module, generisches `TryGet` | keine Datei direkt | keine Datei direkt | Window/Input/Graphics/Cursor, CyA indirekt | Aktiv; Runtime-Handoff, kein zentraler Runtime-State |
| `WindowConfig` | `TKingEngine.Internal.Window.Config` / Internal | Immutable Start-/Backend-unabhaengige Window-Daten | `ConfigurationData` indirekt | keine Datei | `WindowModule`, Window-Backend | Aktiv; teilweise Settings-Verantwortung |
| `WindowSettings` | `TKingEngine.Internal.Window.Settings` / Internal | Mutable gewuenschter Window-Zustand | `WindowModule`/Reload | ueber Export indirekt | `WindowModule`, Applier | Aktiv; Runtime-State lokal im Modul |
| `IWindowSettingsApplier` | `TKingEngine.Internal.Window.Settings` / Internal | Live-Apply-Grenze fuer Window Settings | keine Datei | veraendert Live-Window indirekt | `WindowModule`, `SilkNetWindowDevice` | Aktiv; internes Apply-Contract |
| `GraphicsConfig` | `TKingEngine.Internal.Graphics.Config` / Internal | Presentation-Konfiguration, aktuell VSync | `ConfigurationData` indirekt | ueber Export indirekt | `GraphicsModule`, Graphics-Backend | Aktiv; VSync wird gelesen und exportiert |
| `GraphicsSettings` | `TKingEngine.Internal.Graphics.Settings` / Internal | Backend-spezifischer Graphics-Konstruktor-Contract | Backendwahl in Builder | keine Datei | `GraphicsModule` | Aktiv; eigentlich Backend-Config, nicht Runtime Settings |
| `InputConfig` | `TKingEngine.Internal.Input.Backend.Config` / Internal | Geraete-Erzeugungsflags | `Config/Engine.toml` ueber Module | keine Datei | `InputModule` | Aktiv; nur Startup-Config |
| `InputSettings` / `CursorSettings` / `WindowBackendConfig` | jeweilige Internal-Namespaces | Marker fuer konkrete Backend-Auswahl | `Config/Engine.toml` indirekt | keine Datei | Backend-Resolver | Aktiv als Typkontrakte; nicht TOML-Runtime-Settings |
| `SettingsReloadCoordinator` | `TKingEngine.Root.Engine.Composition.Reload` / Root | Watcher-Signale im PreTick laden und anwenden | `Settings/Engine.toml`, `Settings/Game.toml` | keine Datei | Runtime-Registry, Window, Game | Aktiv; Root-Adapter, kein zentraler Settings-Service |
| `GameCompositionBuilder` | `TKingEngine.Root.Engine.Composition.Builder` / Root | Module registrieren, Config/Settings verteilen, Engine Settings exportieren | alle vier Quellen indirekt | Engine-/Game-Settings ueber Registry | Module, Bootstrap | Aktiv; Komposition und Persistenz gekoppelt |
| `CyAConfig` | `CyA.Source.Configuration` / CyA | Game Config `world.chunk_distance` typisieren | `IGameConfiguration` | keine Datei | `CyAGame` | Aktiv; keine eigene Datei-I/O |
| `CyASettings` | `CyA.Source.Configuration.Settings` / CyA | Game Settings `camera.*` typisieren, Defaults und Sensitivity-Pruefung | `IGameConfiguration` | als `Values` an Writer indirekt | `CyAGame`, SaveGameSettings | Aktiv; eigener Game-Runtime-State, intern |
| `CameraSettings` | `CyA.Source.Configuration.Settings` / CyA | Immutable Camera-Settingsdaten | `CyASettings` | keine Datei | `CyASettings`, `CyAGame` | Aktiv; intern |
| `CyAGame` | `CyA.Source` / CyA | Game-Consumer/Provider und Anwendung der Kamera-Settings | `Configure`, `ConfigureSettings` | liefert `GetSettings`; schreibt nicht selbst | `GameRuntimeBuilder`, Engine Save | Aktiv; Game darf Werte nur indirekt beim Erzeugen des Settings-Objekts liefern |

### Erzeugung und Verwendung

- `ConfigurationSourceRegistry.Register` erzeugt die vier Registrierungen.
- `EngineBootstrap` erzeugt Registry, LoadResult, Builder und Runtime-Builder.
- `GameCompositionBuilder` erzeugt `ConfigurationData`, Module und Backend-Konfigurationen.
- `GameRuntimeBuilder` ruft waehrend der Initialisierung `Configure`, `Configure(IGameConfiguration)` und `ConfigureSettings` am Game auf.
- `SettingsReloadCoordinator` und `SettingsFileWatcher` werden erst innerhalb des Runtime-Initialisierungsdelegaten erzeugt, und nur wenn ein `InputModule` vorhanden ist. Damit ist der Watcher aktuell implizit an die Input-Capability gekoppelt.

## 3. TOML Flow

### Startup: tatsaechlicher Ablauf

```text
GameConfig.ProjectRootPath
    |
    v
ConfigurationSourceRegistry.Register
    |
    +--> Config/Engine.toml
    +--> Config/Game.toml
    +--> Config/Settings/Engine.toml
    +--> Config/Settings/Game.toml
    |
    v
ConfigurationSourceRegistry.LoadAvailable
    |
    v
ConfigLoader.Load
    |
    v
FileConfigurationSourceReader.OpenRead
    |
    v
TomlConfigurationParser.Parse
    |
    v
Tomlyn.TomlSerializer.Deserialize<TomlTable>
    |
    v
ConfigurationDocument / ConfigurationValue
    |
    v
ConfigurationDataAdapter.Convert
    |
    v
ConfigurationData / IGameConfiguration
    |
    +--> WindowModule.Config
    +--> GraphicsModule.Config
    +--> InputModule.Config
    +--> CyAGame.Configure / ConfigureSettings
```

Der Pfad wird aus `ProjectRootPath` plus exakt `Config` und `Settings` gebildet (`ConfigurationSourceRegistry.cs:85-106`). Die Source normalisiert ihn mit `Path.GetFullPath`. Der Reader prueft `File.Exists` und oeffnet mit `FileShare.Read`. Fehlende Dateien werden in `LoadAvailable` uebersprungen; beim gezielten `LoadSettings` wird `null` zurueckgegeben.

Tomlyn ist in `TKingEngine.Infrastructure.csproj` als Version `2.10.1` referenziert. Der Parser liest den vollstaendigen Stream, deserialisiert in `TomlTable` und konvertiert Tabellen, Arrays und skalare Werte in ein formatneutrales Modell.

### Defaults und ungueltige Daten

- TKE hat kein globales Default-Merging fuer TOML-Dokumente.
- Fehlende komplette Dateien fuehren bei Config/Settings zu leerem oder uebersprungenem Input.
- `WindowModule.Config` startet mit Defaults aus `WindowSettings`/`WindowConfig` und ueberschreibt nur bestimmte positive bzw. nichtleere Werte.
- `GraphicsModule.Config` startet mit `GraphicsConfig.VSync = true`.
- `InputModule.Config` startet mit den Defaults aus `InputConfig` und liest Config-Werte.
- `CyASettings.From` setzt `invert_x`/`invert_y` auf `false` bei fehlendem oder nicht-true Wert und Sensitivity auf `0.0025f` bei fehlendem Wert.
- Parsingfehler werden als `FormatException` aus `TomlConfigurationParser` geworfen.
- Backend-Werte werden in `GameCompositionBuilder.ValidateBackend` und `CreateGraphicsSettings` per `InvalidOperationException` validiert.
- Window-Mode-Namen und Dimensionen werden in `WindowModule.Config` bzw. `ReloadSettings` validiert.
- CyA verwirft nichtpositive Sensitivity mit `InvalidOperationException`.
- Eine zentrale Schema-/Gesamtvalidierung existiert nicht. `ConfigurationData.TryGet` liefert bei fehlenden, nullen oder nicht konvertierbaren Werten nur `false`; das kann lokal zu Default-Verhalten fuehren.

## 4. TOML Writing

Schreiben findet statt, ist aber nicht automatisch:

```text
TKingEngine.SaveEngineSettings()
    -> GameCompositionBuilder.SaveEngineSettings()
    -> WindowModule.ExportSettings() + GraphicsModule.ExportSettings()
    -> ConfigurationDataAdapter.ToDocument()
    -> TomlConfigurationWriter.WriteToFile()
    -> Config/Settings/Engine.toml
```

```text
TKingEngine.SaveGameSettings()
    -> IGameSettingsProvider.GetSettings()
    -> ConfigurationDataAdapter.FromGameConfiguration()
    -> TomlConfigurationWriter.WriteToFile()
    -> Config/Settings/Game.toml
```

`TomlConfigurationWriter` serialisiert das komplette formatneutrale Dokument. Einzelne TOML-Schluessel werden nicht in-place editiert. Vor dem Replace wird in `destination.Path + ".tmp"` geschrieben, der Stream geflusht und die temporaere Datei mit `File.Move(..., true)` ersetzt. Das ist ein temp-file-basierter Replace und reduziert Teildateien, aber eine weitergehende Transaktions-/Versions-/Lock-Strategie ist nicht vorhanden.

Bei Fehlern werden temporaere Dateien best effort geloescht; Schreibfehler werden als `IOException` weitergegeben. Es gibt keinen expliziten Mutex und keine koordinierte Single-Writer-Regel. `FileShare.None` sperrt den temporaren Zieldateizugriff waehrend des Schreibens, loest aber keine konkurrierenden Saves auf. Ein File-Watcher erkennt einen Replace potentiell als eigenes Dateiereignis; eine Herkunftsmarkierung oder Loop-Protection existiert nicht.

Es ist nicht belegt, dass beim normalen Shutdown gespeichert wird. `EngineBootstrap` schliesst beim Shutdown Loop und Watcher und fuehrt die Modul-Dispose-Phase aus. Die Saves sind separate oeffentliche, explizite Methoden.

## 5. Consumers

| Setting / Daten | Consumer | Verwendung |
|---|---|---|
| `Config/Engine.toml: Window.Backend` | `GameCompositionBuilder`, Window-Resolver | Auswahl/Validierung des SilkNet-Backends |
| `Config/Engine.toml: Graphics.Backend` | `GameCompositionBuilder` | Auswahl/Validierung Vulkan |
| `Config/Engine.toml: Input.Backend` | `GameCompositionBuilder` | Validierung SilkNet |
| `Config/Engine.toml: Input.EnableKeyboard/Mouse/Gamepad` | `InputModule.Config` | Bestimmt, welche physischen Geraete aktiviert werden |
| `Config/Engine.toml: Cursor.Backend` | `GameCompositionBuilder` | Validierung SilkNet |
| `Settings/Engine.toml: Window.Title` | `WindowModule` | Initialer und reloadbarer Fenstertitel |
| `Settings/Engine.toml: Window.Width/Height` | `WindowModule` | Initiale und reloadbare Dimensionen |
| `Settings/Engine.toml: Window.Resizable` | `WindowModule` und Window-Applier | Initiale und reloadbare Resize-Eigenschaft |
| `Settings/Engine.toml: Window.Mode` | `WindowModule`, `IWindowSettingsApplier`, Window-Backend | Windowed/Fullscreen/Borderless-Anwendung |
| `Settings/Engine.toml: Graphics.VSync` | `GraphicsModule` | Konfiguration des Graphics-Presentation-Backends; kein laufender Apply beim Reload |
| `Settings/Game.toml: camera.invert_x/invert_y` | `CyASettings`, `CyAGame` | Kameraeingabe-Inversion |
| `Settings/Game.toml: camera.sensitivity` | `CyASettings`, `CyAGame` | Wird validiert und als Settings-State gehalten; in den gelesenen CyA-Code-Stellen nicht zur Look-Berechnung verwendet |
| `Config/Game.toml: world.chunk_distance` | `CyAConfig`, `CyAGame` | Log-Ausgabe und Game-Konfiguration; weitere World-Verwendung ist in den untersuchten aktiven Quellen nicht belegt |

Assets, Renderer, Mesh, Texture, Material, Camera und Time besitzen in der untersuchten aktiven Settings-Pipeline keine direkte TOML-Settings-Lesestelle. `ShaderLoader` liest Quelldateien, das ist Asset-I/O und keine Settings-Persistierung.

## 6. Dependencies und Ownership

```text
CyA
  -> TKingEngine.API + TKingEngine.Root
  -> IGameConfiguration / SettingsConsumer / SettingsProvider

TKingEngine.Root
  -> Composition, Infrastructure, Internal, Modules, API
  -> besitzt Bootstrap, Composition Builder, Reload Coordinator

TKingEngine.Composition
  -> Infrastructure + Internal + API
  -> registriert Sources und adaptiert Daten

TKingEngine.Infrastructure
  -> Tomlyn + Dateisystem
  -> besitzt Datei-I/O, TOML Parser/Writer und Watcher

TKingEngine.Internal
  -> formatneutrale Modul-Handoff-Typen und interne Apply-Contracts

Modules
  -> erhalten `ConfigurationData` vom Root; sie kennen weder TOML noch Dateipfade
```

Aktuelle Ownership:

- Die Registry kennt konkrete Dateipfade und ist zugleich Source-Registry, Load-Aufruf, Settings-Load und Save-Fassade.
- Infrastructure kennt TOML und File-System. Das ist layer-seitig passend fuer die externe Grenze.
- Root entscheidet, wann geladen, verteilt und angewendet wird.
- Module interpretieren fachliche Schluessel und halten lokale mutable Zustandsobjekte.
- CyA besitzt die Interpretation seiner Game Settings und liefert beim expliziten Save sein `IGameConfiguration`.
- Kein Consumer ausser der Root-/Composition-Persistenzschicht schreibt Dateien.
- Kein Modul kennt TOML oder konkrete Settings-Dateipfade.

Eine direkte zyklische Projektabhaengigkeit ist aus den Projektdateien nicht ersichtlich. Fachlich besteht jedoch eine starke Kopplung der Root-Komposition an konkrete interne Settings-/Config-Typen und an konkrete SilkNet/Vulkan-Backend-Typen. Zudem ist der Reload an `InputModule` gekoppelt, obwohl Window- und Game-Reload nicht fachlich von Input abhaengen.

## 7. Verantwortlichkeitsanalyse

| Bereich | Aktueller Ort | Bewertung |
|---|---|---|
| Discovery | `ConfigurationSourceRegistry.Register` | Fester Pfadaufbau fuer genau vier Dateien; keine allgemeine Discovery |
| Loading | `ConfigLoader`, `FileConfigurationSourceReader`, teilweise Registry | Sauber getrennt aufgeteilt, aber Registry orchestriert den konkreten Aufruf |
| Parsing | `TomlConfigurationParser` | Eigene TOML-Grenze; formatneutrales Ergebnis |
| Validation | Builder, Module, CyA | Verteilt und schluessel-/domainenspezifisch; keine zentrale Validierung |
| Runtime State | Window: `WindowSettings`; Graphics: `GraphicsConfig`; CyA: `CyASettings` | Mehrere lokale Repräsentationen, kein gemeinsamer Settings-State |
| Diff | `WindowModule.ReloadSettings` | Nur Window, manuell ueber Feldvergleich; kein generischer Diff |
| Watching | `SettingsFileWatcher` | Ein-Datei-Watcher, nicht rekursiv, 250-ms-Debounce |
| Hot Reload | `SettingsReloadCoordinator` | Root-PreTick-Koordination; nur Window live apply, Game consumer callback |
| Applying | `IWindowSettingsApplier` und Window-Backend | Nur Window operationalisiert externe Aenderungen |
| Writing | `TomlConfigurationWriter`, Registry, Builder | Kompletter Dokument-Replace; Save-Pfad ist explizit |

Die groesste Mehrfachverantwortung liegt in `ConfigurationSourceRegistry`: Sie kennt Pfadlayout, Registrierungen, Existenzsemantik, Loader-Erzeugung, Settings-Loading, Adapter und Writer. `GameCompositionBuilder` verbindet ausserdem Module-Registrierung mit Engine-Settings-Export und Save-Aufruf. Das ist noch kein monolithischer All-in-one-Parser, aber eine klare Orchestrierungs-Konzentration.

## 8. Duplications

### Vorhandene Ueberschneidungen

- Defaults fuer Window existieren parallel in `WindowConfig` und `WindowSettings` mit denselben Werten.
- `WindowModule.Config` und `WindowModule.ReloadSettings` lesen dieselben fuenf Window-Schluessel und enthalten fast dieselbe Parsing-/Validierungslogik.
- `ConfigurationSourceRegistry.LoadAvailable` und `LoadSettings` erzeugen jeweils eigene `ConfigLoader`-Instanzen und behandeln Quellen in zwei Pfaden.
- Engine Settings werden beim Startup einmal in Module konvertiert, beim Reload erneut aus der Datei geladen und beim Save erneut aus lokalen Modulzustanden rekonstruiert.
- `CyASettings.Defaults` und Defaults in `CyASettings.From` sind doppelt verteilt; `CyAConfig` verwendet einen weiteren Default-Mechanismus.

### Nicht gefunden

- Kein zweiter TOML-Parser.
- Kein zweiter TOML-Writer.
- Keine zweite aktive generische File-Settings-Persistenz.
- Keine weiteren `FileSystemWatcher`-basierenden Settings-Systeme.
- Keine direkte TOML-Dateioperation in Modules oder CyA.

## 9. Legacy / Unused / Unclear

### Aktiv verwendet

`ConfigLoader`, TOML Parser, TOML Writer, Source Registry, Adapter, `ConfigurationData`, `WindowModule`-Settings, `GraphicsModule`-Export, `CyAConfig`, `CyASettings`, `SettingsFileWatcher` und `SettingsReloadCoordinator` sind durch aktuelle Aufrufketten belegt.

### Indirekt verwendet

`WindowConfig`, `GraphicsConfig`, `InputConfig`, `GraphicsSettings`, `InputSettings`, `CursorSettings` und `WindowBackendConfig` werden nicht selbst aus Dateien geladen. Sie werden durch Root erzeugt bzw. durch Module aus `ConfigurationData` befuellt und an Backend-Resolver weitergegeben.

### Wahrscheinlich ueberfluessig oder veraltet

- `configuredEngineConfiguration` und `configuredEngineSettings` in mehreren Modulen speichern lediglich die bereits uebergebenen Referenzen; in den gelesenen Methoden erzeugen sie keine weitere Funktion.
- Die `engineConfiguration`-/`engineSettings`-Felder in `WindowModule`, `GraphicsModule`, `InputModule` und `CursorModule` sind neben dem direkten Config-Handoff teilweise redundant.
- `GraphicsSettings`, `InputSettings`, `CursorSettings` und `WindowBackendConfig` tragen den Namen Settings, obwohl sie im aktuellen Design Backend-Selection-/Construction-Contracts sind. Das ist eine semantische Altlast, aber kein unbenutzter Code.
- `CyASettings` implementiert `IGameConfiguration`, hat aber keine Setter oder Command-/Mutation-API. Es ist daher eher ein immutable Snapshot/Value-Objekt als ein mutierbarer Runtime Settings Store.

Eine definitiv unbenutzte aktive Settings-Klasse oder ein alter aktiver TOML-Serializer konnte nicht belastbar nachgewiesen werden. Historische Dokumentation beschreibt fruehere Designs, ist aber kein Beleg fuer aktive Codepfade.

## 10. Current Hot Reload Status

**Hot Reload vorhanden: teilweise bzw. kontrolliert vorhanden.**

- Beobachtet werden `Config/Settings/Engine.toml` und `Config/Settings/Game.toml`.
- `SettingsFileWatcher` beobachtet nicht rekursiv (`IncludeSubdirectories = false`) und filtert auf den jeweiligen Dateinamen.
- `Changed`, `Created`, `Deleted` und `Renamed` werden behandelt.
- Ein `Timer` debounced Ereignisse mit 250 ms.
- Es gibt kein Diff-Objekt und keinen allgemeinen Validator.
- Engine Reload wird im naechsten Runtime-PreTick verarbeitet.
- Window Settings werden validiert, verglichen und ueber `IWindowSettingsApplier` angewendet.
- Game Settings werden neu geladen und an `IGameSettingsConsumer` gegeben; CyA validiert Sensitivity und ersetzt bei Erfolg seinen lokalen Snapshot.
- Fehler werden im Coordinator geloggt; der bisherige Window-/Game-Zustand bleibt bei Exception unveraendert.
- Es gibt keine Rekursion, keine Watcher-Ueberwachung von `Config/*.toml` und keine belegte Loop-Protection gegen eigene Writes.
- Der Watcher wird nur erzeugt, wenn `InputModule` im Runtime-Aufbau vorhanden ist. Das ist eine konkrete, vermutlich unbeabsichtigte Capability-Kopplung.

## 11. Current Runtime Modification

Das Game kann den laufenden Window-Modus ueber die oeffentliche API `IWindow.SetMode` aendern; CyA macht dies bei F11. Diese Aenderung geht direkt an das Window-Backend und ist kein Update des `CyASettings`-Objekts. Sie wird nicht automatisch in TOML gespeichert.

Das Game kann `CyASettings` waehrend der Runtime nicht ueber die vorhandene API mutieren: `CameraSettings` besitzt nur get-only Properties, `CyASettings.Camera` ist get-only, und `CyAGame.GetSettings` liefert den aktuellen Snapshot. Die API bietet keine allgemeine Settings-Mutation.

Externe Datei-Aenderungen koennen Window Settings live anwenden und Game Settings an CyA uebergeben. Graphics `VSync` wird beim initialen Config-Schritt gelesen, aber `SettingsReloadCoordinator` ruft fuer Engine Reload nur `WindowModule.ReloadSettings` auf. Ein VSync-Hot-Apply ist daher nicht belegt.

## 12. Architecture Problems and Risks

1. **Kein zentraler Runtime Settings State:** TOML-Daten werden in mehrere lokale Objekte kopiert. Startup, Reload und Save benutzen unterschiedliche Repräsentationen. Betroffene Stellen: `GameCompositionBuilder`, `WindowModule`, `GraphicsModule`, `CyASettings`.
2. **Validierung ist verteilt:** Format-, Backend-, Window- und Game-Validierung liegen in Parser, Builder, Module und CyA. Es gibt keine einheitliche Fehler-/Diagnostics-Struktur und keine zentral definierte Partial-Update-Regel.
3. **Kein allgemeiner Diff:** Nur Window vergleicht Felder manuell. Graphics und Game besitzen keine fachliche Diff-Abstraktion.
4. **Reload und Apply sind gekoppelt:** `SettingsReloadCoordinator` kennt `WindowModule`, `IGameSettingsConsumer` und Mouse-Delta-Verhalten. Der Watcher selbst ist zwar passiv, der Coordinator ist bereits domänenspezifische Orchestrierung.
5. **Settings-Persistierung rekonstruiert Daten:** Engine Save merged nur `WindowModule.ExportSettings` und `GraphicsModule.ExportSettings`. Andere Engine-Settings, etwa Input-Flags, werden nicht aus einem zentralen Snapshot gespeichert. Das kann Werte aus der urspruenglichen Datei verlieren.
6. **VSync ist semantisch inkonsistent:** `Graphics.VSync` liegt in Settings und wird exportiert, wird aber nicht durch den Hot-Reload-Apply-Pfad verarbeitet.
7. **Potentielle Watcher-Write-Schleife:** Writer ersetzt die beobachtete Datei; Watcher besitzt keine Herkunfts- oder Selbstwrite-Unterdrueckung. Ein Ereignis fuehrt mindestens zu einem erneuten Load, auch wenn kein fachlicher Unterschied vorliegt.
8. **Fehlende Writer-Konkurrenzkoordination:** Temp-Datei und `FileShare.None` helfen gegen Teilwrites, aber mehrere Saves und Watcher-Reloads sind nicht zentral serialisiert.
9. **Leere/fehlende Werte koennen still Defaults ausloesen:** `ConfigurationData.TryGet` meldet viele Fehler nur als `false`; fachliche Schichten entscheiden dann lokal, ob Default oder Fehler folgt.
10. **Unnoetige Root-/Modul-Kopplung:** Root kennt konkrete Backend-Config-Klassen und TOML-nahe `ConfigurationData`-Handoffs. Die Module kennen zwar keine Dateien, aber ihre Konstruktoren nehmen bereits Persistenzdaten entgegen.
11. **Capability-Kopplung des Watchers:** Hot Reload wird in `GameRuntimeBuilder` nur innerhalb `if (input is not null)` registriert.
12. **API-Grenze ist grob:** `IGameConfiguration.Values` exponiert verschachtelte `object`-Dictionaries. TOML bleibt verborgen, aber Typ- und Schema-Sicherheit ist gering.

Nicht als bestehendes Problem behauptet werden kann, dass eine echte zyklische Projekt-Dependency existiert; die Projektdateien zeigen keine solche Cycle. Das Risiko ist fachliche Kopplung, nicht nachgewiesene Assembly-Zirkularitaet.

## 13. Proposed Target Architecture fuer `CyAGame.Config.Settings`

Der Zielbereich sollte eine eigene, fachlich typisierte Settings-Fassade erhalten, ohne TOML oder `FileSystemWatcher` in der Game-API zu veroeffentlichen. Die genaue Klassenzahl sollte klein bleiben:

```text
CyAGame.Config.Settings (fachliche Settings Runtime / Facade)
    |
    +-- SettingsSourceDiscovery       (Pfad-/Source-Aufloesung)
    +-- SettingsLoader                (Stream/Filezugriff)
    +-- SettingsParser                (TOML -> neutrales Dokument)
    +-- SettingsValidator             (Schema und fachliche Regeln)
    +-- SettingsRuntime               (aktueller typisierter Snapshot)
    +-- SettingsDiffer                (Snapshot -> ChangeSet)
    +-- SettingsWatcher               (nur Ereignisse)
    +-- SettingsApplier               (ChangeSet auf Engine/Game anwenden)
    +-- SettingsWriter                (Snapshot -> atomarer Dateischreibvorgang)
```

Empfohlene Trennung:

- Discovery liefert Quellen und kennt keine Settings-Werte.
- Loader oeffnet Quellen, besitzt keinen Runtime-State.
- Parser kennt TOML, erzeugt ein neutrales Dokument oder ein typisiertes Zwischenmodell.
- Validator erzeugt strukturierte Fehler und veraendert keinen Runtime-State.
- Runtime besitzt genau einen gueltigen Snapshot pro Settings-Owner.
- Differ vergleicht alten und neuen Snapshot und fuehrt nichts aus.
- Watcher meldet nur Source-Aenderungen und enthaelt keine Loading-/Apply-Logik.
- Applier entscheidet anhand des ChangeSets, welche Runtime-Subsysteme betroffen sind.
- Writer persistiert einen validierten Snapshot und besitzt die einzige Schreibstrategie.

Die bestehende TKE-Schichtung legt nahe, File-System, TOML und Watcher in Infrastructure zu halten, die Source-/Load-Orchestrierung in Composition/Root anzubinden und typisierte Runtime-Contracts in Internal bzw. eine spaetere Config-Assembly zu legen. CyA-spezifische Schluessel und Modelle bleiben im Game-Besitz.

## 14. Target Data Flows

### Startup

```text
Settings/*.toml
    -> Discovery
    -> Loader
    -> Parser
    -> Validator
    -> Settings Runtime Snapshot
    -> Engine / Modules / Game
```

### Externer Hot Reload

```text
Settings/*.toml
    -> Watcher
    -> Loader
    -> Parser
    -> Validator
    -> Diff
    -> Apply
    -> Settings Runtime Snapshot
    -> betroffene Subsysteme
```

### Aenderung aus dem Game

```text
Game
    -> Settings Runtime Command/Mutation
    -> Validate
    -> Diff
    -> Apply
    -> Runtime Snapshot
    -> Writer
    -> Settings/*.toml
```

Diese drei Flows sind Zielbilder, keine Beschreibung des aktuellen Codes. Im aktuellen Code existieren Loader, Parser, Writer, Watcher und Window-Apply bereits, aber nicht als ein zusammenhaengendes `CyAGame.Config.Settings`-System.

## 15. Target Ownership und Public/Internal Boundary

### Ownership-Vorschlag

- Settings Runtime besitzt den letzten gueltigen Snapshot.
- Discovery besitzt Source-Identitaeten und Pfadregeln.
- Loader besitzt Datei-/Stream-Lesen, aber keinen Runtime-State.
- Parser besitzt TOML-Konvertierung, aber keine fachliche Validierung.
- Validator besitzt Schema-/Wertepruefung, aber keine Seiteneffekte.
- Differ besitzt nur Vergleich und ChangeSet-Erzeugung.
- Watcher besitzt nur Dateiereignisse und Debounce.
- Applier besitzt die kontrollierte Weiterleitung an Window, Graphics und Game.
- Writer besitzt atomaren Save und die Serialisierung, aber nicht die Runtime-Entscheidung, wann gespeichert wird.
- Engine/Root orchestriert Lifecycle und entscheidet, wann Watcher, Apply und Dispose stattfinden.
- CyA besitzt seine fachlichen Game-Settings, deren Defaults und Regeln; TKE sollte CyA-Schluessel nicht interpretieren.

### Public

Voraussichtlich public sollten nur stabile, formatneutrale und fachliche Contracts sein: typisierte Game-Settings-Modelle, kontrollierte Read-/Mutation-Operationen und eventuell ein Ergebnis-/Fehlermodell fuer Game-Integratoren. Die vorhandene `IGameConfiguration` kann als Uebergang dienen, ist aber fuer eine typsichere Zielarchitektur sehr grob.

### Internal

Internal bleiben sollten TOML-Parser, `Tomlyn`-Typen, `ConfigurationDocument`, `ConfigurationValue`, konkrete File-System-Reader, `FileSystemWatcher`, Debounce, atomarer Writer, Pfadlayout, `ConfigurationSourceRegistry`, Root-Reload-Koordination und konkrete Applier-/Backend-Adapter. Diese Details sollen nicht Bestandteil einer oeffentlichen Game-API werden.

## 16. Migration Plan

1. **Vertrag und Bestand einfrieren:** Aktuelle Dateinamen, Sections, Keys, Defaults und die Trennung `Config`/`Settings` als Kompatibilitaetsmatrix testen. Keine Umbenennung in dieser Phase.
2. **Diagnostik und Validierungsmodell:** Zuerst strukturierte Load-/Parse-/Validation-Fehler definieren, ohne Module zu migrieren. Bestehende lokale Regeln dabei explizit erfassen.
3. **Runtime-Snapshot einfuehren:** Einen zentralen, typisierten Snapshot fuer Engine Settings neben den bestehenden lokalen Modulobjekten aufbauen. Zunaechst nur Startup lesen und vergleichen.
4. **Adapter statt Direktumbau:** `WindowModule`, `GraphicsModule` und CyA ueber Adapter aus dem Snapshot speisen. TOML bleibt hinter Infrastructure verborgen.
5. **Diff und Apply generalisieren:** Window-Apply aus `WindowModule.ReloadSettings` in einen kontrollierten Settings-Apply-Pfad ueberfuehren; danach Graphics und Game getrennt behandeln.
6. **Watcher entkoppeln:** Watcher aus der Input-bedingten Runtime-Erzeugung loesen und als Root-Lifecycle-Ressource besitzen. Erst danach File-Hot-Reload fuer weitere Sektionen aktivieren.
7. **Writer zentralisieren:** Save-Entscheidung, Serialisierung, Konkurrenzschutz und Self-write-Unterdrueckung in einem Writer-/Persistence-Adapter zusammenfassen. Bestehende explizite Save-Methoden vorerst als Fassade beibehalten.
8. **Game-Settings API migrieren:** CyA von generischem `IGameConfiguration` auf einen typisierten, kontrolliert mutierbaren Settings-Vertrag umstellen. Erst dann Game->Settings->File implementieren.
9. **Altpfade entfernen:** Erst wenn alle Consumers den Snapshot/Adapter verwenden, redundante Modulfelder, doppelte Defaults und direkte Registry-Save-Orchestrierung entfernen.

Direkt uebernehmbar sind der formatneutrale Configuration-Value-Baum, `TomlConfigurationParser`, der atomare Temp-File-Ansatz des Writers und der passive/debounced Charakter des Watchers. Angepasst werden muessen Source Registry, Validator-/Error-Flows, Window-/Graphics-/CyA-Adapter und Reload-Koordination. Spaeter ersetzt werden sollten die breite `ConfigurationData`-Uebergabe als dauerhafter Runtime-Vertrag und die verteilte Save-Rekonstruktion. Entfernen sollte man erst nach Migration die doppelten lokalen Parsepfade und ungenutzten Referenzfelder. Config-Backend-Auswahl und echte Runtime Settings sollten bewusst getrennt bleiben.

## 17. Recommended Next Phase

**Empfohlene genau eine naechste Phase: Phase 02 - Settings-Vertrag, Schema und Validierungsmodell spezifizieren.**

Diese Phase sollte noch keine Hot-Reload-, Writer- oder Modul-Migration implementieren. Sie sollte die bestehenden vier Dateien, Sections, Keys, Datentypen, Defaults, Fehlersemantik und die public/internal Contracts als verbindliche Matrix festlegen. Erst danach ist eine sichere Runtime-State-Implementierung moeglich.

## Evidenz und offene Punkte

- Belegt durch aktive Quellen: vier TOML-Quellen, Tomlyn `2.10.1`, Settings-Watcher, expliziter Writer, Window-Apply, CyA-Consumer/Provider.
- `Graphics.VSync`-Hot-Apply ist im aktuellen Code nicht belegt und sollte vor einer Zielmigration durch einen Test bestaetigt oder ausgeschlossen werden.
- Ob `SaveEngineSettings` oder `SaveGameSettings` von externem Host-Code tatsaechlich aufgerufen werden, ist aus den Engine-Quellen nicht ersichtlich. Es gibt die oeffentlichen Methoden, aber keinen Aufruf in `CyA`.
- Ob weitere World-/Camera-Systeme ausserhalb der gelesenen aktiven Quellen `chunk_distance` oder Sensitivity verwenden, ist fuer die Settings-Pipeline nicht belegt und muss bei einer spaeteren Consumer-Migration erneut verifiziert werden.
