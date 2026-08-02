---
Datum: 30.07.2026
Siehe auch:
  - "[[InputActions]]"
  - "[[InputAnalyzer]]"
  - "[[InputContext]]"
  - "[[InputFacade]]"
  - "[[InputManager]]"
  - "[[InputRegistry]]"
  - "[[InputState]]"
  - "[[InputSubsystem]]"
Tags:
  - Documentation
  - Module
  - Input
---

# ⚙️ Input-Bindings System (`InputBinding`, `KeyCodeBinding`, `MouseButtonBinding`, `GamepadButtonBinding`, `GamepadAxisBinding`)

Das Binding-System stellt die hardwareunabhängige Abstraktionsschicht für Eingaben innerhalb des Input-Moduls der TKingEngine dar. Es übersetzt physische Hardware-Signale (Tastatur, Maus, Gamepad) über den `InputAnalyzer` in universelle, spiellogische Aktionen.

---

## 🏗️ Architektur

### ❓ Wo befindet sich diese Klasse?

* **Engine Layer**: `Modules`
    
* **Namespace**: 
    
    * **Schnittstelle**: (Nicht vorhanden, Verweise auf Enums/Tokens in `TKingEngine.Abstractions.*`)
        
    * **Implementierung**: `TKingEngine.Modules.Input.Bindings`
        

### ❓ Warum existiert diese Klasse?

Das System existiert, um Hardware-Eingaben vom eigentlichen Gameplay-Code zu entkoppeln. Es ermöglicht hardwareunabhängige Auswertungen von Aktionen (z. B. Drücken, Halten, Achsenausschlag) sowie Laufzeit-Remapping und Serialisierung/Persistenz von Eingabekonfigurationen. Zudem verhindert die Kategorisierung über `BindingKind` unnötige polymorphe Auswertungen in performancerelevanten Hot-Loops.

### ❓ Welche Beziehungen hat die Klasse zu anderen Klassen?

* **Verträge / Schnittstellen / Basisklassen**:
    
    * `InputBinding` – *Abstrakte Basisklasse aller Eingabe-Bindings.*
        
    * `KeyCodeBinding` ==> `InputBinding` – *Konkrete Klasse für Tastatur-Bindings.*
        
    * `MouseButtonBinding` ==> `InputBinding` – *Konkrete Klasse für Maus-Button-Bindings.*
        
    * `GamepadButtonBinding` ==> `InputBinding` – *Konkrete Klasse für Gamepad-Button-Bindings.*
        
    * `GamepadAxisBinding` ==> `InputBinding` – *Konkrete Klasse für Gamepad-Achsen-Bindings.*
        
* **Abhängigkeiten / Assoziationen**:
    
    * `InputAnalyzer` – *Wird in allen Evaluierungsmethoden als Parameter übergeben, um Rohdaten und Device-Zustände abzufragen.*
        
    * `InputToken` – *Wird von `KeyCodeBinding`, `MouseButtonBinding` und `GamepadButtonBinding` intern als gepuffertes Device-Token verwendet.*
        
    * `BindingKind` – *Enum zur funktionalen Klassifizierung (`Button` vs. `Axis`).*
        
    * `KeyCode`, `MouseButton`, `GamepadButton`, `GamepadAxis` – *Hardwarespezifische Enums zur Spezifikation des Haupt-Inputs und der Modifikatoren.*
        
* **Klasseneigenschaften**:
    
    * `InputBinding`: `abstract`
        
    * `KeyCodeBinding`: `sealed`
        
    * `MouseButtonBinding`: `sealed`
        
    * `GamepadButtonBinding`: `sealed`
        
    * `GamepadAxisBinding`: `sealed`
        

### ❓ Warum wurde diese Architektur entschieden?

Es wurde eine abstrakte Basisklasse mit konkreten, als `sealed` deklarierten Spezialisierungen gewählt, um die Vererbungshierarchie flach zu halten und JIT-Inlining sowie Optimierungen zu begünstigen. 

