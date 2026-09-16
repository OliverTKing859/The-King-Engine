# 🚀 TKE – Nächster Meilenstein

Die bisherigen Architekturphasen wurden geplant und anschließend implementiert und getestet.

Die aktuelle TKE-Grundarchitektur ist damit auf dem Weg zu einer echten modularen Engine:

```text
Engine
    ↓
Composition
    ↓
Dependency Resolution
    ↓
GameInstance
    ↓
Module
    ↓
Lifecycle
    ↓
Runtime
```

Die bisherigen Arbeiten sollen **nicht erneut grundlegend umgebaut werden**.

Der nächste Meilenstein konzentriert sich auf die Systeme, die diese Architektur vollständig machen:

```text
Config
Settings
Module Configuration
File-based Configuration
Testing
Window Modes
Multithreaded Runtime
```

Dabei ist die wichtigste Aufgabe zunächst nicht die Implementierung, sondern die **semantische und architektonische Klärung**.

---

# 🧭 1. Grundsatz: Erst Bedeutung definieren, dann implementieren

TKE besitzt aktuell verschiedene Begriffe wie:

- `Config`
    
- `Settings`
    
- `ModuleConfig`
    
- `ModuleSettings`
    
- `EngineConfig`
    
- `EngineSettings`
    
- `GameConfig`
    
- `GameSettings`
    

Diese Begriffe dürfen nicht nur unterschiedliche Klassennamen für dieselbe Funktion sein.

Vor der Implementierung muss deshalb geklärt werden:

> Was bedeutet Config in TKE wirklich?

> Was bedeutet Settings in TKE wirklich?

> Wann existieren sie?

> Wer besitzt sie?

> Wer darf sie verändern?

> Wie lange leben sie?

> Wie gelangen sie in ein Modul?

> Was davon ist Teil des Lifecycle und was davon ist Runtime-State?

---

# 🧠 2. Config vs. Settings – Semantik untersuchen

Eine mögliche Hypothese ist:

```text
Config
    = Wie wird etwas aufgebaut / initialisiert?

Settings
    = Wie soll sich eine bereits laufende Runtime verhalten?
```

Diese Definition ist **noch keine TKE-Regel**.

OpenCode soll anhand der bestehenden Architektur prüfen, ob diese Trennung sinnvoll ist.

Dabei insbesondere untersuchen:

### Config

Mögliche Eigenschaften:

- wird vor oder während des Modulaufbaus benötigt
    
- beeinflusst Composition oder Initialisierung
    
- wird validiert
    
- bestimmt technische Ressourcen
    
- kann für die Erstellung eines Systems notwendig sein
    
- ist möglicherweise nach Activation nicht mehr frei veränderbar
    

### Settings

Mögliche Eigenschaften:

- beschreibt veränderbares Verhalten
    
- kann während Runtime verändert werden
    
- muss möglicherweise nicht zur Erstellung eines Moduls vorhanden sein
    
- kann UI-/Gameplay-/Engine-Einstellungen repräsentieren
    
- kann persistent gespeichert werden
    

Diese Punkte müssen überprüft und nicht einfach übernommen werden.

---

# 🏗️ 3. Engine vs. Game Ownership

Eine zentrale Architekturentscheidung ist:

> Gehören Config und Settings der Engine oder der GameInstance?

Untersuche mindestens:

```text
Engine
├── EngineConfig
├── EngineSettings
│
└── GameInstance
    ├── GameConfig
    ├── GameSettings
    │
    └── Modules
```

Aber nicht automatisch davon ausgehen, dass diese Struktur richtig ist.

Für jede Kategorie bestimmen:

- Owner
    
- Scope
    
- Lifetime
    
- Zugriff
    
- Mutierbarkeit
    
- Lifecycle-Zeitpunkt
    
- Persistenz
    
- Thread-Affinität
    

Insbesondere unterscheiden:

```text
Engine-wide
GameInstance-wide
Window-specific
Module-specific
Shared
```

Ein Wert darf nicht nur deshalb Engine-global werden, weil mehrere Module ihn benötigen.

---

# 🧩 4. ModuleConfig endlich mit echter Bedeutung versehen

Das ist einer der wichtigsten Punkte dieses Meilensteins.

Aktuell existieren ModuleConfig-/Settings-Konzepte teilweise bereits, aber deren Rolle im Lifecycle muss eindeutig werden.

Untersuche insbesondere:

