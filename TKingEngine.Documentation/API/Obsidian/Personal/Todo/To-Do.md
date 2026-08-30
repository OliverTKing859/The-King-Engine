# TKE.Graphics!!!

# CyA muss mehr Schutzgrade bekommen gegenüber die Engine.

# Window Overhaul

## WindowDevice

### GraphicsBackend Mapping

Im Konstruktor:

```
switch(graphicsSettings)
```

Dadurch kennt das Windowing:

- OpenGL
- Vulkan

Eigentlich müsste Windowing gar nichts über Graphics APIs wissen.

Das wäre schöner als Factory.

Zum Beispiel

```
IGraphicsAPIBuilder
```

↓

```
WindowDevice
```

↓

```
GraphicsAPI
```

Dann wäre Windowing vollständig unabhängig vom Rendering.

**Nicht notwendig.**

Aber architektonisch sauberer.

## Dokumentationen

Window -> Internal -> Public API

Module Build, die Funktion erklären, wegen vorzeitige Objekt erstellung ohne Wired Abhängigkeiten von anderen

---

