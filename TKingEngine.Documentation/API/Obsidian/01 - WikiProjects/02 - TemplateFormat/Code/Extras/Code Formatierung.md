---
Datum: 20.07.2026
Aktualisiert: 22.12.2026
Siehe auch:
  - "[[Code Architektur]]"
tags:
  - Code
  - Formatting
---

# 🎨 Code Formatierung

Die **TKingEngine** verwendet eine einheitliche Formatierung des Quellcodes.

Ziel ist es, unabhängig von der Größe einer Datei ein konsistentes visuelles Erscheinungsbild zu erhalten.

Die Formatierung unterstützt dabei insbesondere die Navigation durch große Klassen und macht logische Bereiche bereits beim visuellen Überfliegen erkennbar.

---

## 💬 Kommentare

Kommentare dienen dazu, Implementierungsdetails oder Entscheidungen zu dokumentieren, die aus dem Quellcode selbst nicht eindeutig hervorgehen.

### 📜 Regeln

- Jeder Inline-Kommentar **MUSS** das folgende Format verwenden:
    

```csharp
// ═══ This is a comment
```

- Alle Kommentare **MÜSSEN** in **US-Englisch** geschrieben werden.
    
- Kommentare **SOLLTEN** nur verwendet werden, wenn die Absicht des Codes nicht unmittelbar ersichtlich ist.
    
- Das Präfix `═══` ist Bestandteil des Kommentarstils und **DARF NICHT** weggelassen werden.
    

### 🎯 Begründung

Das zusätzliche `═══` verbessert die visuelle Erkennbarkeit von Kommentaren beim Scrollen durch große Dateien.

Gleichzeitig entsteht innerhalb der gesamten Engine ein einheitliches Erscheinungsbild, wodurch Kommentare schneller gefunden und gelesen werden können.

---

## 📰 Abschnittsüberschrift

Abschnittsüberschriften trennen größere logische Bereiche einer Klasse voneinander.

Dadurch wird die Klassenstruktur bereits beim ersten Öffnen sofort sichtbar.

Im Gegensatz zu normalen Kommentaren werden Abschnittsüberschriften ausschließlich in **Großbuchstaben (UPPERCASE)** geschrieben.

Wenn mehrere Methoden zum selben logischen Bereich gehören, wird keine neue Abschnittsüberschrift erstellt. Stattdessen werden sie innerhalb desselben Abschnitts zusammengefasst.

### 📜 Regeln

- Jeder größere Abschnitt einer Klasse **MUSS** mit einer Abschnittsüberschrift beginnen.
    
- Das Präfix `═` **MUSS** mindestens **80 Zeichen** lang bestehen.
    
- Abschnittsüberschriften **MÜSSEN** vollständig in **Großbuchstaben** geschrieben werden.
    
- Der Titel **MUSS** den Inhalt des Abschnitts möglichst eindeutig beschreiben.
    
- Alle Abschnittsüberschriften **MÜSSEN** in **US-Englisch** geschrieben werden.
    
- Gehören mehrere Methoden zum selben logischen Bereich, **DARF** dafür **KEINE** zusätzliche Abschnittsüberschrift erstellt werden.
    

### 🧩 Referenz

```csharp
// ════════════════════════════════════════════════════════════════════════════════
// SECTION HEADER
// ════════════════════════════════════════════════════════════════════════════════
```

### 🎯 Begründung

Abschnittsüberschriften dienen ausschließlich der Navigation innerhalb einer Klasse.

Dadurch lassen sich größere Dateien deutlich schneller überblicken und logische Bereiche unmittelbar erkennen.

---

## 📂 USING

Die `using`-Direktiven bilden den Einstieg jeder Datei und werden nach ihrer logischen Herkunft gruppiert.

### 📜 Regeln

- Namespaces mit derselben Abstraktionsebene **MÜSSEN** zusammen gruppiert werden.
    
- Zwischen unterschiedlichen Gruppen **MUSS** genau eine Leerzeile eingefügt werden.
    
