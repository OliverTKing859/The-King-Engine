# 🎮 Input System

**Namespace:** `CyA.Source.Module.Input`
**Engine:** TKingEngine
**Status:** Functional · Draft v0.1

Das CyA Input System ist eine dreischichtige Abstraktion über TKingEngine.

👉 Game-Code greift niemals auf Hardware zu
👉 Game-Code arbeitet ausschließlich mit **Actions & Handles**
👉 Maps + Contexts definieren das Verhalten modular

---

## 🔁 Runtime Pipeline

```
🎹 Hardware
   ↓
🧩 Input Devices
   ↓
🗺️ Input Maps
   ↓
📦 Context Layer
   ↓
🎯 IInput Query Layer
```

👉 Nur aktive Contexts werden pro Frame ausgewertet
👉 Inaktive Maps werden vollständig übersprungen (Performance-Hotpath)

---

## 🧠 Interfaces

---

## 🎮 IInput

Primäre Query-Schnittstelle für Gameplay-Systeme.

📌 Wird über `IGameContext.Input` injiziert
📌 Immer bevorzugt: **Handle-basierte APIs**

### ⚡ Handle-basierte Methoden (empfohlen)

| Methode                         | Rückgabe | Bedeutung                     |
| ------------------------------- | -------- | ----------------------------- |
| `IsActionPressed(handle)`       | `bool`   | 🔹 1 Frame aktiv beim Trigger |
| `IsActionHeld(handle)`          | `bool`   | 🔹 Solange gehalten           |
| `IsActionReleased(handle)`      | `bool`   | 🔹 1 Frame beim Loslassen     |
| `IsActionDoublePressed(handle)` | `bool`   | 🔹 Double-Tap erkannt         |
| `IsActionLongPressed(handle)`   | `bool`   | 🔹 Hold über Threshold        |

---

### 🧪 String-basierte Methoden (nur Tooling)

⚠️ Nicht im Gameplay verwenden
⚠️ Nur Debug / Editor / Tools

`(mapName, actionName)` Overloads für alle Methoden vorhanden.

---

## 🏗️ IInputRegistry

Registrierungs-Schnittstelle (Bootstrap only)

📌 Nur in `IGame.Initialize` verwenden
📌 Nicht speichern oder weiterreichen

### 🧾 Methoden

| Methode                     | Beschreibung                                   |
| --------------------------- | ---------------------------------------------- |
| `CreateMap(name, priority)` | 🗺️ Erstellt oder gibt existierende Map zurück |
| `GetMap(name)`              | 🔎 Lookup einer bestehenden Map                |

---

### 🧩 Fluent API — InputActionMap

```csharp
var map = registry.CreateMap("Gameplay", 50);
```

#### 🎯 Action Registrierung

```csharp
map.Register("Jump", InputActionType.Pressed)
   .AddKey(KeyCode.Space)
   .AddGamepad(GamepadButton.A);
```

---

### 🎮 Bindings

* ⌨️ `AddKey(params KeyCode[])`
* 🖱️ `AddMouse(MouseButton)`
* 🎮 `AddGamepad(GamepadButton)`
* 🕹️ `AddAxis(GamepadAxis)`

---

## 🧭 IInputContextService

Verwaltet Input-Zustände auf Gameplay-Level.

👉 Gruppiert Maps zu “Game States”
👉 Umschalten aktiviert/deaktiviert mehrere Maps gleichzeitig

---

### ⚙️ Methoden

| Methode                         | Effekt                      |
| ------------------------------- | --------------------------- |
| `RegisterContext(handle, maps)` | 📦 Context + Maps verbinden |
| `EnableContext(handle)`         | 🟢 Aktivieren               |
| `DisableContext(handle)`        | 🔴 Deaktivieren             |

---

### 🧪 Beispiel

```csharp
inputContext.RegisterContext(InputContexts.Gameplay,  "Gameplay", "Camera");
inputContext.RegisterContext(InputContexts.Menu,      "Menu");

inputContext.EnableContext(InputContexts.Gameplay);

inputContext.DisableContext(InputContexts.Gameplay);
inputContext.EnableContext(InputContexts.Menu);
```

---

## 🎯 InputActionType

| Typ           | Verhalten             |
| ------------- | --------------------- |
| `Held`        | 🔁 dauerhaft aktiv    |
| `Pressed`     | ⚡ 1 Frame Trigger     |
| `Released`    | 🔻 1 Frame Release    |
| `LongPress`   | ⏳ nach Hold Threshold |
| `DoublePress` | ⚡⚡ Double Tap         |

---

## 🏷️ Handles (Game Layer API)

📌 Game-Code darf nur Handles kennen
📌 Kein String-Zugriff im Gameplay

```csharp
public static class GameplayHandles
{
    public const string Map = "Gameplay";

    public static readonly InputActionHandle Jump = new(Map, "Jump");
    public static readonly InputActionHandle Attack = new(Map, "Attack");
    public static readonly InputActionHandle Sprint = new(Map, "Sprint");
}
```

---

## 🧭 Context Handles

```csharp
public static class InputContexts
{
    public static readonly InputContextHandle Gameplay  = new("Gameplay");
    public static readonly InputContextHandle Menu      = new("Menu");
}
```

---

## 🚀 Quick Start

```csharp
public void Initialize(IGameContext context)
{
    input = context.Input;
    registry = context.InputRegistry;
    inputContext = context.InputContextService;

    var map = registry.CreateMap("Gameplay", 50);

    map.Register("Jump", InputActionType.Pressed)
       .AddKey(KeyCode.Space)
       .AddGamepad(GamepadButton.A);

    inputContext.RegisterContext(InputContexts.Gameplay, "Gameplay");
    inputContext.EnableContext(InputContexts.Gameplay);
}
```

---

## 🎮 Runtime Usage

```csharp
public void Update(float dt)
{
    if (input.IsActionPressed(GameplayHandles.Jump))
        Jump();

    if (input.IsActionHeld(GameplayHandles.MoveForward))
        Move(dt);
}
```

---

## 📐 Design Rules

* 🧵 Main Thread Only
* 🚫 Keine Hardwarezugriffe im Gameplay
* ⚡ Keine per-frame Allocations
* 🧠 Handle-first Design (keine Strings im Hot Path)
* 🔁 Contexts sind additive Systeme
* 🗺️ Maps sind deterministisch + priorisiert

---

## 💡 Design Note

Das Ziel dieses Systems ist nicht nur Funktionalität, sondern:

> 👉 **“Input soll sich wie ein Gameplay-System anfühlen, nicht wie Hardware.”**

---
