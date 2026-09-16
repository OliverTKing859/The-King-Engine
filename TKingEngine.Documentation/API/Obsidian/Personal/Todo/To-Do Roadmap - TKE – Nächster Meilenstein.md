# 🗺️ TKE Configuration & Settings – Phasenplan

### Phase 1 — 🧭 Grundlagen & Architektur

- Config und Settings endgültig definieren
- TKE-Regel festlegen:
    - **Config** = nicht mehr veränderbare Aufbau-/Zusammensetzungsparameter
    - **Settings** = während der Laufzeit veränderbare Eigenschaften
- Engine Config / Game Config / später Mod Config
- Runtime State klar von Settings trennen
- `EngineConfig` als zentrale God-Klasse ablösen
- Verantwortlichkeiten zwischen TKE, Game, Infrastructure und Mod festlegen

---

### Phase 2 — 📁 Configuration-Struktur

Die grundlegende Dateistruktur einführen:

```
CyA/
└── Config/
    ├── Engine.toml
    ├── Game.toml
    │
    └── Settings/
        ├── Engine.toml
        └── Game.toml
```

Dabei klären:

- Woher kommt der Config-Pfad?
- Wer besitzt die Dateien?
- Wie werden mehrere Dateien registriert?
- Wie werden Engine und Game unterschieden?
- Wie werden fehlende Dateien behandelt?

---

### Phase 3 — 🏗️ TKE.Infrastructure.Configuration

Grundlage der Configuration-Infrastruktur:

```
TKE.Infrastructure
└── Configuration
```

- ConfigLoader
- Datei-/Quellenzugriff
- Parser-Anbindung
- interne Repräsentation
- mehrere Dateien laden
- keine `ConfigManager`-God-Class
- keine Configuration-Module

---

### Phase 4 — 📜 TOML

TOML als **offizielles TKE-Standardformat** integrieren.

- TOML-Library unter `TKE.Infrastructure`
- TOML lesen
- TOML schreiben
- Parser vollständig hinter Infrastructure kapseln
- `TKE.API` bleibt frei von TOML-Abhängigkeiten

Architektur gleichzeitig offen halten für:

```
TOML  ← Standard
JSON
JSON5
YAML
```

Die anderen Formate müssen aber noch nicht sofort implementiert werden.

---

### Phase 5 — 🚀 Config-Lifecycle

Configuration korrekt in den bestehenden TKE-Lifecycle integrieren:

```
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
Activate
  ↓
Runtime
```

Dabei:

- TKE initiiert das Laden
- Engine Config wird für Engine-Systeme bereitgestellt
- Game Config wird für das Game bereitgestellt
- Module übernehmen ihre Config in `Config()`
- tatsächliche Objekte entstehen weiterhin erst in `Wire()`
- Config wird nicht mit Runtime State vermischt

---

### Phase 6 — 🎮 Engine Config

Die bisherigen Engine-Konfigurationen migrieren:

- Window
- Graphics
- Input
- Cursor
- Renderer
- weitere Engine-Systeme

Dabei:

```
Engine.toml
    ↓
TKE
    ↓
zuständiges System/Modul
```

und anschließend die alte zentrale `EngineConfig` entfernen.

---

### Phase 7 — 🌍 Game Config

Game-spezifische Konfiguration einführen.

Beispielsweise:

```
[world]
chunk_distance = 16
```

Wichtig:

- TKE kennt nicht die Bedeutung von `chunk_distance`
- CyA definiert diese Config
- TKE initiiert lediglich Laden und Bereitstellung
- Game-Code übernimmt seine Config selbst

Damit bleibt die Engine generisch.

---

### Phase 8 — ⚙️ Settings-System

Jetzt separat die Settings aufbauen:

```
Config/
└── Settings/
    ├── Engine.toml
    └── Game.toml
```

- Engine Settings
- Game Settings
- runtime-veränderbare Werte
- Settings-Objekte für laufende Systeme
- Config liefert keine laufenden Settings mehr vor
- Runtime-Systeme arbeiten mit ihren Settings

Beispiele:

```
Window
├── Width
├── Height
├── Fullscreen
└── Borderless

Camera
├── InvertX
└── InvertY
```

---

### Phase 9 — 💾 Settings speichern

Settings müssen nicht nur gelesen, sondern auch geschrieben werden können.

```
Settings.toml
      ↓
    Laden
      ↓
laufendes System
      ↓
Änderung
      ↓
Settings
      ↓
    Speichern
      ↓
Settings.toml
```

Dabei:

- explizites Speichern
- Defaults
- fehlende Werte
- ungültige Werte
- sauberes Schreiben der TOML-Dateien

---

### Phase 10 — 🔄 Settings Hot Reload

Dateiänderungen während der Laufzeit erkennen.

Beispiel:

```
fullscreen = false
```

wird extern geändert zu:

```
fullscreen = true
```

Dann:

```
File Change
    ↓
Settings Reload
    ↓
Änderung erkennen
    ↓
Window Settings
    ↓
Window Backend
    ↓
Fullscreen
```

Nur Settings, die tatsächlich runtime-veränderbar sind, werden automatisch angewendet.

---

### Phase 11 — 🪟 Window Modes

Auf Basis des Settings-Systems:

- Windowed
- Borderless Windowed
- Fullscreen
- F11
- Width / Height
- Runtime-Wechsel
- Hot Reload
- Backend-spezifische Umsetzung

Damit bekommt das Window-System endlich eine saubere Trennung zwischen:

```
Window Config
    ↓
Wie wird das Window-System aufgebaut?

Window Settings
    ↓
Wie soll das laufende Window aktuell aussehen?
```

---

### Phase 12 — 🧩 Mod Configuration

Erweiterung für Mods:

```
Mods/
└── BetterTrees/
    ├── mod.toml
    └── Config/
        └── Settings.toml
```

TKE:

```
Mod Discovery
    ↓
Config Discovery
    ↓
Config Loading
    ↓
Mod Config()
    ↓
Mod Register/Wire/...
```

Mods lesen ihre Dateien nicht eigenständig.

TKE initiiert auch hier den Prozess.

---

### Phase 13 — 🧪 Tests

Configuration und Settings umfassend testen:

- TOML lesen
- TOML schreiben
- mehrere Dateien
- fehlende Dateien
- ungültige Werte
- Defaults
- Engine Config
- Game Config
- Engine Settings
- Game Settings
- Settings speichern
- Hot Reload
- Window Mode Wechsel
- Mod Config

---

### Phase 14 — 🧹 Bereinigung & Migration

Nachdem das neue System funktioniert:

- alte Config-Klassen entfernen
- alte Constructor-Injections entfernen
- alte Settings-Hierarchien entfernen
- ungenutzte APIs entfernen
- Namespaces bereinigen
- Dokumentation aktualisieren
- TKE.API auf Leaks prüfen
- Infrastructure-Grenzen überprüfen