- Innerhalb der **TKingEngine** erfolgt die Gruppierung anhand des ersten Namespace-Abschnitts nach `TKingEngine.`.
    
- Wrapper, externe Bibliotheken und .NET-Namespaces bilden jeweils eigene Gruppen.
    
- Bestehen Namenskonflikte und werden Aliase (`using XYZ = ...`) verwendet, zählen diese weiterhin zu ihrer ursprünglichen Gruppe.
    
- Wenn es unter den `Using Variable Names` zu lange Namespaces gibt, soll der Namespace in einer separaten Zeile geschrieben werden.
    

### 🧩 Referenz

```csharp
using System.A;

using Wrapper.D;

using TKingEngine.Abstractions.A;
using TKingEngine.Abstractions.B;

using TKingEngine.Module.A;
using TKingEngine.Module.B;

using TKingEngine.Root.A;

using EngineC  = TKingEngine.Module.C;
using WrapperC = Wrapper.C;
```

### 🎯 Begründung

Die Gruppierung der `using`-Direktiven macht bereits am Anfang einer Datei sichtbar, aus welchen Bereichen Abhängigkeiten stammen.

Dadurch lassen sich Framework-Code, Engine-Code und Wrapper-Code unmittelbar voneinander unterscheiden, ohne jede Direktive einzeln lesen zu müssen.

---

## 📄 FIELDS und PROPERTIES

Die Felder und Eigenschaften einer Klasse bilden den Zustand (State) der Klasse und stehen unmittelbar nach den `using`-Direktiven.

Private Felder werden grundsätzlich vor den öffentlichen Eigenschaften (`Properties`) deklariert.

Dadurch wird klar zwischen der internen Implementierung einer Klasse und ihrer öffentlichen Schnittstelle unterschieden.

Innerhalb eines logischen Blocks **MÜSSEN** zusammengehörige Deklarationen vertikal ausgerichtet werden, sodass Typen, Bezeichner und Zuweisungen übersichtliche visuelle Spalten bilden. Ein logischer Block endet mit einer Leerzeile oder mit dem Wechsel des Member-Typs.

### 📜 Regeln

- Private Felder **MÜSSEN** vor den Properties deklariert werden.
    
- Properties **MÜSSEN** unmittelbar nach den Feldern folgen.
    
- Zusammengehörige Felder **MÜSSEN** vertikal ausgerichtet werden; ihre Bezeichner bilden eine gemeinsame Spalte.
    
- XML-Dokumentationen (`<summary>`) **SOLLTEN** verwendet werden, wenn die Bedeutung eines Feldes oder einer Property nicht unmittelbar ersichtlich ist.
    
- Die Reihenfolge innerhalb dieses Abschnitts **SOLLTE** konsistent bleiben.
    

### 🧩 Referenz

```csharp
class ABC
{
    // ════════════════════════════════════════════════════════════════════════════════
    // FIELDS
    // ════════════════════════════════════════════════════════════════════════════════
    /// <summary>🖨️ Console Logger</summary>
    private readonly        ILogger     logger;
    /// <summary>📑 Logging Category</summary>
    private static readonly LogCategory LogCategory = LogCategory.Category;
    /// <summary>📒 Logging Context</summary>
    private static readonly string      LogContext  = "Context";

    // ════════════════════════════════════════════════════════════════════════════════
    // PROPERTIES
    // ════════════════════════════════════════════════════════════════════════════════
    public XYZ X { get; }
}
```

### 🎯 Begründung

Die Trennung zwischen Feldern und Properties verbessert die Übersichtlichkeit einer Klasse erheblich.

Interne Zustände und öffentliche Schnittstellen lassen sich dadurch sofort voneinander unterscheiden.

Die vertikale Ausrichtung reduziert zusätzlich den visuellen Suchaufwand und erleichtert das Erfassen größerer Deklarationsblöcke.

---

## 🎆 EVENTS

