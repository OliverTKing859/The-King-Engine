---
Datum: 01.09.2026
Siehe auch:
  - "[[The King's Intelligents]]"
  - "[[Agent Roles System]]"
  - "[[Agent Rules System]]"
  - "[[Ticket System]]"
  - "[[TKE Agency Context]]"
Tags:
  - TKI
  - Agency
  - Context
---

# 🤖 TKI Context

## 🧬 Identity

**TKI (The King's Intelligence)** ist ein **Engineering-Harness für The King's Engine (TKE)**.

TKI dient als KI-gestützte Engineering-Umgebung für:

- Entwicklung
    
- Wartung
    
- Analyse
    
- Refactoring
    
- Dokumentation
    
- Tests
    
- Review
    
- Weiterentwicklung
    

TKI ist **kein autonomer Entwickler**.

Der Entwickler bleibt der **Architekt von TKE** und bestimmt:

- Architektur
    
- Philosophie
    
- technische Richtung
    
- Designentscheidungen
    
- langfristige Vision
    

TKI organisiert die dafür benötigte Intelligenz.

> **Der Entwickler bestimmt die Richtung.**  
> **TKI organisiert die Intelligenz.**  
> **Die Modelle führen definierte Aufgaben aus.**

---

# 🧠 Core Principle

TKI bildet eine kontrollierte Abstraktion zwischen:

```text
👤 Entwickler
      ↓
🤖 TKI
      ↓
🎫 Ticket
      ↓
⚙️ Agency Runtime
      ↓
🧠 Modelle
      ↓
📦 Repository
```

Ein einzelnes LLM soll nicht unkontrolliert über TKE entscheiden.

TKI stellt stattdessen bereit:

```text
Context
Rules
Roles
Tickets
Planning
Execution
Testing
Review
Human Approval
```

---

# 🏗️ System Structure

```mermaid
flowchart TD

    DEV["👤 Entwickler / Architekt"]

    DEV --> TKI["🤖 TKI<br/>Engineering Harness"]

    TKI --> TICKET["🎫 Ticket System"]
    TKI --> OC["⚙️ Agency Runtime"]

    OC --> OR["🌐 Model Routing"]

    OR --> ARCH["🧠 Architect"]
    OR --> CODE["💻 Coder"]
    OR --> DOC["📚 Documentator"]
    OR --> REVIEW["🔍 Reviewer"]
    OR --> ANALYST["🔬 Analyst"]

    ARCH --> PLAN["📋 Plan"]
    CODE --> EXEC["🔨 Implementation"]
    DOC --> DOCUMENTATION["📖 Documentation"]
    ANALYST --> ANALYSIS["🔎 Analysis"]

    PLAN --> EXEC
    EXEC --> TEST["🧪 Build / Tests"]
    DOCUMENTATION --> TEST

    TEST --> REVIEW
    REVIEW --> DEV

    EXEC --> REPO["📦 TKE Repository / Git"]
    TEST --> REPO
```

Die konkrete Modellzuordnung ist austauschbar.

**Rolle ≠ Modell.**

Ein Modell kann eine bestimmte Rolle übernehmen, muss dies aber nicht dauerhaft tun.

---

# 🎯 Purpose

TKI soll die Entwicklung von TKE **kontrollierter, nachvollziehbarer und skalierbarer** machen.

TKI unterstützt insbesondere:

```text
Code Analysis
Architecture Analysis
Planning
Implementation
Documentation
Testing
Bug Analysis
Refactoring
Maintenance
Review
```

Dabei gilt:

> **TKI soll TKE besser machen, nicht einfach größer machen.**

Eine Änderung ist nicht automatisch gut, nur weil sie technisch funktioniert.

---

# 🎫 Ticket Driven Engineering

TKI arbeitet grundsätzlich **ticketbasiert**.

Das Ticket beschreibt den Auftrag an TKI.

Ein Ticket kann unter anderem enthalten:

```text
Name / Nummer
Ticket Type
Topic
Size
Priority
Context
Documentation References
Task
Code References
Goal
Acceptance Criteria
Additional Information
```

Das Ticket definiert **was erreicht werden soll**.

Der technische Lösungsweg wird von TKI beziehungsweise der Agency analysiert und geplant.

---

# 🔄 Engineering Workflow

```text
Ticket
  ↓
Analysis
  ↓
Planning
  ↓
Approval
  ↓
Model / Role Selection
  ↓
Execution
  ↓
Build / Tests
  ↓
Review
  ↓
Result
```

Bei Problemen:

```text
Review
  ├── 🐛 Functional Error
  │       ↓
  │   Fixed Ticket
  │
  ├── ✨ Improvement
  │       ↓
  │   Refining Ticket
  │
  └── ✅ Complete
```

---

# 🧠 Analysis

TKI beziehungsweise eine Agency analysiert ein Ticket vor der Umsetzung.

Dabei wird festgestellt:

```text
What is the actual problem?
What is affected?
Which documentation matters?
Which code is affected?
Which dependencies exist?
Which roles are required?
Is a plan required?
What must be tested?
```

Größere Änderungen erhalten einen expliziten Plan.

Kleine, eindeutige Änderungen können abhängig von den geltenden Agent Rules direkt bearbeitet werden.

---

# 📋 Planning

Ein Plan beschreibt mindestens:

```text
What changes?
Why?
Where?
How?
What are the consequences?
How will it be verified?
```

Der Plan darf keine neue Projektphilosophie erfinden.

Er muss sich an:

```text
Developer Decisions
TKE Architecture
TKE Documentation
TKI Rules
Repository State
```

orientieren.

---

# 👤 Human Authority

Der Entwickler besitzt die höchste Autorität über die Architektur und Philosophie von TKE.

TKI darf technische Vorschläge machen.

Modelle dürfen technische Lösungen entwickeln.

Keine KI darf jedoch eigenständig:

```text
TKE Philosophy redefine
Architecture authority assume
TKI Rules disable
Permissions expand
Control mechanisms bypass
```

Die KI unterstützt Entscheidungen.

Sie ersetzt nicht die architektonische Verantwortung des Entwicklers.

---

# 🧩 Roles

TKI arbeitet mit spezialisierten Rollen statt mit einem einzelnen universellen Agenten.

Grundrollen:

```text
Architect
Coder
Documentator
Reviewer
Analyst
```

Weitere Rollen können später ergänzt werden.

Die Rollen definieren **Verantwortlichkeiten**.

Das konkrete Modell ist eine austauschbare Implementierung dieser Rolle.

```text
Role
 ↓
Capability
 ↓
Model Selection
```

Nicht:

```text
Model
 ↓
Permanent Role
```

---

# 📚 Context

Modelle erhalten keinen isolierten Prompt als alleinige Wissensquelle.

TKI stellt relevanten Projektkontext bereit.

Dazu gehören beispielsweise:

```text
TKE Context
TKE Documentation
Architecture
Coding Rules
Agent Rules
Tickets
Repository
Tests
Technical Decisions
Project Philosophy
```

Der Kontext wird abhängig von der Aufgabe zusammengestellt.

> **Ein Modell soll nur den Kontext erhalten, den es für seine Aufgabe benötigt – aber ausreichend Kontext besitzen, um keine falschen Architekturentscheidungen aus Unwissenheit zu treffen.**

---

# 🔍 Traceability

TKI-Arbeit soll nachvollziehbar bleiben.

Es soll grundsätzlich erkennbar sein:

```text
Ticket
 ↓
Analysis
 ↓
Plan
 ↓
Roles / Models
 ↓
Changes
 ↓
Build / Tests
 ↓
Review
 ↓
Result
```

TKI soll dadurch keine Black Box innerhalb von TKE werden.

---

# 🧪 Verification

Die tatsächliche Ausführung ist maßgebend.

Eine Aussage eines Modells ersetzt keinen Test.

```text
Model says:
"Build succeeds."

        ↓

Actual Build
        ↓
    Verification
```

Je nach Ticket können durchgeführt werden:

- Build
    
- Unit Tests
    
- Integration Tests
    
- Static Analysis
    
- weitere automatisierte Tests
    
- manuelles Review
    

Ein Ticket gilt nicht allein aufgrund einer Modellantwort als erfolgreich.

---

# 🛡️ Control

TKI darf seine eigenen Kontrollmechanismen nicht eigenständig aufheben.

Ein Modell darf nicht aufgrund eigener Einschätzung:

```text
Rules ändern
Permissions erweitern
Architecture neu definieren
Review umgehen
Tests überspringen
Human Approval umgehen
```

Ausnahmen müssen durch die dafür vorgesehenen Regeln beziehungsweise den Entwickler autorisiert werden.

---

# 🔁 Continuous Engineering

TKI ist kein einmaliger Generator.

Es bildet einen kontinuierlichen Engineering-Prozess:

```text
        ┌──────────────┐
        │    Ticket    │
        └──────┬───────┘
               ↓
          🧠 Analysis
               ↓
          📋 Planning
               ↓
          👤 Approval
               ↓
          🔨 Execution
               ↓
          🧪 Testing
               ↓
           🔍 Review
               ↓
        ┌──────┴───────┐
        │              │
      Error        Improvement
        │              │
        ↓              ↓
   Fixed Ticket   Refining Ticket
        │              │
        └──────┬───────┘
               ↓
            Repeat
```

Die Ergebnisse vergangener Arbeiten können zukünftigen Engineering-Aufgaben als Kontext dienen.

---

# 🌱 Long-Term Vision

TKI soll langfristig die Struktur, Architektur und Philosophie von TKE immer besser verstehen können.

Dabei entsteht über die Zeit ein wachsender Engineering-Kontext aus:

```text
Architecture
Documentation
Tickets
Code
Tests
Reviews
Decisions
Rules
Solutions
```

TKI soll dadurch die **Intelligenz und das Engineering-Verständnis des Projekts widerspiegeln** können.

Diese Entwicklung bedeutet jedoch nicht, dass TKI eigene Autorität über TKE erhält.

> **TKI soll die Philosophie von TKE verstehen, bewahren und weitertragen – nicht sie ersetzen.**

---

# ⚖️ Fundamental Separation

Die drei Ebenen müssen getrennt bleiben:

```text
👤 Entwickler
    → bestimmt die Richtung

🤖 TKI
    → organisiert den Engineering-Prozess

🧠 Modelle
    → führen definierte Aufgaben aus
```

Daraus folgt:

> **TKI ist der Engineer. Der Entwickler ist der Architect. Die Modelle sind die spezialisierten Werkzeuge innerhalb des Engineers.**

---

# 🧭 Context Priority

Bei einer Aufgabe soll die Agency den Kontext in dieser Reihenfolge betrachten:

```text
1. 👤 Developer Decisions
2. 📐 TKE Architecture
3. 📚 TKE Documentation
4. 🤖 TKI Rules
5. 🎫 Ticket
6. 📦 Current Repository State
7. 🧠 Model Proposal
```

Das Repository zeigt den tatsächlichen Implementierungsstand.

Die Dokumentation beschreibt die beabsichtigte Architektur.

Bei einer Abweichung zwischen beidem muss die Agency den Konflikt erkennen und darf nicht stillschweigend eine eigene Interpretation daraus machen.

---

# 🧬 TKI in One Sentence

> **TKI ist ein kontrollierter Engineering-Harness, der den Entwickler als Architekten mit spezialisierten KI-Rollen, strukturiertem Kontext, Ticket-basiertem Workflow, automatisierter Verifikation und Review verbindet, um TKE zu entwickeln, zu warten und weiterzuentwickeln.**

---
