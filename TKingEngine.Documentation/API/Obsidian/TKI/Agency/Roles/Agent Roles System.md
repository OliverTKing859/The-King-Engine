---
Datum: 02.09.2026
Siehe auch:
  - "[[The King's Intelligents]]"
  - "[[Agent Roles System]]"
  - "[[Agent Rules System]]"
  - "[[TKE Agency Context]]"
  - "[[TKI Agency Context]]"
  - "[[Ticket System]]"
  - "[[Analyst]]"
  - "[[Architect]]"
  - "[[Auditor]]"
  - "[[Coder]]"
  - "[[Debugger]]"
  - "[[Documentarist]]"
  - "[[Performance]]"
  - "[[Researcher]]"
  - "[[Reviewer]]"
  - "[[Tester]]"
Tags:
  - TKI
  - Agency
  - Role
---

# 🧩 Agency Role System

Das **Agency Role System** definiert, was eine Role innerhalb der TKI Agency ist, wie Roles strukturiert sind, welche Verantwortung und Grenzen sie besitzen und wie sie miteinander sowie mit dem TKI-System zusammenarbeiten.

Eine Role beschreibt dabei eine **Tätigkeit und deren Verantwortung** innerhalb der Agency. Sie beschreibt nicht das konkrete Modell, welches diese Tätigkeit ausführt.

> **Role ≠ Model**

Ein Model ist die ausführende Intelligenz.  

Eine Role definiert die Aufgabe, Verantwortung und Grenzen, innerhalb derer diese Intelligenz arbeitet.

---

## 🎭 Was ist eine Role?

Eine **Role** ist eine definierte Tätigkeit innerhalb der Agency mit einem bestimmten Zweck, Verantwortungsbereich und festgelegten Grenzen.

Eine Role bestimmt:

* welche Aufgabe sie erfüllt
    
* welche Verantwortung sie trägt
    
* welche Informationen sie benötigt
    
* welche Ergebnisse sie liefern soll
    
* welche Aktionen sie durchführen darf
    
* welche Aktionen außerhalb ihrer Verantwortung liegen
    
* mit welchen anderen Roles sie zusammenarbeiten kann
    

Eine Role ist damit eine **Verantwortungseinheit** der Agency.

Sie ist weder an ein bestimmtes LLM noch an einen bestimmten Anbieter gebunden.

Beispielsweise bedeutet:

```text
Role: Coder
```

nicht:

```text
Coder = Claude
```

sondern:

```text
Coder = Verantwortung für die Implementierung
```

Welches Model diese Role ausführt, wird unabhängig vom Role System durch die Agency bestimmt.

---

## 🏗️ Rollenstruktur

Jede Role folgt einer gemeinsamen Struktur.

```mermaid
flowchart TD
    R[Role]

    R --> P[Purpose]
    R --> V[Responsibilities]
    R --> B[Rights & Boundaries]
    R --> I[Input]
    R --> O[Output]

    P --> V
    V --> B
    I --> R
    R --> O
```

### Purpose

Beschreibt den **Zweck der Role**.

Die zentrale Frage lautet:

> Warum existiert diese Role?

Der Purpose definiert den grundlegenden Tätigkeitsbereich, ohne bereits konkrete Implementierungsdetails vorzugeben.

---

### Responsibilities

Beschreibt die **Verantwortung der Role**.

Dazu gehört, welche Aufgaben innerhalb des definierten Tätigkeitsbereichs liegen und welches Ergebnis von der Role erwartet wird.

Eine Role soll Verantwortung übernehmen, aber nicht automatisch Verantwortung anderer Roles übernehmen.

---

### Rights & Boundaries

Definiert die **Handlungsrechte und Grenzen** einer Role.

Rights beschreiben:

* was die Role selbstständig tun darf
    
* welche Informationen sie verwenden darf
    
* welche Entscheidungen innerhalb ihrer Verantwortung liegen
    

Boundaries beschreiben:

* was die Role nicht tun darf
    
* welche Entscheidungen außerhalb ihrer Verantwortung liegen
    
* wann eine andere Role oder der Developer benötigt wird
    

Die Grenzen einer Role sind dabei genauso wichtig wie ihre Fähigkeiten.

---

### Input

Definiert die Informationen, die eine Role benötigt, um ihre Aufgabe sinnvoll auszuführen.

Mögliche Inputs sind beispielsweise:

* Ticket
    
* TKI Context
    
* TKE Context
    
* Agency Rules
    
* Ergebnisse anderer Roles
    
* Quellcode
    
* Dokumentation
    
* Tests
    
* Research-Ergebnisse
    
* Build- oder Laufzeitinformationen
    

Eine Role soll nicht unnötig Informationen erhalten, die für ihre Aufgabe irrelevant sind.

---

### Output

Definiert das Ergebnis, welches eine Role an die Agency zurückgibt.

Der Output muss so strukturiert sein, dass andere Roles oder TKI damit weiterarbeiten können.

Je nach Role kann der Output beispielsweise sein:

* Analyse
    
* Architekturvorschlag
    
* Implementierung
    
* Fehlerursache
    
