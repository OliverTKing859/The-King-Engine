# 🎮 Input Device Subsystem Dokumentation

---

## 🧩 Subsystem Class Overview

* `IInputDevice` — Abstraktionsvertrag für alle Eingabegeräte
* `InputDevice` — Abstrakte Basisklasse (Lifecycle + Sink-Bindung)
* `KeyboardDevice` — Silk.NET Keyboard Implementierung ⌨️
* `MouseDevice` — Silk.NET Mouse Implementierung 🖱️
* `GamepadDevice` — Silk.NET Gamepad Implementierung 🎮
* `SilkNetInputFactory` — Factory zur Geräteerzeugung
* `InputDeviceConfig` — Konfigurations-DTO für aktivierte Geräte

---

## 📌 Zusammenfassung

Das Input Device Subsystem bildet die Brücke zwischen der nativen Silk.NET Hardware-Eingabe und der Engine-Abstraktionsschicht (`IInputSink`).

Es isoliert plattformspezifische Eingabelogik vollständig von der Engine-Logik und sorgt dafür, dass alle Eingaben in ein einheitliches, engine-internes Format übersetzt werden.

Die `SilkNetInputFactory` erstellt ausschließlich die in der Konfiguration aktivierten Geräte und hält damit die Engine-Initialisierung deterministisch und kontrolliert.

---

## ⚙️ Verantwortlichkeiten

* Lebenszyklusverwaltung der Geräte (`Initialize`, `RegisterEvents`, `UnregisterEvents`, `Dispose`)
* Weiterleitung von Hardware-Events an `IInputSink`
* Mausbewegung inkl. Delta-Berechnung und Spike-Suppression nach Moduswechseln 🖱️
* Verarbeitung analoger Eingaben (Sticks, Trigger) mit Dead-Zone-Filterung 🎯
* Digitale Trigger-Auswertung über `TriggerThreshold`
* Sichere Sink-Bindung (`TryRegister` / `TryUnregister`)
* Selektive Geräteerstellung über `InputDeviceConfig`

---

## 🚫 Nicht-Verantwortlichkeiten

* Keine Interpretation von Input-Semantik (→ `InputState`, `InputAnalyzer`)
* Kein Input Mapping oder Rebinding-System
* Kein Besitz von `IInputSink`
* Keine Hot-Plug / Runtime-Geräteverwaltung
* Kein Input Buffering oder Frame-Accumulation
* Keine Gameplay-Logik

---

## 📥 Inputs / Outputs

---

### 📥 Inputs

* `IInputContext` — Silk.NET Hardwarezugriff
* `InputDeviceConfig` — Aktivierungsflags für Geräte
* `ILogger` — Logging & Debug-Ausgabe
* Hardware-Events:

  * Tastatur ⌨️ (Key Down / Up)
  * Maus 🖱️ (Move / Click / Scroll)
  * Gamepad 🎮 (Buttons / Axis / Trigger)
* `IInputSink` — Zielsystem für alle Eingaben

---

### 📤 Outputs

* `OnKeyDown / OnKeyUp`
* `OnMouseMove` (inkl. Delta)
* `OnMouseButtonDown / Up`
* `OnScroll`
* `OnGamepadButtonDown / Up`
* `OnGamepadAxis`
* `IReadOnlyList<IInputDevice>` (Factory Output)

---

## 🔄 Pipeline

---

### 🚀 Startup (pro Device)

1. `SilkNetInputFactory.Create` liest `InputDeviceConfig`
2. Aktivierte Geräte werden instanziiert 🧱
3. `Initialize()` → Hardwarevalidierung + Logging
4. `RegisterEvents()` → Sink-Bindung + Callback-Registrierung

---

### 🎯 Runtime (pro Frame)

1. Silk.NET feuert Hardware-Events
2. Events werden direkt an `IInputSink` weitergeleitet
3. `Poll()` für polling-basierte Geräte (Gamepad analog)
4. Analogwerte werden mit vorherigem Zustand verglichen
5. Nur Änderungen werden weitergeleitet (Optimierung ⚡)
6. Trigger werden:

   * analog verarbeitet
   * optional als digital über `TriggerThreshold` interpretiert

---

### 🧹 Shutdown

1. `UnregisterEvents()` → Entfernen aller Callbacks
2. Sink-Referenzen werden freigegeben
3. `Dispose()` → finaler Cleanup + Logging

---

### 📌 Pipeline Hinweise

* Keyboard ⌨️ & Mouse 🖱️ → rein event-driven
* Gamepad 🎮 → hybrid (Events + Polling)
* Maus-Deltas werden nach Cursor-Moduswechsel einmalig unterdrückt ⚠️

---

## 📦 Dependencies

| Dependency        | Zweck               |
| ----------------- | ------------------- |
| Silk.NET.Input    | Hardwarezugriff 🎮  |
| IInputSink        | Engine Input Target |
| ILogger           | Logging             |
| KeyConverter      | Key Mapping ⌨️      |
| MouseConverter    | Mouse Mapping 🖱️   |
| GamepadConverter  | Gamepad Mapping 🎮  |
| InputDeviceConfig | Feature Flags       |

---

## 📝 Hinweise

---

### 🛡️ Registrierungsschutz

`TryRegister` / `TryUnregister` verhindern doppelte Eventbindung.
Ohne diesen Schutz würden Eingaben doppelt im System landen.

---

### 🎯 Analog-Filterung

* Dead-Zone: `0.001f`
* Verhindert Drift bei ruhenden Sticks
* Fest definiert (keine Runtime-Konfiguration)

---

### 🎮 Trigger-Verhalten

* Standard-Schwelle: `0.5f`
* Kann im Bootstrap angepasst werden
* Kombiniert analog + digital Interpretation

---

### 🖱️ Maus-Schutzmechanismus

Nach Cursor-Moduswechsel wird ein Frame Delta ignoriert (`skipNextDelta`), um Sprünge zu verhindern.

---

### 🔌 Hot-Plug

Nicht unterstützt.
Geräte werden nur beim Factory-Build erkannt.

---

### 🧵 Threading

* Alle Events laufen auf dem **Main Thread**
* Keine Thread-Synchronisation erforderlich

---

## 🧭 Ergebnis der Überarbeitung

Diese Version verbessert:

* 🔍 Scanbarkeit der Struktur
* 🧠 mentale Modellbildung
* 📖 Lesefluss für große Doku-Blöcke
* 🎯 visuelle Orientierung ohne Overload
* ⚙️ technische Präzision bleibt erhalten

---
