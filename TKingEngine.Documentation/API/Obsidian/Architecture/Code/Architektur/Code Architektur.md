---
Datum: 20.07.2026
Aktualisiert: 26.07.2026
tags:
  - Architecture
  - Code
---

# 🧱 Klassen Code Struktur

Jede Klasse innerhalb der **TKingEngine** folgt einer einheitlichen Struktur. Ziel dieser Struktur ist es, den Quellcode langfristig **lesbar**, **konsistent**, **leicht navigierbar** und **ästhetisch** zu halten.
Eine konsistente Klassenstruktur erleichtert sowohl Entwicklern als auch KI-Systemen das Verständnis der Engine. Unabhängig davon, welche Klasse geöffnet wird, soll ihre Organisation unmittelbar erkennbar sein.

---

## 💬 Kommentare 

Kommentare dienen dazu, Implementierungsdetails oder Entscheidungen zu dokumentieren, die aus dem Quellcode selbst nicht eindeutig hervorgehen.

### 📜 Regeln

* Jeder Inline-Kommentar **MUSS** das folgende Format verwenden:
    

```csharp
    // ═══ This is a comment
```

* Alle Kommentare **MÜSSEN** in **US-Englisch** geschrieben werden.
    
* Kommentare **SOLLTEN** nur verwendet werden, wenn die Absicht des Codes nicht unmittelbar ersichtlich ist.
    
* Das Präfix `═══` ist Bestandteil des Kommentarstils und **DARF NICHT** weggelassen werden.
    

### 🎯 Begründung

Das zusätzliche `═══` verbessert die visuelle Erkennbarkeit von Kommentaren beim Scrollen durch große Dateien.
Gleichzeitig entsteht innerhalb der gesamten Engine ein einheitliches Erscheinungsbild, wodurch Kommentare schneller gefunden und gelesen werden können.

---

## 📰 Abschnittsüberschrift

Abschnittsüberschriften trennen größere logische Bereiche einer Klasse voneinander.
Dadurch wird die Klassenstruktur bereits beim ersten Öffnen sofort sichtbar.
Im Gegensatz zu normalen Kommentaren werden Abschnittsüberschriften ausschließlich in **Großbuchstaben (UPPERCASE)** geschrieben.

