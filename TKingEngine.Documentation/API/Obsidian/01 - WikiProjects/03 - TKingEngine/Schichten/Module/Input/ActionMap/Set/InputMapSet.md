---
Datum: 12.08.2026
Aktualisiert: 29.08.2026
Siehe auch:
  - "[[InputActionMap]]"
  - "[[InputSetMapManager]]"
Tags:
  - Documentation
  - Module
  - Input
  - ActionMap
---

# 🧠 InputMapSet & IInputMapSet

Die Klasse `InputMapSet` und die zugehörige Schnittstelle `IInputMapSet` repräsentieren ein unveränderliches (immutables) Regelwerk bzw. einen Eingabekontext ("Context Whitelist") innerhalb des Input-Systems der Engine. Sie bündeln die Namen mehrerer erlaubter `IInputActionMap`-Instanzen unter einem eindeutigen Bezeichner, ohne selbst Laufzeit- oder Aktivierungszustände zu verwalten.

---

## 🏗️ Architektur

### ❓ Wo befindet sich diese Klasse?

* **Engine Layer**: `Modules.Input`
    
* **Namespace**: `TKingEngine.Modules.Input.Map.Set`
    
* **Verwendete Abstraktionen**:
    
    * `IInputMapSet` (Schnittstelle für den Eingabekontext)
        
    * `IInputMapSetManager` (Zugehörige Verwaltungsinstanz zur Laufzeit)
        

### ❓ Warum existiert diese Klasse?

`InputMapSet` existiert, um die statische Definition erlaubter `InputActionMap`-Namen von deren dynamischer Aktivierung zur Laufzeit zu entkoppeln. Sie dient als reines Konfigurationsobjekt (Data Holder), das festlegt, welche Eingabekarten in einem bestimmten Spiel- oder UI-Zustand (z. B. "Gameplay", "InGameMenu", "VehicleControl") zeitgleich ausgewertet werden dürfen.

### ❓ Welche Beziehungen hat die Klasse zu anderen Klassen?

* **Klassenabhängigkeiten**:
    
    * Speichert ein internes `string[]`-Array zur Vermeidung externer Seiteneffekte.
        
    * Implementiert die Schnittstelle `IInputMapSet`.
        
* **Verträge / Schnittstellen**:
    
    * `IInputMapSet` – *Interner Vertrag für den schreibgeschützten Zugriff auf Name und erlaubte Map-Namen des Kontexts.*
        
* **Klasseneigenschaften**:
    
    * `sealed` (Kann nicht vererbt werden).
        
    * `internal` (Nur innerhalb des Moduls/Assemblies sichtbar).
        

#### **Schnittstellen-Dokumentationen**

##### `IInputMapSet`
Definiert Eigenschaften für den eindeutigen Bezeichner (`Name`) und die schreibgeschützte Liste der erlaubten Map-Bezeichner (`MapNames`).

### ❓ Warum wurde diese Architektur entschieden?

Die Architektur setzt konsequent auf **Unveränderlichkeit (Immutability)** und das Prinzip der **Trennung von Anliegen (Separation of Concerns)**:

* **Gründe für das Design:**
    
    * **Defensive Kopie:** Die im Konstruktor übergebene `IEnumerable<string>` wird mittels `.ToArray()` sofort in ein privates Array kopiert. Dadurch wird garantiert, dass spätere Modifikationen an der ursprünglichen Auflistung von außen keine Auswirkungen auf den Zustand der Klasse haben.
        
    * **State-Free Design:** Die Klasse enthält keinerlei Modifikatoren oder Methoden für den Aktivierungsstatus (`IsActive`). Dies verhindert inkonsistente Zustände und überlässt die Steuerung vollständig dem zentralen `IInputMapSetManager`.
        
    * **Thread-Sicherheit durch Immutability:** Da der Objektzustand nach der Konstruktion nicht mehr geändert werden kann, ist ein gefahrloser, nebenläufiger Lesezugriff garantiert.
        

#### **Hätte es Alternativen gegeben?**

* Direct-Reference auf Aufrufer-Listen (`List<string>`): Hätte das Risiko von Modifikationen zur Laufzeit außerhalb des Input-Systems mit sich gebracht.
    
* Zusammenlegung von Set-Definition und Aktivierungslogik: Hätte zu einer Verletzung des Single Responsibility Principles geführt und die Wiederverwendbarkeit vordefinierter Contexts erschwert.
    

### ❓ Fehlerverhalten?

* **Parameter-Prüfungen im Konstruktor:**
    
    * `name`: Wirft eine `ArgumentException`, wenn der Name `null`, leer oder ein Whitespace-String ist (`ArgumentException.ThrowIfNullOrWhiteSpace(name)`).
        
    * `mapNames`: Wirft eine `ArgumentNullException`, wenn die Auflistung `null` ist (`ArgumentNullException.ThrowIfNull(mapNames)`).
        
    * **Elemente in `mapNames`:** Wirft eine `ArgumentException`, sobald mindestens ein einzelner Name in der Iteration `null`, leer oder ein Whitespace-String ist.
        

---

## ⚙️ Funktionsmechanismus

### ❓ Wie funktioniert die Klasse?

Die Klasse nimmt beim Erzeugen ihren Namen sowie eine Kollektion von Map-Namen entgegen. Sie validiert strikt alle Werte, erstellt eine defensive Kopie der Map-Namen und stellt diese schreibgeschützt über `IReadOnlyList<string>` bereit. Während des gesamten Lebenszyklus finden keine Zustandsänderungen statt.