Events werden ausschließlich verwendet, wenn eine Klasse Ereignisse nach außen bereitstellt.

Da Events weder zum internen Zustand einer Klasse noch zu ihrer eigentlichen Funktionalität gehören, bilden sie einen eigenen Abschnitt zwischen den Properties und dem Constructor.

### 📜 Regeln

- Der Abschnitt `EVENTS` **WIRD NUR** erstellt, wenn mindestens ein Event vorhanden ist.
    
- Events **MÜSSEN** nach den Properties und vor dem Constructor stehen.
    
- Mehrere Events **MÜSSEN** vertikal ausgerichtet werden.
    
- Events **SOLLTEN** möglichst eindeutig benannt werden, sodass ihre Aufgabe unmittelbar verständlich ist.
    

### 🧩 Referenz

```csharp
class ABC
{
    // ════════════════════════════════════════════════════════════════════════════════
    // EVENTS
    // ════════════════════════════════════════════════════════════════════════════════
    public event Action?       Closed;
    
    public event Action<float> ProgressChanged;
}
```

### 🎯 Begründung

Events stellen Kommunikationspunkte einer Klasse dar und besitzen deshalb einen eigenen Abschnitt.

Ihre feste Position innerhalb der Klasse erleichtert das Auffinden aller verfügbaren Ereignisse und sorgt für eine konsistente Struktur innerhalb der gesamten Engine.

---

## 🐣 CONSTRUCTOR

Der `Constructor` befindet sich nach den `FIELDS`, `PROPERTIES` und optional vorhandenen `EVENTS`.

Er stellt die Grenze zwischen dem oberen Bereich einer Klasse (Deklarationen und Zustand) und dem unteren Bereich (Funktionalität und Verhalten) dar.

Der Constructor ist dafür verantwortlich, benötigte Abhängigkeiten entgegenzunehmen und den initialen Zustand der Klasse herzustellen.

### 📜 Regeln

- Der `Constructor` **MUSS** nach `Fields` und `Properties` und optional nach `Events` stehen.
    
- Constructor-Parameter **SOLLTEN** untereinander geschrieben werden, wenn dadurch die Lesbarkeit verbessert wird.
    
- Wird die Constructor-Parameterliste untereinander geschrieben, **MÜSSEN** die Parameternamen vertikal ausgerichtet werden.
    
- Wenn es weniger als zwei Zuweisungen gibt, **SOLL** nicht vertikal ausgerichtet werden.
    
- Zusammengehörige Zuweisungen **MÜSSEN** vertikal ausgerichtet werden; das `=` bildet eine gemeinsame Spalte. Auch der erste Binäroperator der rechten Seite (z. B. `??`) bildet innerhalb desselben Blocks eine gemeinsame Spalte.
    
- Nicht zusammengehörige Initialisierungen **MÜSSEN** durch eine Leerzeile voneinander getrennt werden.
    
- Der Constructor **DARF NICHT** Logik enthalten, die nicht zur Initialisierung der Klasse gehört.
    

### 🧩 Referenz

```csharp
class ABC
{
    // ════════════════════════════════════════════════════════════════════════════════
    // CONSTRUCTOR
    // ════════════════════════════════════════════════════════════════════════════════
    public ABC(
        X       x,
        Y       y,
        ILogger logger
        )
    {
        X = x;
        Y = y;
        
        this.logger = logger;
    }
}
```

### 🎯 Begründung

Ein klar strukturierter Constructor macht unmittelbar sichtbar, welche Abhängigkeiten eine Klasse benötigt und wie ihr initialer Zustand aufgebaut ist.

Durch die Trennung von Initialisierung und eigentlicher Funktionalität bleibt eine Klasse leichter verständlich und wartbar.

---

## ⚙️ METHODS / FUNKTION

Dieser Abschnitt enthält die eigentliche Funktionalität einer Klasse.

Methoden definieren das Verhalten einer Klasse und stellen die Schnittstelle bereit, über welche andere Teile der Engine mit ihr interagieren können.