* **Gründe für das Design:**
    
    * **Performance-Optimierung:** Das primäre `InputToken` wird im Konstruktor erzeugt und wiederverwendet. Modifier-Token werden derzeit während der Auswertung erzeugt.
        
    * **Klassifizierung:** Über `BindingKind` kann die Engine Verzweigungen direkt steuern, ohne aufwendige RTTI- oder Polymorphie-Kaskaden nutzen zu müssen.
        
    * **Vermeidung von Mehrfach-Allokation:** Beim Fehlschlagen von Modifikatoren im Konstruktor wird direkt `Array.Empty<T>()` zugewiesen.
        

### ❓ Fehlerverhalten?

Alle Auswertungsmethoden setzen einen gültigen `InputAnalyzer` voraus. Wird `null` übergeben, löst der erste Zugriff auf den Analyzer eine `NullReferenceException` aus.

---

## ⚙️ Funktionsmechanismus

### ❓ Wie funktioniert die Klasse?

* **`InputBinding`**: Definiert die abstrakte Schnittstelle für digitale Abfragen (`IsHeld`, `IsPressed`, `IsReleased`), zeitbasierte Auswertungen (`GetHoldTime`, `IsLongPressed`, `IsDoublePressed`), analoge Werte (`GetAxis`, Standard-Rückgabe `0f`) sowie die Serialisierung (`Serialize`).
    
* **`KeyCodeBinding` / `MouseButtonBinding` / `GamepadButtonBinding`**: Erstellen im Konstruktor ein `InputToken` für den Hauptschlüssel bzw. -button. Bei der Auswertung prüfen sie, ob das Haupt-Token die Bedingung erfüllt UND ob alle in `Modifiers` hinterlegten zusätzlichen Buttons/Keys via `analyzer.IsDown(...)` gedrückt sind.
    
* **`GamepadAxisBinding`**: Reicht digitale und zeitbasierte Abfragen als inaktiv/0 zurück und leitet die Methode `GetAxis` direkt an `analyzer.GetAxis(Axis, Deadzone)` weiter.
    

### ❓ Welche Prozesse führt sie aus?

1. **Konstruktion**: Erzeugung und Caching des primären `InputToken`. Modifier-Arrays werden gegen `null` abgesichert.
    
2. **Eingabe-Auswertung (Digital)**: Kombinatorische Abfrage des Haupt-Tokens und Schleifendurchlauf über alle Modifikatoren.
    
3. **Eingabe-Auswertung (Analog)**: Abfrage von kontinuierlichen Werten unter Einbeziehung des konfigurierten Deadzone-Schwellenwerts.
    
4. **Serialisierung**: Generierung eines standardisierten Zeichenfolgen-Formats (z. B. `Key:65|Mods:16,17` oder `Axis:0|Deadzone:0.2`).
    
* **Was darf sie nicht tätigen?**: Bindings dürfen keine eigenen Hardware-Zustände speichern oder verwalten. Sie sind reine Auswertungs- und Konfigurations-Repräsentationen sowie die Bereitstellung einer serialisierbaren Repräsentation der Binding-Konfiguration..
    
* **Macht sie für eine andere Klasse Aufgaben oder für sich?**: Sie berechnen Bedingungen für den Aufrufer/das Input-System basierend auf den vom `InputAnalyzer` gelieferten Daten.
    

### ❓ Welche Verantwortungen besitzt die Klasse?

* **Verantwortlich für**:
    
    * Definition der Auswertungslogik für spezifische Eingabetypen und Modifikationskombinationen.
        
    * Entkopplung von physischer Taste/Achse und logischer Auswertung.
        
    * Umwandlung des eigenen Zustands in ein textiles Format für Serialisierung und Rebinding.
        
* **Ausdrücklich nicht verantwortlich für**:
    
    * Erfassung, Aktualisierung oder Verwaltung von rohen Hardware-Zuständen (Verantwortung des `InputAnalyzer`).
        
    * Speichern der Historie von Frame-Zuständen.
        

### ❓ Welche IO-Daten (Input & Output) fließen durch?