### ❓ Welche Prozesse führt sie aus?

1. **Konstruktion:**
    
    * Validierung von `name` auf `null` oder Whitespaces.
        
    * Validierung der Referenz `mapNames`.
        
    * Konvertierung und Kopieren der Elemente via `mapNames.ToArray()`.
        
    * Schleifenvalidierung jedes Eintrags im neuen Array.
        
    * Zuweisung der Properties `Name` und `mapNames`.
        
2. **Lesezugriff:**
    
    * Direkte Rückgabe von `Name`.
        
    * Rückgabe des privaten Arrays als `IReadOnlyList<string>` über die `MapNames`-Eigenschaft.
        

* **Was darf sie nicht tätigen?**: Sie darf keine eigenen Aktivierungseigenschaften besitzen, keine Karten direkt registrieren/auswerten und keine Elemente nach der Erstellung verändern.
    
* **Macht sie für eine andere Klasse Aufgaben oder für sich?**: Sie stellt reine Daten und Zusicherungen für das übergeordnete `IInputMapSetManager`-System bereit.
    

### ❓ Welche Verantwortungen besitzt die Klasse?

* **Verantwortlich für**:
    
    * Gültigkeitsprüfung und Speicherung des eigenen Namens (`Name`).
    
    * Sichere, unveränderliche Speicherung aller erlaubten Map-Bezeichner (`MapNames`).
    
* **Ausdrücklich nicht verantwortlich für**:
    
    * Die Prüfung, ob die angegebenen Map-Namen tatsächlich existieren.
        
    * Das Aktivieren, Deaktivieren oder Priorisieren von Input Action Maps.
        

### ❓ Welche IO-Daten (Input & Output) fließen durch?

* **Input**:
    
    * Konstruktor: `string name`, `IEnumerable<string> mapNames`.
        
* **Output**:
    
    * Property `Name`: `string`.
        
    * Property `MapNames`: `IReadOnlyList<string>`.
        

---

## ⚠️ Verhalten

### ❓ Welches Thread-Verhalten besteht?

* **Vollständig Thread-Sicher (Thread-Safe)**.
    
* **Warum ist dieses Verhalten so?**: Da alle Felder `readonly` sind, die Sammlung im Konstruktor defensively kopiert wird und keine Schreib-Methoden existieren, ist das Objekt komplett immutable.
    

### ❓ Hat es besondere Performance Regeln?

* Minimale Allokationskosten bei der Erzeugung durch einmalige Feld-Kopierung (`.ToArray()`).
    
* O(1)-Speicherzugriff beim Auslesen der Eigenschaften.
    

### ❓ Gibt es bestimmte Voraussetzungen?

* Der Parameter `name` sowie alle Einträge in `mapNames` müssen gültige, nicht-leere Zeichenketten sein.
    

### ❓ Welche Garantien bzw. Invarianten gelten?

* **Garantien**:
    
    * `Name` ist garantiert niemals `null` oder ein Whitespace.
        
    * `MapNames` ist garantiert niemals `null` und enthält keine `null`- oder Whitespace-Elemente.
        
    * Die Eigenschaft `MapNames` ist unveränderlich.
        
* **Invarianten**:
    
    * Die Zusammensetzung der `MapNames` bleibt über die gesamte Lebensdauer des Objekts identisch.
        

---

## 🩷 Cycle

### ❓ Was ist ihr Cycle?

1. Instanziierung via Konstruktor mit Namen und Map-Bezeichnern.
    
2. Registrierung im `IInputMapSetManager`.
    
3. Wiederholtes, passives Auslesen von `MapNames` durch das Manager-System zur Bestimmung aktiver Action Maps.
    
4. Freigabe durch den Garbage Collector bei Entladen des Systems/Setups.
    

---

## 🐍 Pipeline

### ❓ Wie ist von der Klasse ihre Verbindung zu anderen Daten?

Ablauf der Datenverarbeitung von der Erzeugung bis zur Verwendung im Manager:

```mermaid
graph LR
    Config[Konfiguration / Setup] -->|String & IEnumerable| Construction[InputMapSet Konstruktor]
    
    subgraph InputMapSet
        Construction -->|Validation & Defensive Copy| Storage[(readonly mapNames Array)]
    end
    
    Storage -->|IReadOnlyList| Manager[IInputMapSetManager]
    Manager -->|Filtert zugelassene Maps| Evaluation[Input Evaluation Engine]
```

---

## 📂 Verweise

### ❓ Wie sieht die Verbindung der Klasse zu anderen Daten/Komponenten aus?

```mermaid
classDiagram
    
    class IInputMapSet {
        <<interface>>
    }
    
    class InputMapSet
    
    class IInputMapSetManager {
        <<interface>>
    }
    
    class IInputActionMap {
        <<interface>>
    }
    
    IInputMapSet <|.. InputMapSet
    
    IInputMapSetManager --> InputMapSet : verwendet als Whitelist
    InputMapSet --> IInputActionMap : referenziert per Name
```

* **Interfaces**:
    
    * `IInputMapSet`
        
    * `IInputMapSetManager`
        
    * `IInputActionMap`
        
* **Klassen**:
    
    * `InputMapSet`
        

---

## 📄 Weitere relevante Dokumentation

* `IInputMapSet` API-Spezifikation
    
* `IInputMapSetManager` System-Dokumentation
    
* `IInputActionMap` Architekturübersicht
    

---