```text
Module
├── Config
├── Settings
└── Runtime
```

und den Lifecycle:

```text
Build
 ↓
Config
 ↓
Register
 ↓
Wire
 ↓
Validate
 ↓
Native Resources Ready
 ↓
Activate
 ↓
Runtime
```

Es muss geklärt werden:

### Wann erhält ein Modul seine Config?

### Wer erzeugt sie?

### Wer validiert sie?

### Wann darf das Modul sie lesen?

### Darf Config nach `Activate` noch verändert werden?

### Was passiert bei ungültiger Config?

### Kann ein Modul ohne Config existieren?

### Was ist Default Config?

### Wie werden ModuleConfig und ModuleSettings voneinander getrennt?

### Können Settings während Runtime geändert werden?

### Was passiert bei einer Änderung von Settings?

Beispiel:

```text
GraphicsConfig
    → beeinflusst Aufbau/Initialisierung

GraphicsSettings
    → beeinflusst Runtime-Verhalten
```

Aber auch hier gilt:

> Nicht jede Eigenschaft muss automatisch in eine dieser Kategorien fallen.

---

# 🔄 5. Config in den Lifecycle integrieren

Die bestehende Lifecycle-Struktur soll als Grundlage erhalten bleiben:

```text
Build
 ↓
Config
 ↓
Register
 ↓
Wire
 ↓
Validate
 ↓
Native Resources Ready
 ↓
Activate
 ↓
Runtime
```

Untersuche, ob `Config` tatsächlich eine eigenständige Lifecycle-Phase benötigt oder ob Config-Anwendung Teil von `Build` bzw. `Config` sein sollte.

Ziel ist eine eindeutige Semantik:

```text
Build
    → Komponenten entstehen

Config
    → Komponenten erhalten ihre konfigurierte Struktur

Register
    → Services/Abhängigkeiten registrieren

Wire
    → Abhängigkeiten verbinden

Validate
    → fertige Konfiguration und Composition prüfen

Native Resources Ready
    → GPU/Window/etc. Ressourcen verfügbar

Activate
    → Runtime wird aktiv

Runtime
    → laufendes System
```

Diese Bedeutung darf nicht nur dokumentiert, sondern muss durch die tatsächliche Implementierung getragen werden.

---

# 📁 6. File-based Configuration

Config und Settings sollen aus Dateien geladen werden können.

Mindestens untersuchen:

```text
JSON
JSON5
YAML
```

Beispielsweise:

```text
config.json
config.json5
config.yaml

settings.json
settings.json5
settings.yaml
```

Dabei darf kein Modul selbst das jeweilige Dateiformat implementieren.

Nicht:

```text
WindowModule
    ↓
JsonSerializer.Deserialize(...)
```

oder:

```text
GraphicsModule
    ↓
YamlParser
```

Stattdessen eine saubere Trennung untersuchen:

```text
File
 ↓
Format Detection / Selection
 ↓
Parser
 ↓
Raw Representation
 ↓
Typed Config / Settings
 ↓
Validation
 ↓
Composition / Module
 ↓
Lifecycle
```

Dabei klären:

- Wo befindet sich File Loading?
    
- Wo befinden sich Parser?
    
- Wie werden Formate abstrahiert?
    
- Wie wird JSON vs. JSON5 vs. YAML gewählt?
    
- Wie werden Fehler gemeldet?
    
- Wie werden fehlende Werte behandelt?
    
- Wie funktionieren Defaults?
    
- Wie werden Versionen/Migrationen später möglich?
    
- Wie wird Schema-/Typvalidierung durchgeführt?
    

Keine unnötige „Universal Configuration Framework“-Abstraktion bauen.

---

# ⚙️ 7. Config Loading vs. Settings Loading

Untersuche, ob Config und Settings denselben Ladepfad benötigen.

Beispielsweise:

```text
Config
File
 ↓
Parse
 ↓
Typed Config
 ↓
Validate
 ↓
Apply
 ↓
Lifecycle
```

gegen:

```text
Settings
File
 ↓
Parse
 ↓
Typed Settings
 ↓
Validate
 ↓
Apply
 ↓
Runtime
```

Falls beide dieselbe Infrastruktur verwenden können, soll diese gemeinsam genutzt werden.

Falls ihre Semantik unterschiedlich ist, darf sie nicht durch eine künstliche gemeinsame Abstraktion verschleiert werden.

---

# 🧪 8. Tests als echter Bestandteil von TKE

