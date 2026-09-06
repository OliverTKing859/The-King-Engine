# Ticket

- **Name:** Unified Action Input Bindings
    
- **Datum:** 06.09.2026
    
- **Typ:** Normal Ticket
    

---

# Data

- **Thema:** Input System – Actions, InputActionType und digitale/analoge Bindings
    
- **Größe:** Mittel
    
- **Priorität:** Hoch
    

---

# Info

## Kontext

Das aktuelle Input-System von TKE unterstützt verschiedene Inputquellen wie Keyboard, Mouse und Gamepad.

Actions werden aktuell über `InputActionType` registriert. Dabei existieren unter anderem semantische Typen wie `Held`, `Pressed` und `Released`. Zusätzlich existiert aktuell `Axis` als eigener `InputActionType`.

Das führt zu einer Einschränkung bei Actions, die mehrere unterschiedliche Inputquellen gleichzeitig unterstützen sollen.

Ein typisches Beispiel ist eine Bewegungs-Action:

```csharp
input.Register.Action("Gameplay", "MoveForward", InputActionType.Held)
    .AddKey(KeyCode.LeftControl, KeyCode.LeftShift, KeyCode.W)
    .AddGamepad(GamepadButton.DPadUp)
    .AddAxis(GamepadAxis.LeftStickY);
```

Das gewünschte Verhalten ist, dass `MoveForward` **eine einzige logische Action** darstellt.

Diese Action soll sowohl durch digitale Eingaben wie `W` oder `DPadUp` als auch durch eine analoge Eingabe wie `LeftStickY` ausgelöst werden können.

Derzeit kann eine Action mit demselben Context und Namen nicht einfach erneut mit einem anderen `InputActionType` registriert werden.

Beispielsweise führt eine zusätzliche Registrierung wie:

```csharp
input.Register.Action("Gameplay", "MoveForward", InputActionType.Axis)
    .AddAxis(GamepadAxis.LeftStickY);
```

zu Konflikten bzw. Warnungen, da `MoveForward` bereits existiert.

Das gewünschte Ergebnis ist **nicht**, dieselbe logische Action mehrfach registrieren zu müssen.

---

## Aufgabe

Untersuche die bestehende Input-Architektur von TKE und erweitere sie so, dass **eine einzelne InputAction mehrere unterschiedliche Inputquellen und Binding-Typen besitzen kann**.

Eine Action soll dabei weiterhin einen kontrollierbaren `InputActionType` besitzen können.

Beispiel:

```csharp
input.Register.Action("Gameplay", "MoveForward", InputActionType.Held)
    .AddKey(KeyCode.LeftControl, KeyCode.LeftShift, KeyCode.W)
    .AddGamepad(GamepadButton.DPadUp)
    .AddAxis(GamepadAxis.LeftStickY);
```

Diese Registrierung soll eine einzige Action `Gameplay/MoveForward` erzeugen.

Die Action soll dabei digitale und analoge Eingaben gleichzeitig verarbeiten können.

### Wichtig

`Axis` soll nicht einfach deshalb zwingend ein eigener `InputActionType` sein, weil eine Binding-Quelle einen analogen Wert liefert.

Ein Gamepad-Stick ist zunächst eine **Inputquelle**, die einen kontinuierlichen Wert liefern kann.

`InputActionType` beschreibt dagegen die **Semantik bzw. Auswertung der Action**.

Daher soll geprüft werden, ob und wie die bestehende Architektur so angepasst werden kann, dass beispielsweise:

- `Held` weiterhin eine gültige Action-Semantik darstellt.
    
- `Pressed` weiterhin eine gültige Action-Semantik darstellt.
    
- `Released` weiterhin eine gültige Action-Semantik darstellt.
    
- analoge Werte trotzdem von Bindings geliefert werden können.
    
- digitale und analoge Bindings innerhalb derselben Action kombiniert werden können.
    
- eine Action nicht mehrfach registriert werden muss, nur weil sie unterschiedliche Inputquellen besitzt.
    

Die genaue technische Umsetzung soll anhand der bestehenden Architektur entschieden werden.

**Keine unnötige neue Architektur einführen, wenn die bestehende Architektur sinnvoll erweitert werden kann.**

---

## Beispiel für das gewünschte Gameplay-Verhalten

Folgende Registrierung sollte möglich sein:

```csharp
input.Register.Action("Gameplay", "MoveForward", InputActionType.Held)
    .AddKey(KeyCode.LeftControl, KeyCode.LeftShift, KeyCode.W)
    .AddGamepad(GamepadButton.DPadUp)
    .AddAxis(GamepadAxis.LeftStickY);

input.Register.Action("Gameplay", "MoveBackward", InputActionType.Held)
    .AddKey(KeyCode.S)
    .AddGamepad(GamepadButton.DPadDown)
    .AddAxis(GamepadAxis.LeftStickY);

input.Register.Action("Gameplay", "MoveLeft", InputActionType.Held)
    .AddKey(KeyCode.A)
    .AddGamepad(GamepadButton.DPadLeft)
    .AddAxis(GamepadAxis.LeftStickX);

input.Register.Action("Gameplay", "MoveRight", InputActionType.Held)
    .AddKey(KeyCode.D)
    .AddGamepad(GamepadButton.DPadRight)
    .AddAxis(GamepadAxis.LeftStickX);
```