Methoden werden nach ihrer logischen Verantwortung gruppiert.

Dabei beschreibt die Abschnittsüberschrift nicht allgemein die Kategorie `METHODS`, sondern die konkrete Aufgabe oder das System, zu dem die Methoden gehören.

### 📜 Regeln

- Methoden **MÜSSEN** nach dem `Constructor` stehen.
    
- Methoden **SOLLTEN** nach ihrer logischen Funktion gruppiert werden.
    
- Eine Abschnittsüberschrift **MUSS** die tatsächliche Verantwortung der enthaltenen Methoden beschreiben.
    
- Zusammengehörige Methoden **SOLLTEN** innerhalb desselben Abschnitts bleiben.
    
- **NUR** wenn es mehr als zwei Methodenparameter gibt, wird die Parameterliste untereinander aufgelistet.
    
- Lange Parameterlisten **MÜSSEN** über mehrere Zeilen formatiert werden.
    
- Wird die Parameterliste untereinander geschrieben, **MÜSSEN** die Parameternamen vertikal ausgerichtet werden.
    
- Die schließende Klammer einer mehrzeiligen Methodendefinition **MUSS** in einer eigenen Zeile stehen: eine Zeile unter dem letzten Parameter, entweder **mit dem ersten Parameter ausgerichtet** oder **vier Spaces nach links** eingerückt.
    
- Läuft ein Aufruf oder eine Anweisung über mehrere Zeilen, **MUSS** die schließende Klammer ebenfalls in einer eigenen Zeile stehen: eine Zeile unter dem letzten Argument, entweder **mit dem ersten Argument ausgerichtet** oder **vier Spaces nach links** eingerückt. Die schließende Klammer darf **NICHT** am Ende der letzten Argumentzeile stehen.
    
- Innerhalb eines Methodenrumpfes **MUSS** eine einzelne Leerzeile logische Arbeitsschritte trennen (z. B. Guard-Clause, Berechnung, `return`, `try`- und `catch`-Blöcke).
    
- Nach einer Guard-Clause (`if` mit `return`/`throw`) **MUSS** eine Leerzeile vor der nächsten Anweisung stehen.
    
- Zwischen `if`- und `else`-Blöcken sowie zwischen `try`-, `catch`- und `finally`-Blöcken **MUSS** eine Leerzeile stehen.
    
- Mehrzeilige Aufrufe: Ein Argument, das mit einer schließenden Klammer (`)`, `}`, `]`) endet, **MUSS** durch eine Leerzeile vom nächsten Argument getrennt werden (z. B. Nutzdaten, danach der abschließende Bezeichner wie `request.Id`).
    
- Mehrere aufeinanderfolgende Leerzeilen **DÜRFEN NICHT** verwendet werden.
    
- Expression-Body-Methoden mit `=>` werden nur innerhalb einer zusammenhängenden Methodengruppe vertikal ausgerichtet. Eine globale Ausrichtung über voneinander unabhängige Methoden ist **NICHT** zulässig. Diese Regel ist rein dokumentarisch erzwungen, da sie eine negative Bedingung (Unterlassen falscher Ausrichtung) ist und nicht reliably als Einzel-Diagnose prüfbar.
    

### 🧩 Referenz

```csharp
class ABC
{
    // ════════════════════════════════════════════════════════════════════════════════
    // INPUT SYSTEM
    // ════════════════════════════════════════════════════════════════════════════════

    public void MethodeExampleABC() { }

    private void MethodeExampleDFG(MNO, DFG)
    {
        HelperMethodeExampleABC();
    }

    private void MethodeExampleMNO(
        MNO,
        DFG,
        HIJ
    )
    {
        HelperMethodeExampleABC();
    }
}
```

### 🎯 Begründung

Die Gruppierung nach Verantwortung statt nach reinem Methodentyp macht den Aufbau einer Klasse verständlicher.