Jetzt sollen Tests nicht mehr nur als nachträgliche Absicherung betrachtet werden.

TKE soll eine echte Testbasis erhalten.

Insbesondere für:

```text
Engine
GameInstance
Modules
Composition
Dependency Resolution
Lifecycle
Config
Settings
Window
Graphics
```

Tests sollen im IDE/Test-System des Projekts integriert werden.

---

## Lifecycle Tests

Mindestens testen:

```text
Build
Config
Register
Wire
Validate
Native Resources Ready
Activate
Runtime
Close
Dispose
```

Dabei insbesondere:

- korrekte Reihenfolge
    
- fehlende Dependencies
    
- zyklische Dependencies
    
- fehlerhafte Config
    
- Fehler während Activation
    
- Fehler während Native Resource Creation
    
- Cleanup nach teilweisem Aufbau
    
- Reverse Shutdown
    
- doppelte Close-/Dispose-Aufrufe
    

---

# 🧪 9. Multi-Instance Tests

Die neue Architektur muss explizit getestet werden:

```text
GameInstance A
GameInstance B
```

Tests:

- beide gleichzeitig
    
- A schließen
    
- B läuft weiter
    
- B schließen
    
- Engine weiter aktiv
    
- Engine Shutdown beendet beide
    

Zusätzlich:

```text
GameInstance A
├── Window A1
└── Window A2
```

und:

```text
GameInstance B
└── Window B1
```

Damit wird überprüft, dass die Architektur tatsächlich keine versteckte Single-Window-/Single-Game-Annahme mehr besitzt.

---

# 🪟 10. Window Modes über F11

Die Window-Architektur soll einen praktischen Runtime-Test erhalten.

Über:

```text
F11
```

soll zwischen Window-Modi gewechselt werden können.

Mindestens untersuchen/unterstützen:

```text
Fullscreen
Borderless Windowed
Windowed
```

sowie die vorhandene Unterscheidung zwischen:

```text
With Border
Without Border
```

Die genaue Modellierung der Modi soll anhand der bestehenden Window-API festgelegt werden.

Wichtig:

Der Wechsel darf nicht zu einem globalen Engine-Neustart führen.

Dabei insbesondere testen:

- Resize
    
- Focus
    
- Minimize
    
- Restore
    
- 0×0
    
- Fullscreen → Windowed
    
- Windowed → Fullscreen
    
- Borderless → Windowed
    
- mehrere Fenster
    

---

# 🧵 11. Multithreaded Runtime

Erst wenn Config, Settings und die Testgrundlage architektonisch geklärt sind, soll die tatsächliche Multithreading-Implementierung beginnen.

Die vorherige Threading-Phase definiert bereits die Grundlage:

```text
Engine Thread
Window Thread / Affinity
Game Thread
Render Thread
Worker Threads
```

sowie:

```text
Thread-Safe
Thread-Affine
Main-Thread-Only
Render-Thread-Only
```

Jetzt geht es erstmals um tatsächliche parallele Ausführung.

---

# 🧵 12. Multithreading schrittweise implementieren

Nicht sofort alles parallelisieren.

Eine mögliche Reihenfolge soll untersucht werden:

```text
1. Runtime Thread Model
        ↓
2. Game / Engine Execution Separation
        ↓
3. Worker Infrastructure
        ↓
4. Job / Work Scheduling
        ↓
5. Render Thread Boundary
        ↓
6. Cross-Thread Commands / Queues
        ↓
7. Parallel Systems
```

Dabei darf nicht einfach überall:

```csharp
Task.Run(...)
```

eingesetzt werden.

Die Thread-Architektur muss aus Ownership und Lifecycle entstehen.

---

# 🔒 13. Thread Safety und Config/Settings

Config und Settings müssen ebenfalls in die Threading-Architektur eingeordnet werden.

Besonders untersuchen:

```text
Config
    → typischerweise immutable / setup-oriented

Settings
    → möglicherweise runtime-mutierbar
```

Wenn Settings während Runtime verändert werden können, muss geklärt werden:

- Wer darf schreiben?
    
- Wer darf lesen?
    
- Sind sie immutable Snapshots?
    
- Brauchen sie Synchronisation?
    
- Werden Änderungen über Runtime Commands übertragen?
    
- Gibt es Settings Change Events?
    
- Welche Settings sind thread-affine?
    

Keine globale mutable Settings-Struktur einführen, nur weil sie bequem ist.

---