Dabei muss berücksichtigt werden, dass analoge Achsen einen Wertebereich besitzen und nicht lediglich `true` oder `false` liefern.

Beispielsweise kann ein Stick abhängig von seiner Position unterschiedliche Stärken liefern.

Das System soll diese Information nicht unnötig verlieren.

Gleichzeitig darf die bestehende Action-Semantik (`Held`, `Pressed`, `Released` usw.) nicht durch die Einführung analoger Bindings unbrauchbar werden.

---

## Anforderungen

1. Eine Action darf nur einmal anhand ihres eindeutigen Context-/Namens-Schlüssels existieren.
    
2. Eine bestehende Action muss mehrere Bindings besitzen können.
    
3. Diese Bindings dürfen unterschiedliche Inputquellen bzw. Inputarten repräsentieren.
    
4. Digitale und analoge Bindings müssen innerhalb derselben Action kombinierbar sein.
    
5. `InputActionType` muss weiterhin ermöglichen, dass das Gameplay bestimmt, wie eine Action ausgewertet wird.
    
6. Analoge Eingabewerte dürfen nicht unnötig auf einen booleschen Zustand reduziert werden.
    
7. Die bestehende API und Architektur sollen möglichst kompatibel bleiben.
    
8. Bestehende Keyboard-, Mouse- und Gamepad-Actions müssen weiterhin funktionieren.
    
9. Bestehende `Pressed`, `Released` und `Held`-Semantik darf nicht unbeabsichtigt verändert werden.
    
10. Die Lösung soll sich in die bestehende TKE-Architektur einfügen und keine unnötigen Sonderfälle für Gamepads erzeugen.
    
11. Vorhandene Warnungen bzw. Konflikte bei der mehrfachen Registrierung derselben Action sollen durch eine saubere Modellierung gelöst werden und nicht durch das bloße Unterdrücken der Warnungen.
    

---

# Goal

Die Input-Action-Abstraktion soll so erweitert werden, dass eine **logische Action mehrere digitale und analoge Bindings gleichzeitig besitzen kann**, während ihre gewünschte `InputActionType` weiterhin vom Gameplay kontrolliert werden kann.

Das folgende Muster soll dadurch eine gültige und sauber unterstützte Konfiguration darstellen:

```csharp
input.Register.Action("Gameplay", "MoveForward", InputActionType.Held)
    .AddKey(KeyCode.LeftControl, KeyCode.LeftShift, KeyCode.W)
    .AddGamepad(GamepadButton.DPadUp)
    .AddAxis(GamepadAxis.LeftStickY);
```

Eine erneute Registrierung von `MoveForward` ausschließlich zur Verwendung eines analogen Inputs soll nicht erforderlich sein.

Die finale Lösung soll architektonisch sauber, konsistent mit dem bestehenden TKE-Input-System und ausreichend generalisiert sein, sodass das Konzept nicht nur für Movement, sondern auch für zukünftige Actions verwendet werden kann.

---

# Addition

- **Zusatz Informationen:**
    

Die konkrete Implementierung ist bewusst offen.

Untersuche vor der Änderung insbesondere:

- `InputActionType`
    
- `InputAction`
    
- Action-Registry bzw. Action-Registration
    
- Binding-System
    
- Binding-Evaluation
    
- digitale Inputquellen
    
- analoge Inputquellen
    
- Gamepad-Achsen
    
- bestehende Action-Abfragen
    
- bestehende Tests
    
- Stellen, an denen Actions anhand von Context und Namen identifiziert werden
    

Entscheide anschließend selbst, welche Teile der Architektur angepasst werden müssen.

Wichtig ist insbesondere die Trennung zwischen:

**Inputquelle / Binding**

und

**Semantik / Auswertung der logischen Action.**

Eine Tastaturtaste, ein Gamepad-Button und eine Gamepad-Achse sind unterschiedliche Inputquellen. Sie sollen aber dieselbe logische Gameplay-Action speisen können.

Die Lösung soll außerdem berücksichtigen, wie analoge Werte bei einer Action mit `Held`, `Pressed` oder `Released` sinnvoll interpretiert werden können.

Dabei sollen keine Annahmen ausschließlich anhand dieses Tickets getroffen werden. Die bestehende Implementierung und ihre bisherigen Designentscheidungen sind maßgeblich.

Nach der Implementierung sollen passende Tests ergänzt oder angepasst werden, insbesondere für:

- mehrere Bindings innerhalb einer Action
    
- digitale + analoge Bindings
    
- `Held`
    
- `Pressed`
    
- `Released`
    
- analoge Werte
    
- Mehrfachregistrierung derselben Action
    
- bestehende Regressionen
    

Die Implementierung soll sich am bestehenden TKE-Stil und den vorhandenen Architekturprinzipien orientieren.