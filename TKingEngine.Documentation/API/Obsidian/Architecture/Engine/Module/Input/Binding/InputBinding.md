---
Datum: 30.07.2026
Aktualisiert: 10.08.2026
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

Neben direkten Zustandsabfragen unterstützt das Binding-System auch **zeitbasierte Eingabeauswertungen** wie `GetHoldTime`, `IsLongPressed` und `IsDoublePressed`.

Modifier innerhalb eines Bindings werden dabei ausschließlich als **gehaltene Zusatzbedingungen** ausgewertet. Der primäre Input bleibt der eigentliche Trigger für zeitbasierte Aktionen. Dadurch kann beispielsweise `Ctrl + Shift + S` als Double- oder Long-Press von `S` interpretiert werden, während `Ctrl` und `Shift` lediglich gehalten werden müssen.

---

## 🏗️ Architektur

### ❓ Wo befindet sich diese Klasse?

* **Engine Layer**: `Modules`
    
* **Namespace**: 
    
    * **Schnittstelle**: Nicht vorhanden, Verweise auf Enums/Tokens in `TKingEngine.Abstractions.*`
        
    * **Implementierung**: `TKingEngine.Modules.Input.Bindings`
        

### ❓ Warum existiert diese Klasse?

Das System existiert, um Hardware-Eingaben vom eigentlichen Gameplay-Code zu entkoppeln. Es ermöglicht hardwareunabhängige Auswertungen von Aktionen, zeitlichen Eingabezuständen, Achsenausschlägen sowie Laufzeit-Remapping und Serialisierung/Persistenz von Eingabekonfigurationen.

Die Bindings beschreiben dabei die gewünschte Eingabekonfiguration, während der `InputAnalyzer` die tatsächlichen Zustände und zeitlichen Informationen bereitstellt.

### ❓ Welche Beziehungen hat die Klasse zu anderen Klassen?

* **Verträge / Schnittstellen / Basisklassen**:
    
    * `InputBinding` – *Abstrakte Basisklasse aller Eingabe-Bindings.*
        
    * `KeyCodeBinding` ==> `InputBinding` – *Konkrete Klasse für Tastatur-Bindings.*
        
    * `MouseButtonBinding` ==> `InputBinding` – *Konkrete Klasse für Maus-Button-Bindings.*
        
    * `GamepadButtonBinding` ==> `InputBinding` – *Konkrete Klasse für Gamepad-Button-Bindings.*
        
    * `GamepadAxisBinding` ==> `InputBinding` – *Konkrete Klasse für Gamepad-Achsen-Bindings.*
        
* **Abhängigkeiten / Assoziationen**:
    
    * `InputAnalyzer` – *Wird in allen Evaluierungsmethoden als Parameter übergeben, um Geräte-, Zustands- und Zeitinformationen abzufragen.*
        
    * `InputToken` – *Wird von `KeyCodeBinding`, `MouseButtonBinding` und `GamepadButtonBinding` intern als Device-Token verwendet.*
        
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
        
    * **Zentrale Zustandsanalyse:** Hardware- und Zeitlogik verbleibt im `InputAnalyzer` bzw. den spezialisierten Device-Analyzern. Bindings speichern keine eigenen Frame-Zustände.
        
    * **Modifier-Trennung:** Modifier werden als gehaltene Zusatzbedingungen behandelt, während der primäre Input den eigentlichen Trigger für `Pressed`, `LongPressed` und `DoublePressed` bildet.
        
    * **Klassifizierung:** Über `BindingKind` kann die Engine Verzweigungen direkt steuern, ohne aufwendige RTTI- oder Polymorphie-Kaskaden nutzen zu müssen.
        
    * **Vermeidung von Mehrfach-Allokation:** Beim Fehlschlagen von Modifikatoren im Konstruktor wird direkt `Array.Empty<T>()` zugewiesen.
        

### ❓ Fehlerverhalten?

Alle Auswertungsmethoden setzen einen gültigen `InputAnalyzer` voraus. Wird `null` übergeben, löst der erste Zugriff auf den Analyzer eine `NullReferenceException` aus.

Im Binding-System selbst findet keine separate Fehlerbehandlung für Zustands- oder Zeitabfragen statt. Die Auswertung wird an den `InputAnalyzer` delegiert.

---

## ⚙️ Funktionsmechanismus

### ❓ Wie funktioniert die Klasse?

* `**InputBinding**`: Definiert die abstrakte Schnittstelle für digitale Abfragen (`IsHeld`, `IsPressed`, `IsReleased`), zeitbasierte Auswertungen (`GetHoldTime`, `IsLongPressed`, `IsDoublePressed`), analoge Werte (`GetAxis`, Standard-Rückgabe `0f`) sowie die Serialisierung (`Serialize`).
    