# 🧱 14. API-Grenzen

Die bisherigen TKE-Regeln bleiben bestehen.

Insbesondere:

```text
TKE.API
    = Public Contracts
    + immutable data-only boundary types
```

Keine Implementierungsdetails wie:

```text
JSON serializer
YAML parser
Vulkan configuration
Silk.NET settings internals
```

in die öffentliche Game-API leaken lassen.

---

# 🎯 15. Zielarchitektur

Nach Abschluss dieses Meilensteins soll ungefähr folgende konzeptionelle Struktur existieren:

```text
TKingEngine
│
├── Engine Configuration
├── Engine Settings
│
├── Composition
├── Dependency Resolution
├── Lifecycle
├── Runtime
└── Threading
     │
     └── GameInstance
          │
          ├── Game Configuration
          ├── Game Settings
          │
          └── Modules
               ├── Config
               ├── Settings
               └── Runtime
```

Die konkrete Ordner-/Namespace-Struktur darf davon abweichen.

Entscheidend ist die **semantische Trennung**, nicht das Erzwingen bestimmter Klassennamen.

---

# 🧪 16. Architekturtests

Zusätzlich zu normalen Unit-/Integrationstests sollen, wo sinnvoll, Architekturtests eingeführt werden.

Beispiele:

```text
API darf keine Backend-Typen referenzieren
Module dürfen keine unzulässigen Sibling-Internals verwenden
Window darf keine globale Singleton-Annahme besitzen
GameInstance darf nicht global singletonartig sein
Config darf keine Runtime-Abhängigkeiten benötigen
Settings dürfen nicht unkontrolliert globale mutable Zustände erzeugen
```

Die Tests sollen die Architektur langfristig schützen.

---

# 📚 17. Dokumentation

Nach der Implementierung müssen die neuen Regeln dokumentiert werden.

Mindestens:

```text
Config
Settings
Ownership
Scope
Module Config Lifecycle
File-based Configuration
Testing
Threading
Window Modes
```

Besonders wichtig:

> Die Dokumentation beschreibt den **tatsächlich implementierten Zustand**, nicht eine zukünftige Wunscharchitektur.

---

# 🚫 18. Was ausdrücklich nicht passieren soll

Keine:

- neue globale Singleton-Infrastruktur
    
- `ConfigManager` als Universal-God-Object
    
- `SettingsManager` als Universal-God-Object
    
- globaler Service Locator
    
- monolithischer Configuration Context
    
- künstliche Abstraktion nur für JSON/YAML
    
- komplette Engine-Neuimplementierung
    
- erneuter Bootstrapper-Umbau ohne konkreten Bedarf
    
- unnötiger Umbau bereits funktionierender Camera-/Window-/Graphics-Systeme
    
- Multithreading durch wahllose `Task.Run()`-Aufrufe
    
- API-Leaks von Backend-/Serializer-Typen
    

---

# 🏁 19. Abschlusskriterium

Dieser Meilenstein ist abgeschlossen, wenn TKE nicht nur modular aufgebaut ist, sondern auch **klar erklären kann, wie seine Konfiguration, Runtime-Einstellungen, Module, Tests und Threads zusammengehören**.

Insbesondere muss danach eindeutig beantwortbar sein:

```text
Was ist Config?

Was sind Settings?

Wer besitzt sie?

Wie lange leben sie?

Wann werden sie geladen?

Wann werden sie validiert?

Wann werden sie angewendet?

Was bedeutet ModuleConfig?

Was bedeutet ModuleSettings?

Was gehört zur Engine?

Was gehört zur GameInstance?

Was gehört zum Window?

Was ist Shared?

Wie werden JSON/JSON5/YAML geladen?

Wie werden Lifecycle-Fehler getestet?

Wie werden mehrere GameInstances getestet?

Wie werden Threads und Runtime-Grenzen umgesetzt?
```

Das Ziel ist nicht möglichst viel Infrastruktur.

Das Ziel ist:

> **Eine modulare TKE-Architektur, deren Ownership, Lifecycle, Configuration, Runtime und Threading klar definiert und durch Tests abgesichert sind.**

Erst wenn diese Punkte abgeschlossen sind, soll ein erneuter vollständiger TKE Architecture Review durchgeführt werden.

## Dokumentationen

Window -> Internal -> Public API

Module Build, die Funktion erklären, wegen vorzeitige Objekt erstellung ohne Wired Abhängigkeiten von anderen

---

