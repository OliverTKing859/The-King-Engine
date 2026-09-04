---
Datum: 01.09.2026
Siehe auch:
  - "[[API/Obsidian/TKI/Ticket System/Vorlagen/Normal Ticket]]"
  - "[[API/Obsidian/TKI/Ticket System/Vorlagen/Fixed Ticket]]"
  - "[[API/Obsidian/TKI/Ticket System/Vorlagen/Refining Ticket]]"
Tags:
  - TKI
  - Agency
  - Ticket
  - System
---

# 🎫 TKI – Ticket System

> Das Ticket System ist die standardisierte Auftragsschnittstelle zwischen Entwickler, TKI und Agency.

---

## 🧠 Was ist ein Ticket?

Ein Ticket ist eine Mischung aus:

* 📝 **Prompt** – liefert den notwendigen Kontext
    
* 📋 **Auftrag** – beschreibt, was umgesetzt werden soll
    
* 🎫 **Issue** – besitzt Priorität, Größe und Status
    

Das Ticket ist jedoch **kein Prompt für ein einzelnes LLM**.

Es ist der Auftrag an **TKI**.

TKI entscheidet anschließend, wie dieser Auftrag innerhalb der Agency bearbeitet wird.

> **Der Entwickler beschreibt das Ziel. TKI organisiert die Bearbeitung. Die Modelle führen definierte Aufgaben aus.**

---

## 🎯 Zweck

Das Ticket System schafft eine gemeinsame Sprache zwischen:

```mermaid
flowchart LR
    D["👤 Entwickler"]
    T["🎫 Ticket"]
    TKI["🤖 TKI"]
    A["🏢 Agency"]
    M["🧠 Modelle"]
    TKE["⚙️ TKE"]

    D --> T
    T --> TKI
    TKI --> A
    A --> M
    M --> TKE
```

Dadurch muss der Entwickler nicht für jede Aufgabe erneut erklären:

* was TKE ist
    
* welche Architektur verwendet wird
    
* welche Regeln gelten
    
* welche Modelle welche Aufgaben übernehmen
    
* wie eine Aufgabe bearbeitet werden soll
    

Diese Informationen gehören in die übergeordneten TKI-Dokumentationen.

Das Ticket beschreibt hauptsächlich den **konkreten Auftrag**.

---

## 🧱 Aufbau

Ein Ticket besteht grundsätzlich aus:

```text
Ticket
├── Header
├── Data
├── Info
├── Goal
└── Addition
```

Nicht jeder Ticket-Typ besitzt exakt dieselben Felder.

Die konkrete Struktur wird deshalb durch die jeweilige Ticket-Spezifikation definiert.

---

## 🗂️ Ticket-Typen

TKI unterscheidet aktuell drei grundlegende Ticket-Typen:

|Typ|Zweck|
|---|---|
|🛠️ Normal Ticket|Neue Funktion oder normale Änderung|
|🐛 Fixed Ticket|Fehlerbehebung|
|✨ Refining Ticket|Verbesserung einer bereits funktionierenden Lösung|

Die einzelnen Spezifikationen befinden sich in separaten Dokumenten:

* [[API/Obsidian/TKI/Ticket System/Vorlagen/Normal Ticket]]
    
* [[API/Obsidian/TKI/Ticket System/Vorlagen/Fixed Ticket]]
    
* [[API/Obsidian/TKI/Ticket System/Vorlagen/Refining Ticket]]
    

Das System kann später um weitere Ticket-Typen erweitert werden, ohne die grundlegende Struktur des Ticket Systems zu verändern.

---

## 📏 Größe

Die Größe beschreibt den **Umfang und die Komplexität** einer Aufgabe.

|Größe|Bedeutung|Beispiel|
|---|---|---|
|`XS`|Sehr kleine Aufgabe|Methode überarbeiten|
|`S`|Kleine Aufgabe|Klasse überarbeiten|
|`M`|Normale Aufgabe|Neue Klasse erstellen|
|`L`|Größere Aufgabe|Mehrere Klassen / Interfaces|
|`XL`|Große Aufgabe|Änderungen über mehrere Bereiche|
|`XXL`|Sehr große Aufgabe|Größerer Refactor oder neue Schicht|