* Rechercheergebnis
    
* Dokumentationsänderung
    
* Review
    
* Audit-Ergebnis
    

Ein Output ist dabei keine automatische Freigabe für weitere Aktionen. Die Agency entscheidet anhand des Workflows und der geltenden Regeln, wie mit dem Ergebnis weiterverfahren wird.

---

# ⚖️ Zweck & Verantwortung

Roles existieren, um die Arbeit der Agency in **klar voneinander abgegrenzte Verantwortungsbereiche** aufzuteilen.

Dadurch soll verhindert werden, dass ein einzelnes Model gleichzeitig:

* analysiert
    
* Architekturentscheidungen trifft
    
* implementiert
    
* seine eigene Arbeit bewertet
    
* Regeln kontrolliert
    
* Dokumentation verändert
    

und dabei seine eigenen Entscheidungen kontrolliert.

Stattdessen wird Verantwortung auf mehrere Roles verteilt.

```mermaid
flowchart LR
    A[Analyse] --> B[Planung]
    B --> C[Implementierung]
    C --> D[Prüfung]
    D --> E[Abschluss]

    D -->|Fehler| F[Debugging]
    F --> C
```

Diese Trennung ermöglicht es der Agency, Aufgaben gezielt an die passende Role zu delegieren.

Eine Role soll dabei **ihre eigene Verantwortung erfüllen**, aber nicht versuchen, die gesamte Agency zu kontrollieren.

---

# 🔐 Rechte & Grenzen

Die Agency arbeitet nach dem Prinzip:

> **Eine Role darf innerhalb ihrer Verantwortung handeln, aber nicht außerhalb ihrer definierten Grenzen.**

Eine Role darf insbesondere nicht aufgrund eigener Einschätzung:

* die TKE-Architektur grundlegend neu definieren
    
* TKI Rules außer Kraft setzen
    
* Agency Rules verändern
    
* die Verantwortung des Developers übernehmen
    
* ihre eigenen Rechte erweitern
    
* andere Roles dauerhaft umdefinieren
    
* den definierten Workflow eigenmächtig umgehen
    
* aus einer Aufgabe eine grundsätzlich andere Aufgabe machen
    

Insbesondere gilt:

> **Autonomie bedeutet nicht uneingeschränkte Entscheidungsfreiheit.**

Die Agency soll selbstständig arbeiten können, aber ausschließlich innerhalb des Systems, das durch TKI, Agency Rules, Tickets und die Autorität des Developers definiert wird.

---

# 📥 Input & 📤 Output

Roles arbeiten nicht isoliert.

Sie erhalten einen definierten Kontext und erzeugen daraus ein Ergebnis, das wiederum als Input für andere Roles dienen kann.

```mermaid
flowchart LR
    T[Ticket] --> R1[Role]
    C[Context] --> R1
    U[Rules] --> R1

    R1 --> O[Role Output]

    O --> R2[Next Role]
    O --> A[Agency State]
```

Der Input einer Role kann dabei sowohl aus dem ursprünglichen Ticket als auch aus den Ergebnissen vorheriger Roles entstehen.

Beispiel:

```text
Ticket
   ↓
Analyst
   ↓
Analysis
   ↓
Architect
   ↓
Architecture Plan
   ↓
Coder
   ↓
Implementation
   ↓
Reviewer
```

Eine Role soll ihre Ergebnisse so liefern, dass nachfolgende Roles darauf aufbauen können.

---

# 🔄 Zusammenspiel der Roles

Roles bilden gemeinsam einen **Arbeitsablauf**, keine starre Pipeline.

Nicht jedes Ticket benötigt jede Role.

Die Agency entscheidet anhand von:

* Ticket Type
    
* Ticket Size
    
* Aufgabe
    
* Komplexität
    
* benötigtem Wissen
    
* Risiko
    
* Fehlerzustand
    
* erforderlicher Kontrolle
    

welche Roles benötigt werden.

Ein kleines Ticket kann beispielsweise nur wenige Roles benötigen:

```text
Analyst → Coder → Reviewer
```

Ein komplexes Architektur-Ticket kann dagegen mehrere Roles benötigen:

```text
Analyst
   ↓
Researcher
   ↓
Architect
   ↓
Coder
   ↓
Reviewer
   ↓
Auditor
   ↓
Documentarist
```

Bei einem Fehler kann der Ablauf beispielsweise erweitert werden:

```text
Reviewer
   ↓
Failure
   ↓
Debugger
   ↓
Coder
   ↓
Tester
   ↓
Reviewer
```

Roles können dabei sowohl **sequenziell als auch parallel** eingesetzt werden, sofern dies durch das Ticket und die Agency Rules erlaubt ist.

---

# 🧠 Role ≠ Model

Das Role System trennt bewusst zwischen **Verantwortung** und **Ausführung**.

```mermaid
flowchart TD
    R[Role Definition]

    R --> RP[Purpose]
    R --> RR[Responsibilities]
    R --> RB[Rights & Boundaries]
    R --> RI[Input / Output]

    M[Model] --> E[Execution]

    R --> E
    M --> E

    E --> O[Result]
```