Ein Entwickler oder LLM kann dadurch nicht nur erkennen, **welche Methoden existieren**, sondern auch **welche Rolle sie innerhalb des Systems erfüllen**.

Bei Methoden und/oder Funktionen wird daher nicht die allgemeine Überschrift `METHODS / FUNKTION` verwendet.

Stattdessen wird die Abschnittsüberschrift durch die tatsächliche Bedeutung der enthaltenen Funktionalität ersetzt.

---

## 👋 HELPER

Helper-Methoden befinden sich am Ende einer Klasse und dienen dazu, interne wiederverwendbare Logik auszulagern.

Sie reduzieren Code-Duplikation, vermeiden unnötige Wiederholungen und unterstützen die Lesbarkeit der eigentlichen Methoden.

Helper-Methoden besitzen keine eigene öffentliche Verantwortung.

Sie unterstützen ausschließlich andere Methoden innerhalb derselben Klasse.

### 📜 Regeln

- Helper-Methoden **MÜSSEN** am Ende einer Klasse stehen.
    
- Helper-Methoden **MÜSSEN** immer `private` sein.
    
- Helper-Methoden **DÜRFEN NICHT** direkt von außerhalb der Klasse aufgerufen werden.
    
- Helper-Methoden **SOLLTEN** nur erstellt werden, wenn sie die Lesbarkeit verbessern oder wiederverwendbare interne Logik kapseln.
    
- Die gleiche Formatierungsregel wie bei Methoden und Funktionen **MUSS** angewendet werden.
    

### 🧩 Referenz

```csharp
class ABC
{
    // ════════════════════════════════════════════════════════════════════════════════
    // HELPER METHODS
    // ════════════════════════════════════════════════════════════════════════════════
    private void HelperMethodeExampleABC() { }
}
```

### 🎯 Begründung

Die Trennung von öffentlichen Methoden und internen Hilfsmethoden sorgt dafür, dass die Hauptfunktionalität einer Klasse leichter erkennbar bleibt.

Da Helper-Methoden keine direkte Schnittstelle der Klasse darstellen, befinden sie sich bewusst am Ende der Datei.

Dadurch stehen die wichtigen Funktionen einer Klasse immer im sichtbaren Hauptbereich.

---

## 🔒 Harte Regeln — maschinelle Prüfung (Roslyn)

Die folgenden Regeln sind keine bloßen Empfehlungstexte. Sie werden von der **TKingEngine.Keeper**-Analyse-Sammlung (`CodeArchitectureAnalyzer`) erkannt und als **Warnung (Warning)** im Error List und im Editor angezeigt. Die Verstöße werden damit als harte Regel in der Engine anerkannt.

