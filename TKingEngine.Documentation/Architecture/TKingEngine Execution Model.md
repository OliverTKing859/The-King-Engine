# TKingEngine – Ausführungsmodell (Execute Model)

## Zweck

Das Ausführungsmodell definiert die verbindliche Reihenfolge,
in der die Engine und das Spiel ausgeführt werden.

Es beschreibt:

* Initialisierung der Engine
* Modul-Lifecycle
* Frame-Verarbeitung
* Fixed-Timestep-Simulation
* Aktivierungsregeln
* zukünftige Erweiterungspunkte

---

# 1. Engine Bootstrap

```mermaid
graph TD

    START[🚀 Engine Start]

    BUILD[🔨 Build]
    CONFIG[📝 CONFIG]
    WIRE[🔌 Wire]
    VALIDATE[✅ Validate]

    WINDOW[🪟 Fenster erstellen]
    LOADED[📢 Window Loaded Event]

    ACTIVATE[⚡ Activate]

    GAMEINIT[🎮 Game Initialize]

    LOOP[🔄 Engine Loop]

    START --> BUILD
    BUILD --> CONFIG
    CONFIG --> WIRE
    WIRE --> VALIDATE

    VALIDATE --SERVICES--> WINDOW
    WINDOW --> LOADED

    LOADED --> ACTIVATE
    ACTIVATE --> GAMEINIT

    GAMEINIT --> LOOP

    style START fill:#0f172a,stroke:#38bdf8,color:#ffffff
    style BUILD fill:#92400e,stroke:#f59e0b,color:#ffffff
    style CONFIG fill:#166534,stroke:#86efac,color:#ffffff
    style WIRE fill:#1d4ed8,stroke:#60a5fa,color:#ffffff
    style VALIDATE fill:#166534,stroke:#4ade80,color:#ffffff
    style WINDOW fill:#4c1d95,stroke:#c084fc,color:#ffffff
    style LOADED fill:#6d28d9,stroke:#d8b4fe,color:#ffffff
    style ACTIVATE fill:#b91c1c,stroke:#fca5a5,color:#ffffff
    style GAMEINIT fill:#14532d,stroke:#86efac,color:#ffffff
    style LOOP fill:#0f766e,stroke:#5eead4,color:#ffffff
```

---

# 2. Runtime-Frame

Jeder Frame folgt exakt derselben Reihenfolge.

```mermaid
graph TD

    FRAMESTART[🎬 Frame Start]

    TIME[⏱ Time BeginFrame]

    PRE[📦 Pre Tick]

    FIXED[⚙️ Fixed Update Schleife]

    UPDATE[🎮 Game Update]

    POST[📦 Post Tick]

    FRAMEEND[🏁 Frame End]

    FRAMESTART --> TIME
    TIME --> PRE
    PRE --> FIXED
    FIXED --> UPDATE
    UPDATE --> POST
    POST --> FRAMEEND

    style FRAMESTART fill:#0f172a,stroke:#38bdf8,color:#ffffff
    style TIME fill:#1e3a8a,stroke:#60a5fa,color:#ffffff
    style PRE fill:#6b21a8,stroke:#d8b4fe,color:#ffffff
    style FIXED fill:#166534,stroke:#4ade80,color:#ffffff
    style UPDATE fill:#b45309,stroke:#facc15,color:#ffffff
    style POST fill:#6b21a8,stroke:#d8b4fe,color:#ffffff
    style FRAMEEND fill:#7f1d1d,stroke:#fca5a5,color:#ffffff
```

---

# 3. Fixed-Update-Modell

Deterministische Simulationsebene.

```mermaid
graph TD

    ACC[⏳ Fixed Time Accumulator]

    CHECK{Noch Fixed Ticks?}

    FIXED[⚙️ Game.FixedUpdate]

    LIFECYCLE[🔄 Runtime Lifecycle Tick]

    EXIT[➡️ Weiter mit Update]

    ACC --> CHECK

    CHECK -->|Ja| FIXED
    FIXED --> LIFECYCLE
    LIFECYCLE --> CHECK

    CHECK -->|Nein| EXIT

    style ACC fill:#0f172a,stroke:#38bdf8,color:#ffffff
    style CHECK fill:#7c2d12,stroke:#fb923c,color:#ffffff
    style FIXED fill:#166534,stroke:#4ade80,color:#ffffff
    style LIFECYCLE fill:#14532d,stroke:#86efac,color:#ffffff
    style EXIT fill:#1e40af,stroke:#93c5fd,color:#ffffff
```

---

# 4. Aktivierungsmodell

Die Engine wird erst vollständig aktiviert,
wenn das Fenster tatsächlich existiert.

```mermaid
graph TD

    ENGINE[Engine gestartet]

    WINDOW[Fenster erstellt]

    EVENT[Window Loaded]

    GPU[GPU-Systeme erlauben]

    RUNTIME[Runtime Start]

    ENGINE --> WINDOW
    WINDOW --> EVENT
    EVENT --> GPU
    GPU --> RUNTIME

    style ENGINE fill:#0f172a,stroke:#38bdf8,color:#ffffff
    style WINDOW fill:#4c1d95,stroke:#c084fc,color:#ffffff
    style EVENT fill:#6d28d9,stroke:#d8b4fe,color:#ffffff
    style GPU fill:#991b1b,stroke:#fca5a5,color:#ffffff
    style RUNTIME fill:#166534,stroke:#4ade80,color:#ffffff
```

---

# 5. Ausführungsregeln

### Lifecycle

| Phase    | Aufgabe                  |
| -------- | ------------------------ |
| Build    | Objekte erzeugen         |
| Wire     | Abhängigkeiten verbinden |
| Validate | Konfiguration prüfen     |
| Activate | Runtime starten          |
| Runtime  | Engine läuft             |
| Dispose  | Ressourcen freigeben     |

---

### Spiel

| Methode       | Regel              |
| ------------- | ------------------ |
| Initialize()  | Genau einmal       |
| Update()      | Einmal pro Frame   |
| FixedUpdate() | 0..n mal pro Frame |
| Dispose()     | Genau einmal       |

---

### Threading

Aktuelle Regel:

```text
Engine Thread
│
├─ Core
├─ Modules
├─ Game
└─ Runtime
```

Zukünftig möglich:

```text
Engine Thread
│
├─ Core
├─ Modules
└─ Game

Render Thread
Upload Thread
Terrain Thread
IO Thread
```

---

# 6. Erweiterungspunkte

Geplante spätere Erweiterungen:

* Render Phase
* Frame Graph
* GPU Command Submission
* Job System
* Asset Pipeline
* Hot Reload
* Netzwerk-Simulation
* Server Tick Authority

---

# 7. Mentales Modell

```mermaid
graph TD

    ENGINE[⚙️ Engine]

    LOOP[🔄 Loop]

    GAME[🎮 Game]

    EXEC[📜 Execute Model]

    ENGINE --> LOOP
    LOOP --> GAME

    EXEC --> ENGINE
    EXEC --> LOOP
    EXEC --> GAME

    style ENGINE fill:#1e40af,stroke:#93c5fd,color:#ffffff
    style LOOP fill:#166534,stroke:#4ade80,color:#ffffff
    style GAME fill:#92400e,stroke:#facc15,color:#ffffff
    style EXEC fill:#7c2d12,stroke:#fb923c,color:#ffffff
```

## Merksatz

```text
Engine  = Scheduler
Loop    = Zeitgeber
Game    = Simulation
Execute Model = Gesetz der Ausführungsreihenfolge
```