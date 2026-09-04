---
Datum: 30.08.2026
Siehe auch:
  - "[[Agent Roles System]]"
  - "[[Agent Rules System]]"
  - "[[TKE Agency Context]]"
  - "[[TKI Agency Context]]"
  - "[[Ticket System]]"
Tags:
  - Documentation
  - Harness
  - TKI
---

# TKI

TKI ist ein Harness der [[The King's Engine]]  und soll als Engineer der Engine dienen. Während der Anwender/Entwickler der Architekt ist.

TKI hat die Aufgabe als KI Guard der Engine stehts die Erhaltung, der Wartung und der Weiterentwicklung der Engine zu geben. Während der Entwickler
die Engine auf ihre Architektur, der Philosophie und das aussehen der Engine verpflegt.

TKI solle dafür bekannt sein die Intelligenz als KI selbst in der Zukunft zu wieder spiegeln zu können und sich daraus zu entwickeln.

## Struktur

```mermaid
GraphTD

    TKI --Ticket--> OC
    
    OC --Openrouter--> GPT
    OC --Openrouter--> Cla
    OC --Openrouter--> Gem
    
    GPT --ModelA--> Afr
    Cla --ModelB--> Afr
    Gem --ModelC--> Afr
    
    Afr --> Repo
    
    TKI[TKI Harness]
    OC[OpenCode / Agency Runtime]
    
    GPT[Architekt / GPT]
    Cla[Coder / Claude]
    Gem[Dokumentator / Gemini]
    
    Afr[Ausführung]
    Repo[Repository / Git]
```

## Der Workflow

1. **Der Entwickler**: Erstellt ein Ticket
    
2. **TKI**: Das Ticket wird von TKI erfasst und analysiert
    
3. **Ticket**: Das Ticket selbst besteht aus:
    
    * Name und Nummer
        
    * Typ vom Ticket
        
    * Thema
        
    * Größe des Themas
        
    * Priorität
        
    * Kontext
        
    * Verlinkung zur Dokumentationen(die betroffen sind)
        
    * Aufgabe
        
    * Verlinkung zur Klassen
        
    * Ziel/ Endergebnis
        
    * Zusatz Info
        
4. **Analyse und Planung**:
        
    * TKI oder ein Agency analysiert dieses Ticket und arbeitet intern, was er alles braucht, an Sub-Agency's oder/ und an Modellen. 
        
    * Wenn es ein großer Refactor oder Erstellungsprozess es beinhaltet, dann wird auch gleich ein Plan erstellt
        
5. **Modellwahll**: Jetzt werden die bevorzugten Modelle für die Aufgaben ausgewählt
6. **Go & Ausführung**: Hier entscheidet der Entwickler, ob der Plan gut genug ist für die Philosophie oder wenn nicht wird der Antrag abgelehnt ein neuer Plan wird erstellt.
7. **Built / Tests**:
8. **Review**: Hier wird der Entwickler und / oder Agency noch einmal unter der Implementierung raufgucken.
    
    *  Wenn es falsch ist oder es einen oder mehrere Fehler gibt, wird ein Fixed Ticket im gleichen Kontext des Chats geschickt.
      
    * Wenn es aber nur kleine Schönheitsfehler gibt oder Dokumentationen noch nicht implementiert wurden, wird ein Refining Ticket erstellt.
    
9. **Repeat**: Wenn alles soweit erfolgreich ist, wird sich diese Sache wiederholt
   
## Zweck und Philosophie von TKI


# 🧬 TKI

**TKI (The King's Intelligence)** ist ein **Engineering-Harness** für [[The King's Engine]] und dient als KI-gestützte Umgebung für die Entwicklung, Wartung und Weiterentwicklung der Engine.

TKI ist dabei **kein autonomer Entwickler**.

Der Entwickler bleibt der **Architekt** des Projekts.

Während der Entwickler die Architektur, Philosophie, technische Ausrichtung und langfristige Vision von TKE bestimmt, unterstützt TKI bei deren praktischer Umsetzung.

> **Der Entwickler bestimmt die Richtung.  
> TKI organisiert die Intelligenz.  
> Die Modelle führen definierte Aufgaben aus.**

TKI verbindet dafür verschiedene KI-Modelle, Werkzeuge und Entwicklungsprozesse miteinander und stellt ihnen den notwendigen Kontext über TKE zur Verfügung.

---

# 🧠 Was ist TKI?

TKI ist eine Abstraktionsebene zwischen dem Entwickler, den KI-Modellen und dem Repository von TKE.

Es soll verhindern, dass ein einzelnes LLM einfach unkontrolliert auf das Projekt zugreift und eigene Entscheidungen über die Engine trifft.

Stattdessen arbeitet TKI mit:

* definierten Rollen
    
* definierten Regeln
    
* einem Ticket-System
    
* strukturiertem Kontext
    
* kontrollierter Ausführung
    
* Build- und Testprozessen
    
* Reviews
    
* Git / Repository
    
* menschlicher Freigabe
    

Die verwendeten Modelle sind dabei **austauschbare Komponenten**.

TKI ist nicht an ein bestimmtes Modell oder einen bestimmten Anbieter gebunden.

---

# 🏗️ Struktur

```mermaid
flowchart TD

    DEV["👤 Entwickler / Architekt"]

    DEV --> TKI

    TKI["🤖 TKI<br/>Engineering Harness"]

    TKI --> TICKET["🎫 Ticket System"]
    TKI --> OC["⚙️ OpenCode<br/>Agency Runtime"]

    OC --> OR["🌐 OpenRouter"]

    OR --> GPT["🧠 Architektur / Analyse"]
    OR --> CLA["💻 Coding / Implementierung"]
    OR --> GEM["📚 Dokumentation / Analyse"]

    GPT --> PLAN["📋 Analyse / Plan"]
    CLA --> EXEC["🔨 Ausführung"]
    GEM --> DOC["📖 Dokumentation"]

    PLAN --> EXEC
    EXEC --> TEST["🧪 Build / Tests"]
    DOC --> TEST

    TEST --> REVIEW["🔍 Review"]

    REVIEW --> DEV
    REVIEW --> TICKET

    EXEC --> REPO["📦 TKE Repository / Git"]
    TEST --> REPO
```

Die Rollen innerhalb dieser Struktur sind nicht dauerhaft an ein bestimmtes Modell gebunden.

Beispielsweise könnte heute Claude als Coder verwendet werden und in Zukunft ein anderes Modell.

Entscheidend ist die **Rolle**, nicht das konkrete Modell.

---

# 🎯 Zweck von TKI

Der Zweck von TKI besteht darin, die Fähigkeiten verschiedener KI-Modelle kontrolliert für die Entwicklung von TKE einzusetzen.

TKI soll insbesondere dabei helfen:

* Code zu analysieren
    
* technische Lösungen zu planen
    
* Aufgaben umzusetzen
    
* Dokumentation zu pflegen
    
* Tests zu erstellen und auszuführen
    
* Fehler zu analysieren
    
* bestehende Systeme zu warten
    
* Refactorings durchzuführen
    
* die Konsistenz der Engine zu erhalten
    

Dabei steht nicht die maximale Geschwindigkeit der Codeproduktion im Vordergrund.

> **TKI soll TKE besser machen, nicht einfach größer machen.**

---

# 🧭 Philosophie

TKI folgt einigen grundlegenden Prinzipien.

## 👤 Menschliche Kontrolle

Der Entwickler bleibt die höchste Instanz für die Architektur und Philosophie von TKE.

TKI unterstützt den Entwickler, ersetzt ihn jedoch nicht.

---

## 🧩 Rollen statt einer einzelnen KI

TKI betrachtet KI nicht als eine einzelne universelle Instanz.

Unterschiedliche Aufgaben können unterschiedliche Modelle oder Agenten benötigen.

Beispielsweise:

* 🧠 **Architect** → Architektur und technische Planung
    
* 💻 **Coder** → Implementierung
    
* 📚 **Documentator** → Dokumentation
    
* 🔍 **Reviewer** → Überprüfung
    
* 🔬 **Analyst** → Untersuchung und Problemanalyse
    

Die Rollen können später erweitert oder verändert werden.

---

## 📚 Kontext statt isolierter Prompts

Ein Modell soll TKE nicht nur anhand eines einzelnen Prompts verstehen.

Es benötigt den relevanten Kontext des Projekts.

Dazu gehören beispielsweise:

* Architektur
    
* Module
    
* Dokumentationen
    
* Coding Rules
    
* bestehender Code
    
* technische Entscheidungen
    
* Tickets
    
* Tests
    
* Projektphilosophie
    

TKI stellt diesen Kontext strukturiert bereit.

---

## 🔍 Nachvollziehbarkeit

Arbeiten von TKI sollen nachvollziehbar bleiben.

Es soll erkennbar sein:

* welches Ticket bearbeitet wurde
    
* welcher Plan verwendet wurde
    
* welche Modelle beteiligt waren
    
* welche Änderungen vorgenommen wurden
    
* welche Tests ausgeführt wurden
    
* welches Ergebnis entstanden ist
    

Dadurch soll TKI keine Black Box innerhalb von TKE werden.

---

## 🛡️ Sicherheit und Kontrolle

TKI darf nicht einfach seine eigenen Regeln verändern oder seine Berechtigungen erweitern.

Ein Modell soll niemals aufgrund seiner eigenen Einschätzung:

* die grundlegende Architektur verändern
    
* die Philosophie von TKE neu definieren
    
* TKI-Regeln außer Kraft setzen
    
* Kontrollmechanismen umgehen
    
* sich selbst neue Berechtigungen geben
    

Solche Entscheidungen bleiben beim Entwickler.

---

# 🔄 Der Workflow

TKI arbeitet grundsätzlich **ticketbasiert**.

```mermaid
flowchart LR

    A["👤 Entwickler<br/>erstellt Ticket"]
    B["🎫 Ticket"]
    C["🧠 Analyse"]
    D["📋 Planung"]
    E["🤝 Freigabe"]
    F["🤖 Modellwahl"]
    G["🔨 Ausführung"]
    H["🧪 Build / Tests"]
    I["🔍 Review"]
    J["✅ Abschluss"]

    A --> B
    B --> C
    C --> D
    D --> E

    E -->|Freigegeben| F
    E -->|Abgelehnt| D

    F --> G
    G --> H
    H --> I

    I -->|Fehler| K["🐛 Fixed Ticket"]
    I -->|Verbesserung| L["✨ Refining Ticket"]
    I -->|Erfolgreich| J

    K --> C
    L --> C
```

---

# 1️⃣ 👤 Der Entwickler

Der Entwickler erstellt ein Ticket.

Dabei beschreibt er zunächst das gewünschte **Problem, Ziel oder Ergebnis**.

Der Entwickler muss nicht zwingend bereits wissen, wie die technische Lösung aussehen muss.

---

# 2️⃣ 🎫 Das Ticket

TKI erfasst das Ticket und stellt die notwendigen Informationen zusammen.

Ein Ticket kann beispielsweise enthalten:

* **Name und Nummer**
    
* **Ticket-Typ**
    
* **Thema**
    
* **Größe**
    
* **Priorität**
    
* **Kontext**
    
* **betroffene Dokumentationen**
    
* **Aufgabe**
    
* **betroffene Klassen / Module**
    
* **Ziel / Endergebnis**
    
* **Akzeptanzkriterien**
    
* **Zusatzinformationen**
    

Nicht jedes Feld muss bereits bei der Erstellung vollständig ausgefüllt sein.

Informationen können während der Analyse ergänzt werden.

---

# 3️⃣ 🧠 Analyse

TKI beziehungsweise eine zugewiesene Agency analysiert das Ticket.

Dabei wird unter anderem untersucht:

* Was ist das eigentliche Problem?
    
* Welche Teile von TKE sind betroffen?
    
* Welche Abhängigkeiten existieren?
    
* Welche Dokumentationen sind relevant?
    
* Welche Klassen oder Module müssen betrachtet werden?
    
* Welche Modelle werden benötigt?
    
* Ist die Aufgabe klein genug für eine direkte Umsetzung?
    

Bei größeren Aufgaben wird anschließend ein detaillierter Plan erstellt.

---

# 4️⃣ 📋 Planung

Bei größeren Änderungen, Refactorings oder neuen Systemen erstellt TKI einen Implementierungsplan.

Der Plan beschreibt:

* **Was** soll geändert werden?
    
* **Warum** soll es geändert werden?
    
* **Welche Komponenten** sind betroffen?
    
* **Wie** soll die Änderung umgesetzt werden?
    
* **Welche Auswirkungen** besitzt sie auf TKE?
    

Der Plan dient anschließend als Grundlage für die Freigabe und Umsetzung.

---

# 5️⃣ 🤝 Freigabe

Bevor eine relevante Änderung umgesetzt wird, kann der Entwickler den erstellten Plan überprüfen.

Der Entwickler kann:

* ✅ den Plan freigeben
    
* ✏️ Änderungen verlangen
    
* ❌ den Plan ablehnen
    
* 💬 zusätzliche Anforderungen stellen
    

Wird der Plan abgelehnt, beginnt die Planung erneut.

> **TKI besitzt keine eigene architektonische Autorität über TKE.**

Kleine und eindeutig definierte Aufgaben können abhängig von den späteren TKI-Regeln direkt ausgeführt werden.

---

# 6️⃣ 🤖 Modellwahl

Für die Aufgabe werden geeignete Modelle und Rollen ausgewählt.

Beispielsweise:

```text
Architektur / Planung
        ↓
      GPT

Implementierung
        ↓
     Claude

Dokumentation
        ↓
     Gemini
```

Diese Zuordnung ist jedoch nicht fest.

TKI soll Modelle anhand ihrer **Fähigkeiten und der Aufgabe** auswählen können.

---

# 7️⃣ 🔨 Ausführung

Nach der Freigabe wird die Aufgabe innerhalb der definierten Grenzen umgesetzt.

Dabei können Modelle beispielsweise:

* Quellcode verändern
    
* Dateien erstellen
    
* Dateien entfernen
    
* Dokumentation aktualisieren
    
* Tests erstellen
    
* Tests ausführen
    
* Builds ausführen
    
* Analysen durchführen
    

Alle Änderungen müssen nachvollziehbar bleiben.

---

# 8️⃣ 🧪 Build & Tests

Nach der Implementierung wird überprüft, ob die Änderung tatsächlich funktioniert.

Je nach Aufgabe können durchgeführt werden:

* Build
    
* Unit Tests
    
* Integration Tests
    
* weitere automatisierte Tests
    
* statische Analyse
    
* gegebenenfalls manuelle Überprüfung
    

Dabei gilt:

> **Die tatsächliche Ausführung ist maßgebend – nicht die Aussage des Modells.**

Ein LLM kann behaupten, dass etwas funktioniert.

Der Build und die Tests müssen dies bestätigen.

---

# 9️⃣ 🔍 Review

Nach der technischen Prüfung wird die Änderung erneut überprüft.

Dabei wird unter anderem kontrolliert:

* Entspricht die Implementierung dem Ticket?
    
* Entspricht sie dem genehmigten Plan?
    
* Wurde die Architektur eingehalten?
    
* Wurde die Philosophie von TKE eingehalten?
    
* Sind die Tests erfolgreich?
    
* Ist die Dokumentation vollständig?
    
* Wurden unnötige Änderungen vorgenommen?
    

Es gibt grundsätzlich drei mögliche Ergebnisse.

### 🐛 Fehler

Wenn die Implementierung funktional falsch ist oder einen Fehler enthält, wird ein **Fixed Ticket** erstellt.

Das Fixed Ticket bleibt im Kontext der ursprünglichen Aufgabe.

### ✨ Verbesserung

Wenn die Implementierung grundsätzlich korrekt ist, aber beispielsweise Dokumentation fehlt oder kleinere Verbesserungen notwendig sind, wird ein **Refining Ticket** erstellt.

### ✅ Erfolgreich

Wenn die Aufgabe vollständig umgesetzt, getestet, überprüft und dokumentiert wurde, wird das Ticket abgeschlossen.

---

# 🔁 Repeat

Nach Abschluss eines Tickets beginnt der Prozess mit dem nächsten Ticket erneut.

TKI ist deshalb kein System, das einmalig eine Engine erstellt.

Es ist ein **kontinuierlicher Engineering-Prozess**.

```text
Ticket
  ↓
Analyse
  ↓
Planung
  ↓
Freigabe
  ↓
Ausführung
  ↓
Tests
  ↓
Review
  ↓
Abschluss
  ↓
Nächstes Ticket
  ↺
```

---

# 🛡️ Verantwortungsgrenzen

Die Verantwortlichkeiten zwischen Entwickler, TKI und den Modellen werden klar getrennt.

|Verantwortlicher|Verantwortung|
|---|---|
|👤 **Entwickler**|Architektur, Philosophie, Vision, grundlegende Entscheidungen|
|🤖 **TKI**|Organisation, Kontext, Regeln, Ticketprozess, Modellkoordination|
|🧠 **Modelle**|Ausführung der jeweils zugewiesenen Aufgaben|
|📦 **Repository / Git**|Nachvollziehbarkeit und Zustand des Quellcodes|
|🧪 **Tests**|Technische Verifikation|

TKI ist damit **kein autonomer Eigentümer von TKE**.

Es ist ein Werkzeug des Entwicklers.

---

# 🌱 Langfristige Vision

TKI soll langfristig mehr sein als eine einfache Verbindung zwischen OpenCode und verschiedenen LLMs.

Durch die kontinuierliche Arbeit mit TKE kann sich ein immer umfassenderer Engineering-Kontext bilden.

Dazu gehören unter anderem:

* Architekturentscheidungen
    
* Dokumentationen
    
* Tickets
    
* Implementierungen
    
* Fehler
    
* Reviews
    
* technische Regeln
    
* erfolgreiche Lösungswege
    

Dadurch soll TKI die Struktur und Philosophie von TKE immer besser verstehen können.

Die langfristige Vision besteht darin, dass TKI die **Intelligenz des Projektes widerspiegeln** kann.

Dabei soll TKI jedoch niemals seine eigene Philosophie an die Stelle des Entwicklers setzen.

> **TKI soll die Philosophie von TKE verstehen, bewahren und weitertragen – nicht sie ersetzen.**

---

# 🧱 Zusammenfassung

TKI ist ein **kontrollierter Engineering-Harness für TKE**.

Es verbindet den Entwickler mit verschiedenen spezialisierten KI-Modellen und stellt sicher, dass diese innerhalb eines definierten Entwicklungsprozesses arbeiten.

```text
                 👤 ENTWICKLER
                      │
                      ▼
                 🤖 TKI
                      │
          ┌───────────┴───────────┐
          │                       │
      🎫 Tickets             🧠 Kontext
          │                       │
          └───────────┬───────────┘
                      │
                      ▼
                ⚙️ OpenCode
                      │
                      ▼
                🌐 OpenRouter
                      │
          ┌───────────┼───────────┐
          ▼           ▼           ▼
        🧠 GPT      💻 Claude    📚 Gemini
          │           │           │
          └───────────┼───────────┘
                      ▼
                 🔨 Ausführung
                      │
                      ▼
                🧪 Build / Tests
                      │
                      ▼
                  🔍 Review
                      │
                      ▼
                 📦 TKE / Git
```

**TKI ist damit nicht die KI, die TKE entwickelt.**

**TKI ist die Umgebung, in der KI kontrolliert dabei hilft, TKE zu entwickeln.**

---