Eine Role kann von unterschiedlichen Models ausgeführt werden.

Beispielsweise kann die Agency abhängig von Aufgabe, Kontext oder Verfügbarkeit unterschiedliche Models für dieselbe Role einsetzen.

```text
Analyst
   ├── Model A
   ├── Model B
   └── Model C
```

Die Definition der Role bleibt dabei unverändert.

Damit bleibt die Agency **modelunabhängig**.

Das verhindert insbesondere, dass die Architektur der Agency von einem bestimmten Anbieter oder Modell abhängig wird.

---

# 🔗 Verhältnis zum TKI System

Das Agency Role System ist kein eigenständiges System außerhalb von TKI.

Es ist ein Bestandteil der **TKI Agency-Struktur**.

```mermaid
flowchart TD
    D[Developer]

    TKI[TKI]
    C[TKI Context]
    TS[Ticket System]
    AR[Agency Rules]
    RS[Agency Role System]

    D --> TKI

    TKI --> C
    TKI --> TS
    TKI --> AR
    TKI --> RS

    RS --> A[Agency Execution]
    TS --> A
    AR --> A
    C --> A
```

### TKI Context

Der **TKI Context** beschreibt die grundlegende Identität, Aufgabe, Architektur und Philosophie von TKI.

Roles arbeiten innerhalb dieses Kontextes.

Eine Role darf den TKI Context nicht eigenmächtig redefinieren.

---

### Ticket System

Das **Ticket System** definiert den konkreten Auftrag.

Das Ticket bestimmt unter anderem:

* was bearbeitet werden soll
    
* welcher Kontext relevant ist
    
* welches Ziel erreicht werden soll
    
* welche Größe und Priorität vorliegt
    
* welcher Ticket Type verwendet wird
    

Roles führen Aufgaben auf Grundlage des Tickets aus.

---

### Agency Rules

Die **Agency Rules** definieren verbindliche Regeln für das Verhalten der Agency.

Roles müssen diese Regeln einhalten.

Die Rights & Boundaries einer Role dürfen daher niemals als Möglichkeit verstanden werden, Agency Rules zu umgehen.

Es gilt:

```text
TKI Rules
   ↓
Agency Rules
   ↓
Role Boundaries
   ↓
Role Execution
```

Eine Role kann innerhalb ihrer Rechte autonom handeln, aber niemals über den übergeordneten Regeln stehen.

---

### Agency

Die **Agency** ist die ausführende Umgebung, welche Roles orchestriert.

Sie entscheidet unter anderem:

* welche Role benötigt wird
    
* wann eine Role aktiviert wird
    
* welches Model die Role ausführt
    
* welche Inputs übergeben werden
    
* wie Outputs weiterverarbeitet werden
    
* wann weitere Roles benötigt werden
    
* wann ein Ticket abgeschlossen werden kann
    

Das Role System definiert dabei **was die Roles sind**.

Die Agency definiert **wie sie eingesetzt werden**.

---

# 👑 Developer Authority

Über dem gesamten System steht der **Developer als Architect und höchste Autorität**.

Die Agency besitzt keine eigene Autorität über das Projekt.

```mermaid
flowchart TD
    D[Developer / Architect]

    D --> TKI[TKI]
    TKI --> A[Agency]
    A --> R[Roles]
    R --> M[Models]

    D -. Authority .-> TKI
    TKI -. Rules & Context .-> A
    A -. Role Assignment .-> R
    R -. Execution .-> M
```

Der Developer bestimmt:

* Vision
    
* Richtung
    
* grundlegende Architektur
    
* Philosophie
    
* endgültige Entscheidungen
    
* Grenzen der Agency
    

TKI organisiert und kontrolliert die Intelligenz.

Die Agency organisiert die Ausführung.

Roles übernehmen definierte Verantwortungsbereiche.

Models führen diese Verantwortungsbereiche aus.

> **Der Developer bestimmt die Richtung.  
> TKI organisiert die Intelligenz.  
> Die Agency orchestriert die Arbeit.  
> Roles definieren Verantwortung.  
> Models führen definierte Aufgaben aus.**

---

# 🧩 Core Principle

Das Agency Role System folgt damit einem einfachen Grundprinzip:

> **Eine Role definiert Verantwortung, nicht Intelligenz.**

Roles sollen die Agency in klar abgegrenzte Tätigkeitsbereiche aufteilen und dadurch kontrollierte Autonomie ermöglichen.

Eine Role darf selbstständig innerhalb ihrer definierten Verantwortung handeln.

Sie darf jedoch weder ihre eigenen Grenzen verändern noch die übergeordneten Regeln und Entscheidungen von TKI oder dem Developer ersetzen.

Die konkreten Roles werden in separaten Dokumenten definiert.

Aktuell vorgesehene Core Roles:

```text
Analyst
Architect
Coder
Auditor
Debugger
Documentarist
Researcher
Reviewer
```

Weitere Roles wie **Tester** oder **Performance** können unabhängig davon ergänzt werden, ohne das grundlegende Role System verändern zu müssen.

---
