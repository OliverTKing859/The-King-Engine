# Plan – ## 🚀 TKE – Nächster Meilenstein

### Phase 1 — 🧱 Architektur-Grundlage vorbereiten

Ziel: Die Voraussetzungen schaffen, damit der spätere Umbau nicht auf der jetzigen Architektur aufsetzt.

- aktuelle Engine-/Module-Struktur überprüfen
    
- Verantwortlichkeiten von Engine, Module und GameInstance festlegen
    
- Global vs. GameInstance vs. Window vs. Shared definieren
    
- Lifecycle-Verantwortung neu festlegen
    
- Thread-Affinitäten berücksichtigen
    
- Abhängigkeiten der Module beschreibbar machen
    
- keine unnötigen Module mehr automatisch starten
    

**Ergebnis:** Ein klares Fundament für den folgenden Bootstrapper-Umbau.

---

### Phase 2 — 🪟 Window System Overhaul

Ziel: Window wird von einem **einzelnen globalen Fenster** zu einem echten Window-System.

- mehrere Fenster
    
- `WindowManager`
    
- einzelne `Window`-Instanzen
    
- Window-Handle/State/Extent/Focus/Minimize/Close
    
- Input ↔ Window
    
- Cursor ↔ Window
    
- Native Backend kapseln
    
- Window-Lifecycle
    
- Resize/Minimize sauber behandeln
    
- kein `window.Window` als Singleton mehr
    

**Ergebnis:** TKE kann mehrere unabhängige Fenster verwalten.

---

### Phase 3 — 🎮 GameInstance einführen

Ziel: Ein Engine-Prozess kann mehrere Games bzw. Game-Runtimes besitzen.

Konzeptionell:

```text
TKingEngine
 ├── GameInstance A
 │    ├── Window
 │    ├── Input
 │    ├── Camera
 │    ├── Renderer
 │    └── Game
 │
 └── GameInstance B
      ├── Window
      ├── Input
      ├── Camera
      ├── Renderer
      └── Game
```

Dabei klären:

- Was gehört zur Engine?
    
- Was gehört zur GameInstance?
    
- Was darf geteilt werden?
    
- Was muss isoliert sein?
    
- Wie wird eine GameInstance erstellt/beendet?
    
- Was passiert, wenn eine GameInstance ihr Fenster schließt?
    

**Ergebnis:** Mehrere Game-Runtimes sind architektonisch möglich.

---

### Phase 4 — 🧠 Dynamische Module / Game Composition

Das ist der Punkt, den du gerade sehr wichtig gemacht hast.

Die Engine soll **nicht mehr einfach alle Module starten**.

Stattdessen:

```text
Game
 ↓
benötigte Fähigkeiten / Systeme
 ↓
Composition
 ↓
Dependency Graph
 ↓
benötigte Module
 ↓
Lifecycle
```

Beispiel:

```text
Game
 ├── Renderer
 │    ├── Graphics
 │    ├── Mesh
 │    ├── Shader
 │    └── Texture
 │
 └── Input
```

→ `MaterialModule` wird **gar nicht erst erzeugt**.

Ein anderes Game:

```text
Game
 ├── World
 └── Time
```

→ kein Window  
→ kein Graphics  
→ kein Renderer  
→ kein Material

Dafür brauchen wir unter anderem:

- Module Requirements
    
- Module Dependencies
    
- Capabilities
    
- Module Scope
    
- Dependency Resolution
    
- Composition Builder
    
- Lifecycle nur für tatsächlich benötigte Module
    

**Ergebnis:** TKE startet exakt die Infrastruktur, die das jeweilige Game benötigt.

---

### Phase 5 — 🔄 Bootstrapper Overhaul

Erst **jetzt** macht der Bootstrapper-Umbau wirklich Sinn.

Der aktuelle Bootstrapper weiß noch:

> „Hole Window, Input, Time, Cursor, Camera, Assets, Mesh, Texture, Shader, Material, Renderer …“

Das soll verschwinden.

Der neue Bootstrapper soll eher sagen:

```text
Game
 ↓
Composition erstellen
 ↓
Dependencies auflösen
 ↓
Runtime/Instance aufbauen
 ↓
Lifecycle ausführen
 ↓
Game starten
```

Damit wird `EngineBootstrap` vom **manuellen Verkabeler** zum **Composition-/Lifecycle-Orchestrator**.

Außerdem:

- kein fest verdrahtetes `Get<...>()` für jedes Modul
    
- kein globales `Loaded` als Startsignal für alles
    
- keine Annahme eines einzigen Windows
    
- keine Annahme eines einzigen Games
    
- saubere Fehler bei fehlenden/zyklischen Dependencies
    

**Ergebnis:** Ein wesentlich kleinerer und intelligenterer Bootstrapper.

---

### Phase 6 — 🔁 Engine/Game Lifecycle Overhaul

Jetzt können wir den Lifecycle auf die neue Welt anpassen.

Nicht mehr:

```text
Engine startet
 ↓
ein Window Loaded
 ↓
alles aktivieren
```

sondern eher:

```text
Engine
 ↓
GameInstance erstellt
 ↓
Composition aufgebaut
 ↓
Module Build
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
 ↓
Close
 ↓
Dispose Instance
```

Dabei besonders:

- GameInstance Start/Stop
    
- Window Close ≠ Engine Shutdown
    
- mehrere Runtime Registries
    
- mehrere Loops bzw. Loop-Kontexte
    
- sauberer Reverse-Lifecycle
    
- Fehler-/Abbruchpfade
    

---

### Phase 7 — 🧵 MultiThread-Ready Runtime Foundation

**Noch nicht zwingend Multithreading implementieren.**

Hier machen wir TKE zunächst **threadingfähig im Design**.

Festlegen:

```text
Engine Thread
Window Thread / Affinity
Game Thread
Render Thread
Worker Threads
```

und für Systeme:

```text
Thread-Safe
Thread-Affine
Main-Thread-Only
Render-Thread-Only
```

Dazu:

- Thread Ownership
    
- sichere Übergaben
    
- Runtime Commands
    
- Job-/Worker-Grundlage
    
- keine versteckten Thread-Abhängigkeiten
    
- keine statischen globalen Zustände, die Parallelität verhindern
    

**Ergebnis:** Danach können wir Multithreading tatsächlich einbauen, ohne die gesamte Architektur erneut aufzureißen.

---

### Phase 8 — 🧹 Architekturbereinigung & Dokumentation

Ganz am Ende:

- alte APIs entfernen
    
- Singleton-Reste entfernen
    
- alte Bootstrapper-Pfade entfernen
    
- alte Window-Annahmen entfernen
    
- tote Module/Services entfernen
    
- Naming vereinheitlichen
    
- Ownership dokumentieren
    
- Lifecycle dokumentieren
    
- Dependency-System dokumentieren
    
- Threading-Regeln dokumentieren
    
- Architekturdiagramme aktualisieren
    

Und dann einmal:

> **TKE Architecture Review**

über das gesamte System.

---

# 🗺️ Die Reihenfolge

Damit hätten wir:

```text
PHASE 1
🧱 Architektur-Grundlage
        ↓
PHASE 2
🪟 Window System Overhaul
        ↓
PHASE 3
🎮 GameInstance
        ↓
PHASE 4
🧠 Dynamische Module / Composition
        ↓
PHASE 5
🔄 Bootstrapper Overhaul
        ↓
PHASE 6
🔁 Lifecycle Overhaul
        ↓
PHASE 7
🧵 MultiThread-Ready Foundation
        ↓
PHASE 8
🧹 Cleanup + Documentation
```

**Und ich finde die Reihenfolge wichtig:** Wir sollten den Bootstrapper **nicht sofort** umbauen. Erst müssen Window, GameInstance und die dynamische Module-Composition konzeptionell stehen. Sonst schreiben wir den Bootstrapper zweimal.

Danach machen wir wirklich **Phase 1 → OpenCode-Prompt**, arbeiten sie ab, gehen zu Phase 2 usw. So bekommt OpenCode immer **einen klar abgegrenzten Auftrag** und versucht nicht, TKE auf einmal komplett umzubauen.