* `**KeyCodeBinding**` / `**MouseButtonBinding**` / `**GamepadButtonBinding**`: Erstellen ein `InputToken` für den primären Schlüssel bzw. Button.
    
* Bei einer digitalen Auswertung wird zunächst der primäre Input anhand des jeweiligen Zustands geprüft. Zusätzlich müssen alle in `Modifiers` hinterlegten Inputs über `analyzer.IsDown(...)` gehalten werden.
    
* Bei `GetHoldTime` wird die zeitliche Information des primären Inputs über den `InputAnalyzer` abgefragt.
    
* Bei `IsLongPressed` wird der primäre Input auf Überschreitung des Long-Press-Schwellwerts geprüft. Modifier müssen lediglich gehalten werden.
    
* Bei `IsDoublePressed` muss der primäre Input einen Double-Press auslösen. Modifier müssen ebenfalls lediglich gehalten werden.
    
* `**GamepadAxisBinding**`: Reicht digitale und zeitbasierte Abfragen als inaktiv bzw. `0d` zurück und leitet `GetAxis` direkt an `analyzer.GetAxis(Axis, Deadzone)` weiter.
    

Die zeitliche Analyse wird nicht vom Binding selbst durchgeführt. Der Binding-Ausdruck beschreibt lediglich, **welcher Input als Trigger und welche Inputs als gehaltene Zusatzbedingungen gelten**.

### ❓ Welche Prozesse führt sie aus?

1. **Konstruktion**: Erzeugung und Caching des primären `InputToken`. Modifier-Arrays werden gegen `null` abgesichert.
    
2. **Eingabe-Auswertung (Digital)**: Prüfung des primären Inputs und anschließende Prüfung aller Modifier auf `IsDown`.
    
3. **Zeit-Auswertung**: Weiterleitung von `GetHoldTime`, `IsLongPressed` und `IsDoublePressed` des primären Inputs an den `InputAnalyzer`.
    
4. **Modifier-Auswertung**: Modifier werden unabhängig von ihrer eigenen zeitlichen Historie ausschließlich als gehaltene Bedingungen berücksichtigt.
    
5. **Eingabe-Auswertung (Analog)**: Abfrage von kontinuierlichen Werten unter Einbeziehung des konfigurierten Deadzone-Schwellenwerts.
    
6. **Serialisierung**: Generierung eines standardisierten Zeichenfolgen-Formats für die Binding-Konfiguration.
    
* **Was darf sie nicht tätigen?**: Bindings dürfen keine eigenen Hardware-Zustände, Frame-Historien oder zeitlichen Eingabezustände speichern oder verwalten.
    
* **Macht sie für eine andere Klasse Aufgaben oder für sich?**: Sie berechnen die für das Binding definierte Eingabebedingung auf Grundlage der vom `InputAnalyzer` bereitgestellten Zustands- und Zeitinformationen.

### ❓ Welche Verantwortungen besitzt die Klasse?

* **Verantwortlich für**:
    
    * Definition der Auswertungslogik für spezifische Eingabetypen und Modifikationskombinationen.
        
    * Festlegung des primären Inputs als Trigger.
        
    * Festlegung von Modifiern als gehaltene Zusatzbedingungen.
        
    * Entkopplung von physischer Taste/Achse und logischer Auswertung.
        
    * Umwandlung des eigenen Zustands in ein textuelles Format für Serialisierung und Rebinding.
        
* **Ausdrücklich nicht verantwortlich für**:
    
    * Erfassung, Aktualisierung oder Verwaltung von rohen Hardware-Zuständen (Verantwortung des `InputAnalyzer`).
        
    * Speichern der Historie von Frame-Zuständen.
        
    * Berechnung von Hold-Dauer, Long-Press- oder Double-Press-Zuständen.
        
    * Eigenständige Verwaltung der zeitlichen Eingabehistorie.
        

### ❓ Welche IO-Daten (Input & Output) fließen durch?

* **Input**:
    
    * `InputAnalyzer analyzer` (bei allen Evaluierungsmethoden).
        
    * `KeyCode`, `MouseButton`, `GamepadButton`, `GamepadAxis` sowie `double deadzone` (bei Instanziierung).
        
    * Optionale Modifier für digitale Bindings.
        
* **Output**:
    
    * `bool` bei digitalen und zeitlichen Statusprüfungen.
        
    * `double` bei `GetHoldTime`.
        
    * `double` bei `GetAxis`.
        
    * `string` bei `Serialize`.
        
