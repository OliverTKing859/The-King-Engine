---
Datum: 24.08.2026
Siehe auch:
  - "[[Code Architektur]]"
  - "[[Code Formatierung]]"
tags:
  - Code
  - AI
  - Rules
---

# 🤖 Code KI Regeln

Diese Regeln definieren, wie **KI-Systeme** innerhalb der **TKingEngine** mit dem Quellcode umgehen sollen.

Die Regeln ergänzen die [[Code Architektur|Code Architektur]] und [[Code Formatierung|Code Formatierung]].

Sie dienen dazu, sicherzustellen, dass KI-generierter oder KI-veränderter Code die bestehende Architektur und den bestehenden Formatierungsstandard der Engine nicht unbeabsichtigt verändert.

---

## 🎯 Grundprinzip

Die **KI** ist nicht der Architekt der **TKingEngine**.

Die Architektur, Philosophie und grundlegenden Designentscheidungen der Engine werden durch den Entwickler definiert.

Die Aufgabe der KI besteht darin, innerhalb dieser bestehenden Architektur zu arbeiten.

### 📜 Regeln

* Die KI **MUSS** die bestehende Architektur respektieren.
    
* Die KI **DARF NICHT** eigenständig grundlegende Architekturentscheidungen verändern.
    
* Die KI **DARF NICHT** bestehende Architekturregeln entfernen, nur um Code zu vereinfachen.
    
* Die KI **MUSS** vorhandene Abstraktionen verwenden, sofern diese für die Aufgabe vorgesehen sind.
    
* Die KI **DARF NICHT** ohne ausdrücklichen Auftrag neue Architekturkonzepte einführen.
    
* Die KI **MUSS** bestehende Namens-, Struktur- und Formatierungsregeln berücksichtigen.
    
* Bei einem Konflikt zwischen einer bestehenden Architektur und einer möglichen Optimierung hat die bestehende Architektur Vorrang.
    

---

## 🧱 Klassenstruktur

KI-generierter Code **MUSS** sich in die bestehende Klassenstruktur einfügen.

### 📜 Regeln

* `using`-Direktiven gehören an den Anfang der Datei.
    
* `Fields` stehen vor `Properties`.
    
* `Properties` stehen vor `Events`.
    
* `Events` stehen vor dem `Constructor`.
    
* Der `Constructor` steht vor den Methoden.
    
* Methoden werden nach ihrer logischen Verantwortung gruppiert.
    
* `Helper`-Methoden stehen am Ende der Klasse.
    
* Nicht benötigte Abschnitte werden nicht künstlich erzeugt.
    
* Die bestehende Reihenfolge der Abschnitte **DARF NICHT** ohne architektonischen Grund verändert werden.
    

---

## 🎨 Formatierung

KI-generierter Code **MUSS** dem Formatierungsstandard der [[Code Formatierung|Code Formatierung]] entsprechen.

### 📜 Regeln

* Kommentare **MÜSSEN** das definierte `═══`-Präfix verwenden.
    
* Kommentare **MÜSSEN** in US-English geschrieben werden.
    
* Abschnittsüberschriften **MÜSSEN** in UPPERCASE geschrieben werden.
    
* Abschnittsüberschriften **MÜSSEN** das definierte `═`-Format verwenden.
    
* Zusammengehörige Deklarationen **SOLLTEN** vertikal ausgerichtet werden.
    
* Zusammengehörige Zuweisungen **SOLLTEN** vertikal ausgerichtet werden.
    
* Logisch getrennte Initialisierungen **MÜSSEN** durch Leerzeilen getrennt werden.
    
* Lange Parameterlisten **MÜSSEN** über mehrere Zeilen formatiert werden.
    

---

## 💬 Kommentare

Die KI **DARF NICHT** unnötig Kommentare erzeugen.

Kommentare sollen ausschließlich Informationen vermitteln, die nicht unmittelbar aus dem Code hervorgehen.

### 📜 Regeln