| Regel-ID | Harte Regel |
|---|---|
| TKE030 | Klassenhierarchie: Fields → Properties → Events → Constructor → Methods → Helper Methods (private Methoden sind syntaktisch klassifizierte Helper Methods, niemals nach Name erkannt) |
| TKE031 | Die schließende Klammer einer mehrzeiligen Parameter- oder Argumentliste steht in einer eigenen Zeile, ausgerichtet mit dem ersten Parameter/Argument, vier Spaces nach links, oder in der Strukturspalte der Zeile, die die Liste öffnet |
| TKE032 | Mehrzeilige Parameterlisten: Parameternamen sind vertikal ausgerichtet |
| TKE033 | Aufeinanderfolgende Felder desselben Deklarationsblocks sind vertikal ausgerichtet |
| TKE034 | Aufeinanderfolgende Constructor-Zuweisungen sind vertikal ausgerichtet (`=` und der erste Binäroperator wie `??` in gemeinsamen Spalten) |
| TKE035 | Mehrere aufeinanderfolgende Leerzeilen sind nicht erlaubt |
| TKE036 | Nach einer Guard-Clause (`if` mit `return`/`throw`) folgt eine Leerzeile vor der nächsten Anweisung |
| TKE037 | Zwischen `if`/`else`-Blöcken sowie `try`-/`catch`-/`finally`-Blöcken steht eine Leerzeile |
| TKE038 | Argumentlisten sind geschlossene syntaktische Einheiten: keine Leerzeilen zwischen Argumenten — Ausnahme: eine Leerzeile direkt nach einem Argument, das mit `)`, `}` oder `]` endet (verschachteltes Array, Initialisierer, Aufruf), trennt logische Teile des Aufrufs und ist Absicht |
| TKE039 | Exceptions mit String-Argument werden mehrzeilig formatiert |
| TKE040 | Vor einer `return`-Anweisung auf Blockebene steht eine Leerzeile |
| TKE041 | Aufrufe mit drei oder mehr Argumenten und Deklarationen mit drei oder mehr Parametern werden über mehrere Zeilen geschrieben |
| TKE042 | Hinter einem Komma steht genau ein Leerzeichen, davor keines |
| TKE043 | Hinter einem Satzpunkt in Kommentaren steht ein Leerzeichen |
| TKE044 | Die Einrückung einer Anweisung entspricht der syntaktischen Verschachtelungstiefe (verschachtelte Kontrollflüsse werden erkannt; `else if`-Ketten zählen nur eine Ebene; Tupel-foreachs `foreach ((k, v) in ...)` zählen als eigene Ebene; Lambda-Körper nisten eine Ebene unter der eigenen Lambda-Klammer ein) |
| TKE045 | Block-Klammern stehen in eigenen Zeilen in der Spalte des ihr zugeordneten Konstrukts (Allman-Style); `else if`-Ketten teilen eine Klammerspalte (Spalte des `else`) |
| TKE046 | Using-Blöcke folgen der Gruppenreihenfolge System → Microsoft → Drittanbieter (jeder Anbieter eine Gruppe) → Engine-Schichten API → Root (jedes Projekt eine Gruppe) → Aliasse; innerhalb einer Gruppe alphabetisch; zwischen Gruppen genau eine Leerzeile |

Die allgemeine, semantische Frage — ab welchem Punkt in einer Methode ein neuer logischer Arbeitsschritt beginnt (Spec 2.2 „Group Spacing") — wird weiterhin nur durch diese Dokumentation erzwungen, da sie sich nicht zuverlässig maschinell entscheiden lässt. Die wichtigsten Sonderfälle sind jedoch maschinell geprüft: TKE036 (Guard-Clause-Trennung), TKE037 (`if`/`else`- und `try`/`catch`-/`finally`-Gruppierung), TKE038 (Argumentlisten-Integrität), TKE040 (Return-Abstand) und TKE041 (Zeilenumbruch-Schwelle ab drei Elementen).

Die vertikale Ausrichtung von **Properties** (Spec 2.1) bleibt bewusst dokumentarisch: zusammengehörige Properties haben oft unterschiedlich lange Typen und verschiedene Formen (Expression-Body vs. Auto-Property), ein gruppenbezogener Spaltenvergleich würde bei gemischten Deklarationsblöcken falsche Marker erzeugen. Felder, Parameter und Zuweisungen werden dagegen maschinell geprüft (TKE032–TKE034).

## 🤖 Automatisierung

Alle Regeln TKE030–TKE045 besitzen einen **CodeFixProvider** (`CodeArchitectureCodeFixer`):

- Im Editor erscheint für jede Warnung ein Quick-Fix; **Fix All in Document/File/Solution** wird über den Batch-Fix-Anbieter unterstützt.
- Die Fixes sind **idempotent**: `Format(Format(Quelltext)) == Format(Quelltext)`.
- Kommentare, Abschnittsüberschriften, Emojis und Unicode-Zeichen (z. B. `═`, `─`, `│`) bleiben zeichengenau erhalten.
- Für headless Massenverarbeitung steht das Arbeitstool `FormatRulesTool` (TKingEngine-Workspace) bereit: es analysiert, fixt bis zur Stabilität und schreibt nur bei Änderungen zurück (inkl. `--check`-Trockenlauf und Oszillationserkennung).