* **Datenfluss**: Der `InputAnalyzer` stellt den aktuellen Zustands- und Zeitkontext bereit. Das Binding kombiniert den primären Trigger mit den gehaltenen Modifiern und gibt das Ergebnis als primitives Datenformat zurück.
    

---

## ⚠️ Verhalten

### ❓ Welches Thread-Verhalten besteht?

* **Nicht explizit thread-sicher**.
    
* Bindings sind im Wesentlichen zustandslos bezüglich der Frame- und Zeitinformationen. Diese befinden sich im `InputAnalyzer` bzw. den spezialisierten Device-Analyzern.
    
* Werden die Referenzdaten eines Bindings während einer Auswertung verändert, ist das Verhalten undefiniert.
    

### ❓ Hat es besondere Performance Regeln?

* Das primäre `InputToken` wird einmalig im Konstruktor erzeugt.
    
* Modifier werden weiterhin als zusätzliche Token bzw. Eingaben während der Auswertung berücksichtigt.
    
* Die zeitliche Analyse erzeugt keine eigene Historie innerhalb des Bindings.
    
* `GamepadAxisBinding` vermeidet Schleifen und prüft Achsen direkt.
    
* Bei der Serialisierung wird `StringBuilder` verwendet, sofern Modifikatoren vorhanden sind.
    

### ❓ Gibt es bestimmte Vorraussetzungen?

* Für die Auswertung muss eine funktionstüchtige und valide Instanz des `InputAnalyzer` übergeben werden.
    
* Für zeitbasierte Bindings muss der jeweilige Device-Analyzer zuvor im aktuellen Update-Zyklus aktualisiert worden sein.
    
* Modifier müssen für eine erfolgreiche Binding-Auswertung aktuell gehalten werden.
    

### ❓ Welche Garantien bzw. Invarianten gelten?

* **Invariante**: Ein Digital-Binding (`KeyCodeBinding`, `MouseButtonBinding`, `GamepadButtonBinding`) hat immer den `Kind`-Wert `BindingKind.Button`.
    
* **Invariante**: Ein Achsen-Binding (`GamepadAxisBinding`) hat immer den `Kind`-Wert `BindingKind.Axis`.
    
* **Garantie**: `Modifiers` ist niemals `null` und fällt bei fehlenden Modifikatoren auf `Array.Empty<T>()` zurück.
    
* **Garantie**: Zeitbasierte Abfragen beziehen sich auf den primären Input des Bindings.
    
* **Garantie**: Modifier beeinflussen zeitbasierte Abfragen nur durch ihren gehaltenen Zustand. Sie müssen nicht selbst lang oder doppelt gedrückt werden.
    
* **Abhängigkeit**: Für eine erfolgreiche zeitbasierte Binding-Auswertung müssen die definierten Modifier gehalten werden und der primäre Trigger die jeweilige Bedingung erfüllen.
    

---

## 🩷 Cycle (Nicht relevant)

Nicht relevant.

Die Bindings besitzen keinen eigenen Orchestrator- oder Lifecycle-Cycle. Die für die Auswertung benötigten Zustands- und Zeitinformationen werden vom `InputAnalyzer` innerhalb des Input-Update-Zyklus bereitgestellt.

---

## 🐍 Pipeline (Nicht relevant)

Nicht relevant.

Die Bindings besitzen keine eigene unabhängige Verarbeitungspipeline. Der relevante Datenfluss erfolgt über den `InputAnalyzer` zu den jeweiligen Device-Analyzern.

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
    GamepadButtonBinding --> InputToke
    
    InputAnalyzer --> KeyboardAnalyzer
    InputAnalyzer --> MouseAnalyzer
    InputAnalyzer --> GamepadAnalyzer
    
    KeyboardAnalyzer --> InputState
    MouseAnalyzer --> InputState
    GamepadAnalyzer --> InputState
```

* **Klassen**:
    
    * `InputBinding`
        
    * `KeyCodeBinding`
        
    * `MouseButtonBinding`
        
    * `GamepadButtonBinding`
        
    * `GamepadAxisBinding`
        
    * `InputAnalyzer`
        
    * `KeyboardAnalyzer`
        
    * `MouseAnalyzer`
        
    * `GamepadAnalyzer`
        
    * `InputState`
        
    * `InputToken`
        
* **Enums**:
    
    * `BindingKind`
        
    * `KeyCode`
        
    * `MouseButton`
        
    * `GamepadButton`
        
    * `GamepadAxis`
        
    * `InputDeviceType`
        

---