* **Input**:
    
    * `InputAnalyzer analyzer` (bei allen Evaluierungsmethoden).
        
    * `KeyCode`, `MouseButton`, `GamepadButton`, `GamepadAxis` sowie `double deadzone` (bei Instanziierung).
        
* **Output**:
    
    * `bool` (bei digitalen/zeitlichen Statusprüfungen).
        
    * `double` (bei `GetHoldTime`).
        
    * `float` (bei `GetAxis`).
        
    * `string` (bei `Serialize`).
        
* **Datenfluss**: Der `InputAnalyzer` liefert Rohdaten. Das Binding verrechnet den Haupt-Input mit den Modifiern und gibt das Ergebnis als primitives Datenformat zurück.
    

---

## ⚠️ Verhalten

### ❓ Welches Thread-Verhalten besteht?

* **Nicht explizit thread-sicher**.
    
* Bindings sind im Wesentlichen zustandslos bezüglich der Frame-Zustände (welche im übergebenen `InputAnalyzer` liegen), halten jedoch Referenzdaten wie Modifier-Arrays. Werden diese während einer Auswertung verändert, ist das Verhalten undefiniert.
    

### ❓ Hat es besondere Performance Regeln?

* Das primäre `InputToken` wird einmalig im Konstruktor erzeugt. Bei Modifiern entstehen derzeit weiterhin temporäre `InputToken`-Objekte während der Auswertung.
    
* `GamepadAxisBinding` vermeidet Schleifen und prüft Achsen direkt.
    
* Bei der Serialisierung wird `StringBuilder` verwendet, sofern Modifikatoren vorhanden sind.
    

### ❓ Gibt es bestimmte Vorraussetzungen?

* Für die Auswertung muss eine funktionstüchtige und valide Instanz des `InputAnalyzer` übergeben werden.
    

### ❓ Welche Garantien bzw. Invarianten gelten?

* **Invariante**: Ein Digital-Binding (`KeyCodeBinding`, `MouseButtonBinding`, `GamepadButtonBinding`) hat immer den `Kind`-Wert `BindingKind.Button`.
    
* **Invariante**: Ein Achsen-Binding (`GamepadAxisBinding`) hat immer den `Kind`-Wert `BindingKind.Axis`.
    
* **Garantie**: `Modifiers` ist niemals `null` (wird im Konstruktor auf `Array.Empty<T>()` zurückgefallen).
    

---

## 🩷 Cycle (Nicht relevant)

Nicht relevant. Die Klassen nehmen an keinen Orchestrator- oder Lifecycle-Phasen teil.

---

## 🐍 Pipeline (Nicht relevant)

Nicht relevant.

---

## 📂 Verweise

### ❓ Wie sieht die Verbindung der Klasse zu anderen Daten/Komponenten aus?

```mermaid
graph TD
    InputBinding ==> KeyCodeBinding
    InputBinding ==> MouseButtonBinding
    InputBinding ==> GamepadButtonBinding
    InputBinding ==> GamepadAxisBinding

    KeyCodeBinding .-> BindingKind
    MouseButtonBinding .-> BindingKind
    GamepadButtonBinding .-> BindingKind
    GamepadAxisBinding .-> BindingKind

    KeyCodeBinding --> InputAnalyzer
    MouseButtonBinding --> InputAnalyzer
    GamepadButtonBinding --> InputAnalyzer
    GamepadAxisBinding --> InputAnalyzer

    KeyCodeBinding --> InputToken
    MouseButtonBinding --> InputToken
    GamepadButtonBinding --> InputToken
```

* **Klassen**:
    
    * `InputBinding`
        
    * `KeyCodeBinding`
        
    * `MouseButtonBinding`
        
    * `GamepadButtonBinding`
        
    * `GamepadAxisBinding`
        
    * `InputAnalyzer`
        
    * `InputToken`
        
* **Enums**:
    
    * `BindingKind`
        
    * `KeyCode`
        
    * `MouseButton`
        
    * `GamepadButton`
        
    * `GamepadAxis`
        
    * `InputDeviceType`
        

---
