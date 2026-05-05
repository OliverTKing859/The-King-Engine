# Todo / Bug / Optimierung Analyse Titel: **InputManager**

---

## 1. BUGS & Kritische Probleme

| Betroffene Klasse | Priorität   | Problem                                                              | Grund                                                                                 |
| ----------------- | ----------- | -------------------------------------------------------------------- | ------------------------------------------------------------------------------------- |
| InputManager      | 🟣 KRITISCH | ~~`IsActionReleased()` gibt immer `false` zurück~~                       | Funktion ist komplett nicht implementiert → Gameplay kann Release-Events nicht nutzen |
| InputManager      | 🟣 KRITISCH | ~~`IsActionHeld()` und `IsActionPressed()` identisch (`IsActive`)~~      | Semantik kaputt: Held/Pressed sind logisch unterschiedliche Zustände                  |
| InputManager      | 🔴 HOCH     | ~~`Registry.GetAction(name)` wird doppelt aufgerufen (Facade Methoden)~~ | unnötige doppelte Dictionary-Suche pro Query                                          |
| InputManager      | 🟡 MITTEL   | ~~`devices` kann leer bleiben ohne Guard in `TickPre()`~~                | führt zu stiller No-Input-Situation ohne Fehlerlog                                    |

---

## 2. 🟤 Performance Probleme / 🔵 Speicher Leaks

| Betroffene Klasse                         | Priorität  | Problem                                                         | Lösung                                                                         |
| ----------------------------------------- | ---------- | --------------------------------------------------------------- | ------------------------------------------------------------------------------ |
| InputRegistry (indirekt via InputManager) | 🟡 MITTEL  | wiederholte `GetAction()` Lookups im Facade Layer               | Action-Caching pro Frame oder Dictionary-Handle statt String Lookup            |
| InputManager                              | 🟡 MITTEL  | ~~LINQ in Registry.Process (indirekt kritisch für Frame Pipeline)~~ | vermeiden bzw. durch for-loop ersetzen (bereits erkannt im Registry Kommentar) |
| InputManager                              | 🟢 NIEDRIG | ~~`elapsedTime` float accumulation aus double delta~~               | optional auf double umstellen für Präzision bei langen Sessions                |
| InputManager                              | 🟢 NIEDRIG | ~~Geräte-Iteration ohne strukturelle Pooling-Optimierung~~          | minimaler Overhead pro Frame, aber aktuell akzeptabel                          |

---

## 3. TODOs

| Betroffene Klasse | Todo                                                       | Aufwand   |
| ----------------- | ---------------------------------------------------------- | --------- |
| InputManager      | Implementierung `IsActionReleased()`                       | 🟡 Mittel |
| InputManager      | Korrekte Trennung von `Pressed` vs `Held` States in Facade | 🟡 Mittel |
| InputManager      | Optional: Action-Result Cache pro Frame                    | 🔴 Groß   |
| InputManager      | Input Layer Consumption / UI vs Gameplay Routing           | 🔴 Groß   |
| InputManager      | Input Profil / Rebinding Integration                       | 🔴 Groß   |
| InputManager      | Hotplug Handling für Devices zur Laufzeit                  | 🟡 Mittel |

---

## 4. Optimierungsvorschläge

### 🔧 Architektur / DI Verbesserung

Aktuell erstellt `InputManager` intern:

* `InputState`
* `InputAnalyzer`
* `InputRegistry`

➡️ Das erzeugt **starke interne Kopplung**.

### Besser (manuelles DI, Engine-konform):

* `InputState` extern erzeugen
* `InputAnalyzer` extern erzeugen
* `InputRegistry` extern erzeugen

→ nur orchestrieren, nicht instanziieren

**Warum:**

* bessere Testbarkeit
* bessere Austauschbarkeit (z. B. Replay-System, Network-Input)
* klarere Engine-Layer Trennung

---

### 🔧 Event-basierte Entkopplung (wichtig für späteres UI-System)

Aktuell:

* Gameplay fragt aktiv ab (`IsActionPressed`)

Erweiterungsidee:

* `InputAction.Triggered` existiert bereits
* InputManager könnte **Event Relay Layer** werden:

Vorteil:

* UI / Gameplay Trennung
* kein Polling für UI nötig
* bessere Skalierbarkeit für Multiplayer / Replay

---

### 🔧 DI + Lifecycle Verbesserung

Aktuell Problem:

* `InputManager` kennt interne Konstruktion seiner Subsysteme

Besser:

* Konstruktor:

  * `InputState state`
  * `InputAnalyzer analyzer`
  * `InputRegistry registry`

→ Manager wird reine Orchestrierungsschicht

---

### 🔧 Performance Optimierung (kritischer Pfad)

* `Registry.GetAction(name)` sollte nicht pro Frame mehrfach aufgerufen werden
* Lösung:

  * optional `Dictionary<string, InputAction>` Cache im InputManager
  * oder `ActionHandle` (int ID statt string lookup)

---

### 🔧 Konsistenzproblem Facade

```csharp
IsActionPressed -> IsActive
IsActionHeld    -> IsActive
```

➡️ aktuell identisches Verhalten → muss getrennt werden durch:

* `InputAction.wasActive`
* `InputAction.IsActive`

oder exposed states:

* `WasActive`
* `IsActive`
* `JustPressed`
* `JustReleased`

---

## 5. Checkliste

### 🔴 Sofort

* [ ] `IsActionReleased()` implementieren (aktuell kaputt)
* [ ] Pressed/Held Logik sauber trennen (InputAction-State erweitern)
* [ ] Facade darf nicht nur `IsActive` zurückgeben

### 🟡 Später

* [ ] InputState/InputAnalyzer/InputRegistry via Constructor Injection
* [ ] Action Lookup optimieren (Cache oder ID-System)
* [ ] Device Hotplugging implementieren
* [ ] Input Consumption Layer (UI vs Gameplay)

### 🟢 Nice to have

* [ ] Input Replay System vorbereiten
* [ ] Input Profil Persistenz
* [ ] Event-only Mode (kein Polling für UI Systeme)
* [ ] Multi-context Input Layer (Gameplay/UI/Debug Stack)

---

| Version | Datum      | Kurze Beschreibung                      |
| ------- | ---------- | --------------------------------------- |
| 1.0     | 28-04-2026 | Analyse für `InputManager` hinzugefügt |