Wenn es die selben logischen Methoden dazugehören, dann wird anstatt ein neue Abschnitt mit Überschrift.
Zu einem Trennabschnitt geschrieben. ([[Code Architektur#⚙️ METHODS / FUNKTION|Siehe unten]])

### 📜 Regeln

* Jeder größere Abschnitt einer Klasse **MUSS** mit einer Abschnittsüberschrift beginnen.
    
* Das Präfix '═' **MUSS** mindestens **80 Zeichen** lang bestehen.
    
* Abschnittsüberschriften **MÜSSEN** vollständig in **Großbuchstaben** geschrieben werden.
    
* Der Titel **MUSS** den Inhalt des Abschnitts möglichst eindeutig beschreiben.
    
* Alle Abschnittsüberschriften **MÜSSEN** in **US-Englisch** geschrieben werden.
    
* Gehören mehrere Methoden zum selben logischen Bereich, **DARF** dafür **KEINE** zusätzliche Abschnittsüberschrift erstellt werden. Stattdessen werden sie innerhalb desselben Abschnitts zusammengefasst. ([[Code Architektur#⚙️ METHODS / FUNKTION|Siehe unten]])
    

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

## 🗂️ Klassenstruktur

Die Klassenstruktur der **TKingEngine** folgt einer festen Organisation, die Lesbarkeit,
Konsistenz und eine schnelle Navigation innerhalb des Quellcodes fördert.

Nahezu alle Klassen innerhalb der Engine verwenden dieselbe Grundstruktur.
Dadurch befinden sich Felder, Properties, Konstruktoren und Methoden stets an derselben Position.

Nicht jede Klasse benötigt jeden Abschnitt. Falls ein Abschnitt nicht benötigt wird, kann er entfallen.
Die Reihenfolge der vorhandenen Abschnitte bleibt jedoch unverändert.

Der Code wird bewusst großzügig formatiert. Zusätzliche Leerzeilen
und eine klare Trennung logischer Bereiche verbessern die Übersichtlichkeit und erleichtern das spätere Erweitern der Klasse.

Dieser Stil kann zwar zu einer höheren Zeilenanzahl führen, erhöht jedoch die Wartbarkeit erheblich.
Da moderne Programmiersprachen und Werkzeuge den Umgang mit umfangreichen Dateien erleichtern, wird dieser Nachteil bewusst in Kauf genommen.

Innerhalb eines logischen Codeblocks **SOLLTEN** zusammengehörige Deklarationen, Parameter oder Zuweisungen vertikal ausgerichtet werden.
Dadurch entstehen gut erkennbare visuelle Spalten, welche die Lesbarkeit zusätzlich verbessern.

Eine Klasse besteht aus mehreren klar definierten Blöcken.

### 📜 Standard-Reihenfolge

* [[Code Architektur#📂 USING|Using]]
    
* [[Code Architektur#📄 FIELDS und PROPERTIES|Fields]]
    
* [[Code Architektur#📄 FIELDS und PROPERTIES|Properties]]
    
* [[Code Architektur#🎆 EVENTS|Events]] *(falls vorhanden)*
    
* [[Code Architektur#🐣 CONSTRUCTOR|Constructor]]
    
* [[Code Architektur#⚙️ METHODS / FUNKTION|Methods / Functions]] ![[Code Architektur#^1|¹]]
    
* [[Code Architektur#👋 HELPER|Helper]] *(falls erforderlich)
    

#### 🎯 Begründung

Jeder Abschnitt besitzt eine klar definierte Aufgabe und Position innerhalb einer Klasse.
Dadurch reduziert sich die Suchzeit erheblich, da Entwickler und KI-Systeme nicht überlegen müssen, an welcher Stelle sich ein bestimmter Bestandteil befindet.

Die Reihenfolge der Blöcke **SOLLTE** innerhalb der gesamten Engine konsistent eingehalten werden.

---

## 🎲 Die Blöcke

Die folgenden Abschnitte beschreiben die einzelnen Bestandteile einer Klasse und legen deren Position sowie ihren Verwendungszweck fest.

---

### 📂 Using

Die `using`-Direktiven bilden den Einstieg jeder Datei und werden nach ihrer logischen Herkunft gruppiert.

#### 📜 Regeln

* Namespaces mit derselben Abstraktionsebene **MÜSSEN** zusammen gruppiert werden.
    
* Zwischen unterschiedlichen Gruppen **MUSS** genau eine Leerzeile eingefügt werden.
    
* Innerhalb der **TKingEngine** erfolgt die Gruppierung anhand des ersten Namespace-Abschnitts nach `TKingEngine.`.
    
* Wrapper, externe Bibliotheken und .NET-Namespaces bilden jeweils eigene Gruppen.
    
* Bestehen Namenskonflikte und werden Aliase (`using XYZ = ...`) verwendet, zählen diese weiterhin zu ihrer ursprünglichen Gruppe.
    
* Wenn es unter den `Using Variable Names` zu langer Namespace existiert, so **SOLLE** es eine Zeile weiter unten geschrieben werden. 
    
    * **Referenz**: `EngineC`
        

#### 🧩 Referenz

```csharp
using System.A;

using Wrapper.D;

using TKingEngine.Abstractions.A;
using TKingEngine.Abstractions.B;

using TKingEngine.Module.A;
using TKingEngine.Module.B;

using TKingEngine.Root.A;

using EngineC =
	TKingEngine.Module.C;
	
using WrapperC =
	Wrapper.C;
```

#### 🎯 Begründung

Die Gruppierung der `using`-Direktiven macht bereits am Anfang einer Datei sichtbar, aus welchen Bereichen Abhängigkeiten stammen.

Dadurch lassen sich Framework-Code, Engine-Code und Wrapper-Code unmittelbar voneinander unterscheiden, ohne jede Direktive einzeln lesen zu müssen.

---

### 📄 FIELDS und PROPERTIES

Die Felder und Eigenschaften einer Klasse bilden den Zustand (State) der Klasse und stehen unmittelbar nach den `using`-Direktiven.

Private Felder werden grundsätzlich vor den öffentlichen Eigenschaften (`Properties`) deklariert.
Dadurch wird klar zwischen der internen Implementierung einer Klasse und ihrer öffentlichen Schnittstelle unterschieden.

Innerhalb eines logischen Blocks **SOLLTEN** zusammengehörige Deklarationen vertikal ausgerichtet werden,
sodass Typen, Bezeichner und Zuweisungen übersichtliche visuelle Spalten bilden.

#### 📜 Regeln

* Private Felder **MÜSSEN** vor den Properties deklariert werden.
    
* Properties **MÜSSEN** unmittelbar nach den Feldern folgen.
    
* Zusammengehörige Felder **SOLLTEN** vertikal ausgerichtet werden.
    
* XML-Dokumentationen (`<summary>`) **SOLLTEN** verwendet werden, wenn die Bedeutung eines Feldes oder einer Property nicht unmittelbar ersichtlich ist.
    
* Die Reihenfolge innerhalb dieses Abschnitts **SOLLTE** konsistent bleiben.
    

#### 🧩 Referenz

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
	public XYZ X {get};
}
```
#### 🎯 Begründung

Die Trennung zwischen Feldern und Properties verbessert die Übersichtlichkeit einer Klasse erheblich.
Interne Zustände und öffentliche Schnittstellen lassen sich dadurch sofort voneinander unterscheiden.

Die vertikale Ausrichtung reduziert zusätzlich den visuellen Suchaufwand und erleichtert das Erfassen größerer Deklarationsblöcke.

---

### 🎆 EVENTS

Events werden ausschließlich verwendet, wenn eine Klasse Ereignisse nach außen bereitstellt.

Da Events weder zum internen Zustand einer Klasse noch zu ihrer eigentlichen Funktionalität gehören,
bilden sie einen eigenen Abschnitt zwischen den Properties und dem Constructor.
#### 📜 Regeln

* Der Abschnitt `EVENTS` **WIRD NUR** erstellt, wenn mindestens ein Event vorhanden ist.
    
* Events **MÜSSEN** nach den Properties und vor dem Constructor stehen.
    
* Mehrere Events **SOLLTEN** vertikal ausgerichtet werden.
    
* Events **SOLLTEN** möglichst eindeutig benannt werden, sodass ihre Aufgabe unmittelbar verständlich ist.
    

#### 🧩 Referenz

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

#### 🎯 Begründung

Events stellen Kommunikationspunkte einer Klasse dar und besitzen deshalb einen eigenen Abschnitt.

Ihre feste Position innerhalb der Klasse erleichtert das Auffinden aller verfügbaren Ereignisse und sorgt für eine konsistente Struktur innerhalb der gesamten Engine.

---

### 🐣 CONSTRUCTOR

Der `Constructor` befindet sich nach den `FIELDS`, `PROPERTIES` und optional vorhandenen `EVENTS`. 

Er stellt die Grenze zwischen dem oberen Bereich einer Klasse (Deklarationen und Zustand) und dem unteren Bereich (Funktionalität und Verhalten) dar.

Der Constructor ist dafür verantwortlich, benötigte Abhängigkeiten entgegenzunehmen und den initialen Zustand der Klasse herzustellen.

#### 📜 Regeln

* Der `Constructor` **MUSS** nach [[Code Architektur#📄 FIELDS und PROPERTIES|Fields und Properties]] und optional nach [[Code Architektur#🎆 EVENTS|Events]] stehen.
    
* Constructor-Parameter **SOLLTEN** untereinander geschrieben werden, wenn dadurch die Lesbarkeit verbessert wird.
    

* Wenn es nur eine Zuweisung gibt, **SOLL** es nicht einmal vertikal ausgerichtet werden.
    
* Zusammengehörige Zuweisungen **SOLLTEN** vertikal ausgerichtet werden.
    

* Nicht zusammengehörige Initialisierungen **MÜSSEN** durch eine Leerzeile voneinander getrennt werden.
    
* Der Constructor **DARF NICHT** Logik enthalten, die nicht zur Initialisierung der Klasse gehört.
    

#### 🧩 Referenz

```csharp
class ABC
{
	// ════════════════════════════════════════════════════════════════════════════════
    // CONSTRUCTOR
    // ════════════════════════════════════════════════════════════════════════════════
    public ABC(
	    X       x,
	    ILogger logger
	    )
    {
	    X           = x;
    
	    this.logger = logger;
    }
```

#### 🎯 Begründung

Ein klar strukturierter Constructor macht unmittelbar sichtbar,
welche Abhängigkeiten eine Klasse benötigt und wie ihr initialer Zustand aufgebaut wird.

Durch die Trennung von Initialisierung und eigentlicher Funktionalität bleibt eine Klasse leichter verständlich und wartbar.

---

### ⚙️ METHODS / FUNKTION

Dieser Abschnitt enthält die eigentliche Funktionalität einer Klasse.

Methoden definieren das Verhalten einer Klasse und stellen die Schnittstelle bereit,
über welche andere Teile der Engine mit ihr interagieren können.

Methoden werden nach ihrer logischen Verantwortung gruppiert.
Dabei beschreibt die Abschnittsüberschrift nicht allgemein die Kategorie `METHODS`, 
sondern die konkrete Aufgabe oder das System, zu dem die Methoden gehören.

#### 📜 Regeln

* Methoden **MÜSSEN** nach dem [[Code Architektur#🐣 CONSTRUCTOR|Constructor]] stehen.
    
* Methoden **SOLLTEN** nach ihrer logischen Funktion gruppiert werden.
    
* Eine Abschnittsüberschrift **MUSS** die tatsächliche Verantwortung der enthaltenen Methoden beschreiben.
    
* Zusammengehörige Methoden **SOLLTEN** innerhalb desselben Abschnitts bleiben.
    
* **NUR** wenn es mehr als eine Methodenparameterlisten gibt, wird es untereinander aufgelistet.
    
* Lange Parameterlisten **MÜSSEN** über mehrere Zeilen formatiert werden.
    
* Die schließende Klammer einer mehrzeiligen Methodendefinition **MUSS** in einer eigenen Zeile stehen.
    

#### 🧩 Referenz

```csharp
class ABC
{
	// ════════════════════════════════════════════════════════════════════════════════
	// METHODE EXAMPLE
    // ════════════════════════════════════════════════════════════════════════════════
    public void MethodeExampleABC() { }
    
    // ════════════════════════════════════════════════════════════════════════════════
    private void MethodeExampleDFG(MNO)
    {
	    HelperMethodeExampleABC()
    }
    
    // ════════════════════════════════════════════════════════════════════════════════
    private void MethodeExampleMNO(
        MNO
        DFG
        )
    {
	    HelperMethodeExampleABC()
    }
}
```

#### 🎯 Begründung

Die Gruppierung nach Verantwortung statt nach reinem Methodentyp macht den Aufbau einer Klasse verständlicher.

Ein Entwickler oder LLM kann dadurch nicht nur erkennen, **welche Methoden existieren**,
sondern auch **welche Rolle sie innerhalb des Systems erfüllen**.

¹ Bei Methoden und/oder Funktionen wird nicht die allgemeine Überschrift `METHODS / FUNKTION` verwendet.
Stattdessen wird die Abschnittsüberschrift durch die tatsächliche Bedeutung der enthaltenen Funktionalität ersetzt.
^1
#### Beispiel:

```csharp
// ════════════════════════════════════════════════════════════════════════════════
// INPUT SYSTEM
// ════════════════════════════════════════════════════════════════════════════════
```

---

### 👋 HELPER

Helper-Methoden befinden sich am Ende einer Klasse und dienen dazu, interne wiederverwendbare Logik auszulagern.

Sie reduzieren Code-Duplikation, vermeiden unnötige Wiederholungen
und unterstützen die Lesbarkeit der eigentlichen Methoden.

Helper-Methoden besitzen keine eigene öffentliche Verantwortung.
Sie unterstützen ausschließlich andere Methoden innerhalb derselben Klasse.

#### 📜 Regeln

* Helper-Methoden **MÜSSEN** am Ende einer Klasse stehen.
    
* Helper-Methoden **MÜSSEN** immer `private` sein.
    
* Helper-Methoden **DÜRFEN NICHT** direkt von außerhalb der Klasse aufgerufen werden.
    
* Helper-Methoden **SOLLTEN** nur erstellt werden, wenn sie die Lesbarkeit verbessern oder wiederverwendbare interne Logik kapseln.
    
* Die gleiche Formatierungsregel wie bei [[Code Architektur#⚙️ METHODS / FUNKTION|Methoden & Funktionen]] **MUSS** angewendet werden.
    

#### 🧩 Referenz

```csharp
class ABC
{
	// ════════════════════════════════════════════════════════════════════════════════
    // HELPER METHODS
    // ════════════════════════════════════════════════════════════════════════════════
    private void HelperMethodeExampleABC() { }
}
```

#### 🎯 Begründung

Die Trennung von öffentlichen Methoden und internen Hilfsmethoden sorgt dafür,
dass die Hauptfunktionalität einer Klasse leichter erkennbar bleibt.

Da Helper-Methoden keine direkte Schnittstelle der Klasse darstellen,
befinden sie sich bewusst am Ende der Datei.
Dadurch stehen die wichtigen Funktionen einer Klasse immer im sichtbaren Hauptbereich.

---
