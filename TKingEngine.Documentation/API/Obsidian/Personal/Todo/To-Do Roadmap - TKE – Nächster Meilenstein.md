# Plan – ## 🚀 TKE – Nächster Meilenstein

Genau. Und ich würde das **nicht einfach als Teil von Phase 8 hineinquetschen**. Nach dem Test der bisherigen Phasen würde ich daraus einen eigenen Architekturblock machen:

1. **Config Architecture**
    
2. **Settings Architecture**
    
3. **MultiThreaded Runtime**
    
4. **Module Config Lifecycle**
    
5. **File-based Configuration** (`JSON`, `JSON5`, `YAML`, …)
    
6. **Engine vs. Game Ownership**
    
7. **Config/Settings Loading → Validation → Application**
    

Der entscheidende Punkt ist: Wir müssen zuerst **semantisch klären, was Config und Settings überhaupt bedeuten**. Sonst bauen wir am Ende nur mehrere Klassen mit unterschiedlichen Namen, die dasselbe tun.

Ich würde beispielsweise diese Fragen untersuchen lassen:

```text
Config
    = Wie wird etwas aufgebaut / initialisiert?

Settings
    = Wie soll sich eine bereits laufende Runtime verhalten?
```

Aber auch das ist zunächst **eine Hypothese**, keine feststehende TKE-Regel.

Besonders spannend wird dabei dein bisheriger Lifecycle:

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

Denn dann können Module endlich eine echte Bedeutung für `Config` bekommen:

```text
Module
 ├── Config
 │    └── Aufbau / Initialisierung
 │
 ├── Settings
 │    └── Runtime-Verhalten
 │
 └── Runtime
```

Und darüber:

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
           ├── WindowConfig / Settings
           ├── GraphicsConfig / Settings
           ├── InputConfig / Settings
           └── ...
```

Dabei müssen wir aber **nicht voraussetzen**, dass genau diese Struktur richtig ist. Gerade die Frage _„Besitzt die Engine Config/Settings oder die GameInstance?“_ sollte eine der zentralen Architekturentscheidungen werden.

Und dann kommt die Datei-Ebene:

```text
config.json
config.json5
config.yaml
settings.json
settings.json5
settings.yaml
```

aber sauber getrennt von:

```text
File Format
    ↓
Parser
    ↓
Raw Configuration
    ↓
Typed Config / Settings
    ↓
Validation
    ↓
Module Configuration
    ↓
Lifecycle
```

Damit wäre auch geklärt, **wo JSON/YAML überhaupt hingehört**. Der Window- oder Graphics-Module-Code sollte beispielsweise nicht plötzlich selbst `JsonSerializer.Deserialize(...)` machen.

Ich würde deshalb nach deinem Test **eine neue Phase bzw. mehrere Phasen daraus machen**, statt sofort Code zu schreiben. Besonders die `ModuleConfig`-Bedeutung würde ich sehr gründlich festlegen, weil sie direkt mit deinem Lifecycle zusammenhängt.

Was ich mir noch aufgeschrieben habe ist, dass man mit F11 Taste die Window Modi ändern kann. Fullscreen, Borderless Windowed,With Border Windowed,  Window.

Tests in CyA bzw TKE einbauen im IDE. Für besseres Debuggen, gerade bei Lifecycle Fehler, kann es enorm helfen.