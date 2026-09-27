## 💡 1. `IGameInstance`

Die Mehrfach-Game-Frage ist wichtig genug, dass wir sie jetzt schon dokumentieren.

Nicht:

```
Engine
 └── ein globales Game
```

sondern langfristig:

```
Engine
│
├── GameInstance A
│     ├── Game
│     └── GameContext
│
├── GameInstance B
│     ├── Game
│     └── GameContext
│
└── GameInstance C
      ├── Game
      └── GameContext
```

Daraus könnte später entstehen:

```
IGameInstance
```

mit beispielsweise:

```
IGameInstance
├── IGame
├── IGameContext
├── Lifecycle
└── Instance State
```

Der entscheidende Gedanke:

> **`IGame` beschreibt das Spiel. `IGameInstance` beschreibt eine laufende Instanz dieses Spiels.**

Damit wäre beispielsweise theoretisch möglich:

```
CyAGame
 ├── Instance 1
 ├── Instance 2
 └── Instance 3
```

ohne dass wir `IGame` mit Instanzverwaltung überladen.

### Noch nicht festlegen

Wir sollten aktuell **nicht** entscheiden, ob:

```
IGameInstance.Game
```

existiert oder ob `IGameInstance` selbst der Kontextträger wird.

Das ist eine spätere Architekturentscheidung.