Die Größe bestimmt **nicht direkt**, wie viele Modelle oder Agency-Ressourcen verwendet werden.

Sie dient TKI als Orientierung für die Planung.

> Eine große Aufgabe kann mehrere Sub-Agencies benötigen. Eine kleine Aufgabe kann möglicherweise von einem einzelnen Worker bearbeitet werden.

Sehr große Vorhaben sollten nach Möglichkeit in mehrere miteinander verbundene Tickets aufgeteilt werden.

---

## 🚦 Priorität

Die Priorität beschreibt die Wichtigkeit einer Aufgabe.

|Priorität|Bedeutung|
|---|---|
|`1`|Keine Dringlichkeit|
|`2`|Kann nebenbei bearbeitet werden|
|`3`|Normale Priorität|
|`4`|Höhere Priorität|
|`5`|Wichtig / sollte als Nächstes behandelt werden|

Die Priorität allein bestimmt nicht zwingend die Bearbeitungsreihenfolge.

TKI kann zusätzlich berücksichtigen:

* Abhängigkeiten
    
* Blockierungen
    
* aktuelle Entwicklungsphase
    
* technische Voraussetzungen
    
* andere aktive Tickets
    

---

## 📂 Ticket Status

Der **Ticketstatus wird durch die Ablage des Tickets bestimmt**.

Das Ticket System verwendet dafür grundsätzlich zwei Zustände:

```
Ticket System
│
├── Open/
│   └── Aktive Tickets
│
└── Closed/
    └── Abgeschlossene Tickets
```

### 🟢 Open

`Open/` enthält Tickets, die aktuell **offene und zu bearbeitende Aufträge** darstellen.

Tickets in diesem Ordner:

* dürfen von TKI und Agency als aktive Aufgaben erkannt werden
    
* können analysiert und bearbeitet werden
    
* können während der Bearbeitung aktualisiert werden
    
* enthalten den aktuellen Bearbeitungsstand und das Ergebnis
    

Der `Open/`-Ordner ist damit die **aktive Arbeitsmenge des Ticket Systems**.

> **Ein Ticket in** `**Open/**` **ist ein Auftrag.**

---

### 🔴 Closed

`Closed/` enthält Tickets, deren Auftrag **vollständig abgeschlossen** wurde.

Ein geschlossenes Ticket ist:

* keine aktive Aufgabe mehr
    
* nicht erneut zu bearbeiten
    
* nicht Bestandteil der normalen aktiven Ticket-Erkennung
    
* primär Dokumentations- und Historienmaterial
    

TKI und Agency sollen `Closed/` bei der Suche nach neuen oder offenen Aufgaben **nicht als aktive Arbeitsquelle scannen**.

Ein geschlossenes Ticket darf jedoch gelesen werden, wenn es ausdrücklich als **Referenz, Kontext oder Dokumentation** benötigt wird.

> **Ein Ticket in** `**Closed/**` **ist Dokumentation, kein Auftrag.**

---

### 🔒 Geschlossene Tickets bleiben geschlossen

Ein abgeschlossenes Ticket soll grundsätzlich **nicht wiederverwendet oder kopiert werden, um eine neue Aufgabe zu erzeugen**.

Wenn aus einem abgeschlossenen Ticket eine neue Aufgabe entsteht, wird ein **neues Ticket** erstellt.

Beispielsweise:

```
Closed/
└── TKT-0001.md
        │
        │ neue Aufgabe
        ▼
Open/
└── TKT-0002.md
```

Das neue Ticket kann bei Bedarf auf das ursprüngliche Ticket verweisen.

Dadurch bleiben:

* ursprünglicher Auftrag
    
* ursprüngliches Ergebnis
    
* neue Aufgabe
    

klar voneinander getrennt.

---

## 🔄 Ticket Workflow

Ein Ticket besitzt einen einfachen äußeren Lebenszyklus:

```mermaid
flowchart LR
    O["🟢 Open"]
    W["⚙️ Bearbeitung durch TKI / Agency"]
    C["🔴 Closed"]

    O --> W
    W --> C
```

Dabei gilt:

> **Das Ticket selbst ist das zentrale Arbeitsdokument.**

Während der Bearbeitung werden relevante Informationen, Ergebnisse, Prüfungen und Abschlussinformationen **im selben Ticket** dokumentiert.

Nach erfolgreicher Bearbeitung wird **dieses Ticket** nach `Closed/` verschoben.

### Beispiel

```
Open/
└── TKT-0001.md

        ↓
   Analyse
        ↓
   Planung
        ↓
   Ausführung
        ↓
   Tests / Review
        ↓
   Ergebnis im Ticket dokumentieren
        ↓
   Ticket verschieben

Closed/
└── TKT-0001.md
```

### Kein Duplikat

Folgender Workflow ist **nicht vorgesehen**:

```
Open/
└── TKT-0001.md

        ↓
Bearbeitung

Open/
└── TKT-0001 (Open) - Summary.md
```

Ein zusätzliches Dokument darf nur erstellt werden, wenn dies ausdrücklich erforderlich oder vom Auftrag vorgesehen ist.

Das Ticket selbst bleibt jedoch das **kanonische Arbeits- und Abschlussdokument des Auftrags**.

## ⚙️ Interne Bearbeitungsphasen

Der Status `Open` oder `Closed` darf nicht mit den internen Bearbeitungsphasen der Agency verwechselt werden.

Während ein Ticket `Open` ist, kann die Agency beispielsweise folgende Phasen durchlaufen:

```mermaid
flowchart LR
    A["🔎 Analysis"]
    P["📐 Planning"]
    E["⚙️ Execution"]
    T["🧪 Testing"]
    R["🔍 Review"]
    D["✅ Completion"]

    A --> P
    P --> E
    E --> T
    T --> R
    R --> D
```

Diese Phasen sind **interne Arbeitsprozesse**.

Sie stellen keine zusätzlichen Ticketstatus dar.

Somit gilt:

```
Ticketstatus:
Open → Closed

Interne Bearbeitung:
Analysis → Planning → Execution → Testing → Review → Completion
```

Ein Ticket bleibt während der gesamten Bearbeitung in `Open/`.

Erst wenn die Bearbeitung erfolgreich abgeschlossen und die Definition of Done erfüllt wurde, wird es nach `Closed/` verschoben.

---

## 🔄 Ticket Lifecycle

Ein Ticket durchläuft grundsätzlich mehrere Phasen:

```mermaid
flowchart LR
    C["📝 Created"]
    A["🔎 Analysis"]
    P["📐 Planning"]
    E["⚙️ Execution"]
    B["🧪 Build / Tests"]
    R["🔍 Review"]
    F["🔧 Fixed"]
    RF["✨ Refining"]
    D["✅ Done"]

    C --> A
    A --> P
    P --> E
    E --> B
    B --> R

    R -->|Fehler| F
    F --> B

    R -->|Verbesserung möglich| RF
    RF --> B

    R -->|Erfolgreich| D
```

Nicht jedes Ticket muss jede Phase in gleicher Form durchlaufen.

Die konkrete Bearbeitung wird durch TKI und die jeweiligen Regeln bestimmt.

---

## 🏢 Ticket und Agency

TKI verwendet die Informationen eines Tickets, um die Bearbeitung zu planen.

Dabei kann TKI beispielsweise bestimmen:

* welche Rolle benötigt wird
    
* welches Modell geeignet ist
    
* ob mehrere Modelle benötigt werden
    
* ob eine Sub-Agency sinnvoll ist
    
* ob zuerst analysiert werden muss
    
* ob ein Plan erforderlich ist
    
* welche Tests durchgeführt werden müssen
    
* ob anschließend ein Review notwendig ist
    

Das Ticket selbst schreibt **nicht vor, welches LLM verwendet werden muss**.

Das `Wie` der Bearbeitung gehört zur Verantwortung von TKI und Agency.

---

## 🛡️ Ticket als Vertrag