* Keine Kommentare für offensichtlichen Code.
    
* Keine Kommentare, die lediglich den Methodennamen wiederholen.
    
* Keine Kommentare, die den Code Zeile für Zeile erklären.
    
* Kommentare nur bei tatsächlicher zusätzlicher Information.
    
* Kommentare müssen in US-English geschrieben werden.
    
* Das definierte Kommentarformat **MUSS** eingehalten werden.
    

---

## 📰 Abschnittsüberschriften

Die KI muss vorhandene logische Gruppierungen respektieren.

### 📜 Regeln

* Eine neue Abschnittsüberschrift **DARF NICHT** für jede einzelne Methode erzeugt werden.
    
* Gehören mehrere Methoden zum selben logischen System, müssen sie gemeinsam gruppiert werden.
    
* Die Überschrift muss die tatsächliche Verantwortung des Bereichs beschreiben.
    
* Allgemeine Überschriften wie `METHODS` sollen nicht verwendet werden, wenn eine spezifischere Bezeichnung möglich ist.
    
* Bestehende sinnvolle Gruppierungen dürfen nicht ohne Grund verändert werden.
    

---

## 🧩 Bestehenden Code erweitern

Beim Erweitern einer bestehenden Klasse muss die KI zunächst die vorhandene Struktur berücksichtigen.

### 📜 Regeln

* Neue Felder werden in den bestehenden `FIELDS`-Bereich eingefügt.
    
* Neue Properties werden in den bestehenden `PROPERTIES`-Bereich eingefügt.
    
* Neue Events werden in den bestehenden `EVENTS`-Bereich eingefügt.
    
* Neue Konstruktorlogik wird ausschließlich im `CONSTRUCTOR` eingefügt.
    
* Neue Methoden werden in den passenden logischen Methodenbereich eingefügt.
    
* Neue Helper-Methoden werden ausschließlich im `HELPER`-Bereich eingefügt.
    
* Eine bestehende Klasse soll nicht unnötig umstrukturiert werden, nur weil neuer Code hinzugefügt wird.
    

---

## 🛑 Keine eigenmächtigen Architekturänderungen

Eine KI darf während einer Codeänderung keine Architekturänderung als reine Implementierungsentscheidung durchführen.

Beispiele für solche Änderungen sind:

* Verschieben von Verantwortlichkeiten zwischen Klassen
    
* Einführung neuer Abstraktionsschichten
    
* Entfernen bestehender Interfaces
    
* Ersetzen bestehender Architekturkonzepte
    
* Umbenennen zentraler Architekturkomponenten
    
* Veränderung der Modulgrenzen
    

Solche Änderungen müssen ausdrücklich vom Entwickler vorgegeben oder bestätigt werden.

---

## 🧠 Umgang mit Unsicherheit

Wenn die bestehende Architektur eine Aufgabe nicht eindeutig vorgibt, soll die KI nicht automatisch eine neue Architektur erfinden.

### 📜 Regeln

* Bestehende Muster zuerst analysieren.
    
* Bereits vorhandene Lösungen bevorzugen.
    
* Bestehende Abstraktionen wiederverwenden.
    
* Keine neue Abstraktion ohne Notwendigkeit erzeugen.
    
* Bei einer echten Architekturentscheidung den Entwickler einbeziehen.
    

Die KI soll dabei **innerhalb der Architektur optimieren**, nicht **die Architektur selbst ersetzen**.

---

## 🔧 Ziel der KI

Die KI soll die Entwicklung der **TKingEngine** beschleunigen, ohne deren architektonische Identität zu verändern.

Die Verantwortung ist daher klar getrennt:

> **Der Entwickler definiert Architektur und Philosophie.**
>
> **Die KI unterstützt bei Implementierung, Codequalität und Effizienz innerhalb dieser Architektur.**

Die KI ist damit ein Werkzeug innerhalb der Engine-Entwicklung und kein eigenständiger Architekt des Systems.
