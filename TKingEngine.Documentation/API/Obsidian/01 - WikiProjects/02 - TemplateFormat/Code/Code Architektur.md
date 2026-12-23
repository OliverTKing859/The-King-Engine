---
Datum: 20.07.2026
Aktualisiert: 22.12.2026
Siehe auch:
  - "[[Code Formatierung]]"
tags:
  - Architecture
  - Code
---

# 🧱 Klassen Code Architektur

Jede Klasse innerhalb der **TKingEngine** folgt einer einheitlichen Struktur. Ziel dieser Struktur ist es, den Quellcode langfristig **lesbar**, **konsistent**, **leicht navigierbar** und **ästhetisch** zu halten.

Eine konsistente Klassenstruktur erleichtert sowohl Entwicklern als auch KI-Systemen das Verständnis der Engine. Unabhängig davon, welche Klasse geöffnet wird, soll ihre Organisation unmittelbar erkennbar sein.

Die konkrete Formatierung einzelner Elemente wird in [[Code Formatierung]] definiert.

---

## 🗂️ Grundstruktur

Nahezu jede Klasse innerhalb der **TKingEngine** folgt derselben Grundstruktur.

Die vorhandenen Bestandteile werden grundsätzlich in folgender Reihenfolge angeordnet:

1. [Using](<Code Formatierung.md#📂 USING>)
2. [Fields](<Code Formatierung.md#📄 FIELDS und PROPERTIES>)
3. [Properties](<Code Formatierung.md#📄 FIELDS und PROPERTIES>)
4. [Events](<Code Formatierung.md#🎆 EVENTS>) *(falls vorhanden)*
5. [Constructor](<Code Formatierung.md#🐣 CONSTRUCTOR>)
6. [Methods / Functions](<Code Formatierung.md#⚙️ METHODS / FUNKTION>) ¹
7. [Helper](<Code Formatierung.md#👋 HELPER>) *(falls erforderlich)*

Nicht jede Klasse benötigt jeden Abschnitt.

Ein nicht benötigter Abschnitt wird vollständig ausgelassen.

Die relative Reihenfolge der vorhandenen Abschnitte **DARF NICHT** verändert werden.

Beispielsweise stehen `Properties` immer vor dem `Constructor`, auch wenn eine bestimmte Klasse nur wenige Properties besitzt.

---

## 🧭 Räumliche Hierarchie

Die Klassenstruktur bildet eine bewusste vertikale Hierarchie.

```
Abhängigkeiten
    ↓
Interner Zustand
    ↓
Öffentliche Schnittstelle
    ↓
Initialisierung
    ↓
Funktionalität
    ↓
Interne Hilfslogik
```

Daraus ergibt sich:

```
USING
    ↓
FIELDS
    ↓
PROPERTIES
    ↓
EVENTS
    ↓
CONSTRUCTOR
    ↓
METHODS / FUNCTIONS
    ↓
HELPER
```

Diese Reihenfolge soll eine Klasse von oben nach unten nachvollziehbar machen.

Der Leser soll dabei schrittweise von den benötigten Abhängigkeiten über den Zustand und die öffentliche Schnittstelle bis zur eigentlichen Implementierung geführt werden.

---
## 📂 Klassenstruktur

Die Klassenstruktur trennt bewusst zwischen **Deklaration**, **Initialisierung**, **öffentlicher Funktionalität** und **interner Hilfslogik**.

Dadurch entsteht innerhalb einer Klasse eine klare vertikale Hierarchie:

1. Abhängigkeiten und Namespaces
    
2. Interner Zustand
    
3. Öffentliche Eigenschaften und Ereignisse
    
4. Initialisierung
    
5. Funktionalität
    
6. Interne Hilfslogik
    

Die Struktur soll nicht lediglich ein optisches Muster darstellen.

Sie definiert eine einheitliche Erwartung darüber, **wo welche Art von Code innerhalb einer Klasse zu finden ist**.

Dadurch wird die Navigation innerhalb großer Klassen vorhersehbar und konsistent.

---

## 🎯 Ziel

Die Code-Architektur der **TKingEngine** verfolgt insbesondere folgende Ziele:

- **Lesbarkeit**
    
- **Konsistenz**
    
- **Navigation**
    
- **Wartbarkeit**
    
- **klare Trennung von Verantwortlichkeiten**
    
- **bessere Verständlichkeit für Entwickler**
    
- **bessere Interpretierbarkeit durch KI-Systeme**
    

Die Struktur soll dabei nicht verhindern, dass Klassen wachsen oder komplexere Systeme enthalten.

Stattdessen soll selbst umfangreicher Code innerhalb einer Klasse einer vorhersehbaren Ordnung folgen.

---

## 🧩 Abschnitts- und Deklarationsstruktur

Jeder strukturelle Abschnitt beginnt mit einer eindeutigen Abschnittsüberschrift. Der zugehörige Code beginnt unmittelbar in der folgenden Zeile.

Innerhalb eines Abschnitts werden logisch zusammengehörige Elemente zu **Deklarationsblöcken** zusammengefasst. Zusammengehörige Deklarationen, Parameter oder Zuweisungen werden unmittelbar aufeinanderfolgend geschrieben und **MÜSSEN** vertikal ausgerichtet werden.

Eine einzelne Leerzeile **KANN** verwendet werden, um unterschiedliche logische Blöcke innerhalb desselben Abschnitts voneinander zu trennen. Mehrere aufeinanderfolgende Leerzeilen **SOLLTEN NICHT** verwendet werden.

**Abschnittstrennlinien werden ausschließlich zwischen unterschiedlichen strukturellen Abschnitten verwendet und nicht zwischen einzelnen Elementen desselben Abschnitts.**

> **Eine Leerzeile trennt logische Gruppen, nicht einzelne Codeelemente.**

Dies gilt ebenfalls für den Inhalt von Methoden: eine einzelne Leerzeile **MUSS** logische Arbeitsschritte trennen (z. B. Guard-Clause von Berechnung, Berechnung von `return`, `try`- von `catch`-Block), nicht einzelne Anweisungen. Nach einer Guard-Clause (`if` mit `return`/`throw`) **MUSS** eine Leerzeile vor der nächsten Anweisung stehen. Zwischen `if`- und `else`-Blöcken sowie zwischen `try`-, `catch`- und `finally`-Blöcken **MUSS** eine Leerzeile stehen. Mehrere aufeinanderfolgende Leerzeilen **DÜRFEN NICHT** verwendet werden. In mehrzeiligen Aufrufen **MUSS** ein Argument, das mit einer schließenden Klammer (`)`, `}`, `]`) endet, durch eine Leerzeile vom nächsten Argument getrennt werden (z. B. Nutzdaten, danach der abschließende Bezeichner wie `request.Id`).

Die schließende Klammer einer mehrzeiligen Methodendefinition oder ein mehrzeiligen Aufrufs **MUSS** in einer eigenen Zeile stehen und eine Zeile unter dem letzten Argument platziert werden. Die schließende Klammer darf **NICHT** am Ende der letzten Argumentzeile stehen.

### 🧩 Referenz

```csharp
// ════════════════════════════════════════════════════════════════════════════════
// FIELDS
// ════════════════════════════════════════════════════════════════════════════════
private readonly        ILogger     logger;
private static readonly LogCategory LogCategory = LogCategory.Category;
private static readonly string      LogContext  = "Context";

private readonly        WindowConfiguration _configuration;
private readonly        WindowHandle        _handle;
```

---

## 🔒 Harte Regeln — maschinelle Prüfung (Roslyn)

Die strukturellen Kernregeln dieser Architektur werden von der **TKingEngine.Keeper**-Roslyn-Analyse (`CodeArchitectureAnalyzer`) erkannt und in der Engine als **Warnung (Warning)** im Error List und Editor anerkannt:

| Regel-ID | Prüfung |
|---|---|
| TKE030 | Klassenhierarchie: Fields → Properties → Events → Constructor → Methods |
| TKE031 | Schließende Klammer mehrzeiliger Listen in eigener Zeile, ausgerichtet mit dem ersten Parameter/Argument oder vier Spaces nach links |
| TKE032 | Vertikale Ausrichtung mehrzeiliger Parameterlisten |
| TKE033 | Vertikale Ausrichtung aufeinanderfolgender Felder |
| TKE034 | Vertikale Ausrichtung aufeinanderfolgender Constructor-Zuweisungen (`=` und erster Binäroperator wie `??`) |
| TKE035 | Keine mehreren aufeinanderfolgenden Leerzeilen |
| TKE036 | Leerzeile nach Guard-Clause (`if` mit `return`/`throw`) |
| TKE037 | Leerzeile zwischen `if`/`else`- und `try`-/`catch`-/`finally`-Blöcken |
| TKE038 | Leerzeile nach Argument mit schließender Klammer (`)`, `}`, `]`) |
| TKE039 | Exceptions mit String-Argument werden mehrzeilig formatiert |

Die allgemeine, semantische Frage — ab welchem Punkt in einer Methode ein neuer logischer Arbeitsschritt beginnt — wird weiterhin nur durch diese Dokumentation erzwungen, da sie sich nicht zuverlässig maschinell entscheiden lässt. Die wichtigsten Sonderfälle sind jedoch bereits maschinell geprüft: TKE036 (Guard-Clause), TKE037 (`if`/`else`- und `try`-/`catch`-Gruppierung) und TKE038 (Argumenttrennung nach schließenden Klammern).