Ein Ticket stellt einen gemeinsamen Vertrag über den gewünschten Zustand dar.

```mermaid
flowchart TD
    T["🎫 Ticket"]

    T --> C["📚 Kontext"]
    T --> A["📋 Aufgabe"]
    T --> R["🔗 Referenzen"]
    T --> G["🎯 Ziel"]

    C --> O["⚙️ Umsetzung"]
    A --> O
    R --> O
    G --> O

    O --> D["✅ Erwarteter Zustand"]
```

Der entscheidende Punkt ist das **Ziel**.

TKI soll nicht einfach möglichst viel Code erzeugen.

TKI soll den im Ticket beschriebenen Zielzustand erreichen.

---

## ✅ Definition of Done

Ein Ticket gilt als abgeschlossen, wenn:

* die Aufgabe umgesetzt wurde
    
* das definierte Ziel erreicht wurde
    
* der Code erfolgreich baut
    
* relevante Tests erfolgreich sind
    
* keine bekannten Fehler aus der Bearbeitung offen sind
    
* die Änderung mit den TKI- und TKE-Regeln vereinbar ist
    
* ein Review erfolgreich abgeschlossen wurde
    

Je nach Ticket-Typ können zusätzliche Anforderungen gelten.

Erst wenn die für das jeweilige Ticket erforderliche Definition of Done erfüllt ist, darf das Ticket als abgeschlossen behandelt und nach `Closed/` verschoben werden.

---

## 📝 Abschluss eines Tickets

Beim Abschluss soll das Ticket selbst den relevanten Abschlusszustand dokumentieren.

Dazu können insbesondere gehören:

```
Ergebnis
- Was wurde umgesetzt?

Änderungen
- Welche relevanten Änderungen wurden vorgenommen?

Validierung
- Welche Tests / Builds / Reviews wurden durchgeführt?

Status
- Auftrag erfolgreich abgeschlossen
```

Die genaue Form der Abschlussdokumentation kann durch TKI-Regeln oder die jeweilige Ticket-Vorlage weiter spezifiziert werden.

Wichtig ist:

> **Das Ergebnis gehört zum Ticket und nicht zu einem ersatzweisen neuen Ticket-Dokument.**

---

## 🔗 Neue Aufgaben aus abgeschlossenen Tickets

Wenn während oder nach der Bearbeitung eines Tickets eine weitere Aufgabe erkannt wird, wird dafür ein neues Ticket erstellt.

Beispiel:

```
TKT-0001
└── ursprünglicher Auftrag
        ↓
     abgeschlossen
        ↓
TKT-0002
└── daraus entstandene neue Aufgabe
```

Das neue Ticket kann das alte Ticket als Referenz verwenden.

Dadurch entsteht eine nachvollziehbare Historie, ohne den abgeschlossenen Auftrag erneut als aktive Aufgabe zu behandeln.

---

## 📈 Erweiterbarkeit

Das Ticket System ist bewusst offen für weitere Ticket-Typen.

Beispielsweise könnten später hinzukommen:

```text
🏗️ Refactoring Ticket
📚 Documentation Ticket
🧪 Testing Ticket
🔬 Research Ticket
```

Neue Ticket-Typen werden jeweils als eigene Markdown-Dokumente definiert.

Das Hauptdokument bleibt dadurch die zentrale Übersicht des Systems.

---

## 🧱 Grundprinzip

> **Ein Ticket ist der gemeinsame Auftrag zwischen Entwickler und TKI darüber, was erreicht werden soll.**

> **Das Ticket beschreibt das Was. TKI organisiert das Wie.**

> `**Open/**` **enthält aktive Aufträge.** `**Closed/**` **enthält abgeschlossene Dokumentation.**

> **Das Ticket selbst ist das kanonische Arbeits- und Abschlussdokument.**

> **Ein abgeschlossener Auftrag wird nicht als neuer Auftrag kopiert. Eine neue Aufgabe erhält ein neues Ticket.**

> **Ticketstatus und interne Agency-Bearbeitungsphasen sind voneinander getrennt.**

---
