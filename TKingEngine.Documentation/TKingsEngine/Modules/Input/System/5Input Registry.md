# Subsystem: `InputRegistry`

Zentrales Verwaltungs- und Orchestrierungs-Subsystem des Input-Systems.
Es verwaltet alle `InputActionMap`-Instanzen, steuert deren Prioritätsauswertung und stellt globale Action-Lookups bereit.

---

## Verantwortlichkeiten

* Erstellung und Registrierung von `InputActionMap`-Instanzen
* Verwaltung aller aktiven Input-Maps
* Prioritätsbasierte Verarbeitung von Input-Maps pro Frame
* Bereitstellung globaler Action-Suchen
* Registrierung von Engine-Standardbelegungen
* Zentrale Einstiegsschicht für das Input-Mapping-System

### Nicht-Verantwortlichkeiten

* Kein direktes Hardware-Polling
* Keine Low-Level-Gerätekommunikation
* Keine Input-State-Erfassung
* Keine Event-Dispatch-Logik außerhalb der Map-Evaluation
* Keine Gameplay-Logik
* Keine Persistenz von Input-Profilen oder Rebinding-Dateien

---

## Inputs / Outputs

### Inputs

* `InputAnalyzer`

  * Aktuelle Geräte- und Input-Zustände
* Map-Registrierungen

  * Name
  * Priorität
* Action-Registrierungen

  * Tastatur
  * Gamepad
  * Axis-Bindings

### Outputs

* Evaluierte `InputActionMap`-Zustände
* Globale `InputAction`-Referenzen
* Logging-Ausgaben
* Engine-Default-Input-Konfigurationen

---

## Pipeline

1. Engine initialisiert `InputRegistry`
2. Maps werden registriert (`CreateMap`)
3. Actions werden innerhalb der Maps definiert
4. Engine ruft pro Frame `Process(InputAnalyzer)` auf
5. Registry:

   * filtert deaktivierte Maps
   * sortiert Maps nach Priorität
   * evaluiert jede aktive Map
6. `InputActionMap` verarbeitet anschließend ihre einzelnen Actions

### Fehlerfälle

* Doppelte Map-Namen
* Fehlende Maps bei Lookup
* Leere Registries
* Ungültige oder kollidierende Action-Namen

---

## Abhängigkeiten

### Engine-Abhängigkeiten

* `ILogger`
* `InputAnalyzer`
* `InputActionMap`
* `InputAction`

### Enums / Input-Typen

* `InputActionType`
* `KeyCode`
* `GamepadButton`
* `GamepadAxis`

### Externe Technologien

* LINQ (`Where`, `OrderByDescending`)

---

## Constraints

### Performance

* `Process()` liegt im kritischen Frame-Pfad
* Sollte möglichst allocationsfrei bleiben
* LINQ kann zukünftig Optimierungsbedarf erzeugen
* Globale Action-Suche (`GetAction`) ist O(n)

### Architektur

* Map-Namen müssen eindeutig sein
* Prioritäten müssen deterministisch ausgewertet werden
* Verarbeitung erfolgt aktuell Single-Threaded

### Speicher

* Registry hält alle Maps persistent im Speicher
* Keine automatische Freigabe einzelner Maps

---

## Fehlerfälle / Edge Cases

* Registrierung einer bereits existierenden Map

  * Existing Map wird zurückgegeben
  * Warning wird geloggt

* `GetMap()` auf nicht existierende Map

  * Gibt `null` zurück

* `GetAction()` findet keine Action

  * Gibt `null` zurück

* Mehrere Maps enthalten dieselbe Action

  * Erste gefundene Action wird zurückgegeben
  * Verhalten abhängig von Dictionary-Iteration

* `Clear()` während Runtime

  * Entfernt sämtliche Input-Maps
  * Kann aktive Gameplay-Systeme invalidieren

* Negative oder identische Prioritäten

  * Technisch erlaubt
  * Kann unvorhersehbare Auswertungsreihenfolgen erzeugen

---

## Offene Punkte / TODOs

* LINQ durch allocationsfreie Iteration ersetzen
* Deterministische Sortierung bei identischer Priorität absichern
* Support für Runtime-Rebinding
* Persistenzsystem für Input-Profile
* Thread-Safety evaluieren
* Schnellere globale Action-Lookups via Cache/Hashing
* Hot-Reload von Input-Konfigurationen
* Event-/Consumption-System für UI vs Gameplay Inputs
* Optionales Layer-/Context-System für komplexe State-Stacks
