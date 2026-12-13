---
Datum: 23.07.2026
Aktualisiert: 26.09.2026
Siehe auch:
  - "[[Markdown Formatierung]]"
  - "[[Markdown Referenz]]"
tags:
  - Architecture
  - Markdown
---
# Markdown Architektur

Die **Markdown-Dokumentation** ist ein eigenständiger Bestandteil der Dokumentationsarchitektur innerhalb der **TKingEngine**.

Gemeinsam mit der **XML-Dokumentation** bildet sie die Wissensgrundlage der Engine nach außen und unterstützt sowohl **Entwickler** als auch **KI-Systeme (LLMs)** beim Verständnis der Architektur.

Beide Dokumentationsarten verfolgen unterschiedliche Aufgaben und ergänzen sich gegenseitig:

- Die `.md`-Dokumentation beantwortet die Frage:
    
    > **„Warum existiert dieses System und wie funktioniert es?“**
    
- Die `XML-Summary` beantwortet die Frage:
    
    > **„Was ist dieses Programmelement, welche Verantwortung besitzt es und wie wird es verwendet?“**
    

Während die **XML-Dokumentation** die direkte Bedeutung von Klassen, Methoden und Eigenschaften im Quellcode beschreibt, dokumentiert die **Markdown-Dokumentation** die Makro-Architektur, das Zusammenspiel ganzer Systeme, explizite Verantwortlichkeiten und Abgrenzungen (Nicht-Verantwortlichkeiten) sowie Lifecycles und Pipelines.

Durch den gezielten Einsatz von Diagrammen, beispielsweise Graphen und Klassendiagrammen, bleiben auch komplexe Systeme verständlich und wartbar.

## 📖 Dokumentationsphilosophie

Die Markdown-Dokumentation der TKingEngine folgt einem **semantisch definierten Dokumentationsmodell**.

Jede Dokumentation besitzt eine einheitliche Grundstruktur und beantwortet darin festgelegte Fragestellungen. Diese Fragen bestimmen, welche Informationen für das Verständnis eines Systems relevant sind.

Sie müssen jedoch nicht als sichtbare Frageüberschriften dargestellt werden. Stattdessen werden aussagekräftige Unterüberschriften, erklärende Texte, Tabellen und Diagramme verwendet.

Dadurch entsteht eine einheitliche Wissensrepräsentation, die sowohl für Entwickler als auch für KI-Systeme leicht interpretierbar ist.

## 🎯 Ziel

- **Architekturentscheidungen festhalten:** Transparenz darüber schaffen, warum Systeme so aufgebaut sind.
    
- **Einarbeitung beschleunigen:** Entwicklern einen schnellen Einstieg und ein Verständnis der Systemzusammenhänge ermöglichen.
    
- **Mensch & KI vereinen:** Dokumentationen sollen auch nach längeren Pausen oder bei späterer KI-gestützter Analyse verständlich bleiben.
    
- **Fokus auf das Wesentliche:** Keine generischen Fließtexte oder belanglosen Standardbeispiele, sondern echte Systemidentität, klare Strukturen und praxisnahe Informationen.
    

## 📜 Allgemeine Regeln

- Informationen **SOLLTEN** nur einmal dokumentiert werden. Duplikate über mehrere Abschnitte hinweg **SIND VERBOTEN**.
    
- Nicht zutreffende Abschnitte **SOLLTEN** entfallen oder ausdrücklich als _„Nicht relevant“_ gekennzeichnet werden.
    
- Diagramme **SOLLTEN** eingesetzt werden, wenn Prozesse, Lifecycles, Datenflüsse oder Komponentenbeziehungen dadurch verständlicher werden.
    
- Die Dokumentationsstruktur **SOLL** unabhängig vom jeweiligen Dokumentationsgegenstand wiedererkennbar bleiben. Die konkrete Ausgestaltung richtet sich nach dem tatsächlichen Informationsbedarf.
    
- Unterabschnitte **MÜSSEN NICHT** künstlich vervollständigt werden. Nicht benötigte Unterabschnitte können entfallen.
    
- Hauptabschnitte **SOLLTEN** entsprechend der definierten Struktur nummeriert werden. Unterabschnitte verwenden die zugehörige Abschnittsnummer.
    
- Fragezeichen-Emojis und rein fragebasierte Unterüberschriften **SOLLTEN** vermieden werden. Stattdessen sind aussagekräftige, beschreibende Überschriften zu verwenden.
    

## 🎯 Begründung

Die Reihenfolge der Dokumentation ist bewusst fest definiert.

Sie folgt dem natürlichen Verständnisprozess eines Entwicklers oder KI-Systems:

1. **Wo befindet sich das System?**
    
2. **Warum existiert es?**
    
3. **Wie arbeitet es?**
    
4. **Unter welchen Bedingungen arbeitet es?**
    
5. **Wann und wie durchläuft es seinen Lifecycle?**
    
6. **Mit welchen Komponenten arbeitet es zusammen?**
    

Dadurch muss weder ein Entwickler noch ein KI-System entscheiden, an welcher Stelle bestimmte Informationen zu erwarten sind.

Die Struktur dient daher nicht nur der Lesbarkeit, sondern gleichzeitig als semantische Orientierung für KI-Systeme.

Durch diese feste Reihenfolge entsteht langfristig eine konsistente Wissensbasis innerhalb der gesamten Engine.

---

## 📐 Dokumentationsstruktur

Jede Markdown-Dokumentation **SOLL** einer einheitlichen Grundstruktur folgen. Die Hauptabschnitte definieren die Reihenfolge und den thematischen Umfang. Die Unterabschnitte strukturieren die darin enthaltenen Informationen.

### 🏗️ 1.0 Architektur

Beschreibt die technische Einordnung und die architektonische Grundlage des Systems.

- **Technische Einordnung:** Engine Layer, Namespace, Schnittstellen und Implementierung.
    
- **Architektur und Beziehungen:** Einordnung des Systems und seine wesentlichen Verbindungen zu anderen Komponenten.
    
- **Schnittstellen:** Relevante Verträge und deren Bedeutung.
    
- **Architekturentscheidung:** Gründe für die gewählte Architektur und ihre wesentlichen Vorteile.
    

Die technische Einordnung und strukturierte Schnittstelleninformationen **SOLLTEN** bevorzugt in Tabellen dargestellt werden. Architekturentscheidungen und Zusammenhänge **SOLLTEN** in erklärendem Fließtext beschrieben werden.

### ⚙️ 2.0 Funktionsmechanismus

Beschreibt die interne Funktionsweise und die konkreten Aufgaben des Systems.

- **Funktionsweise:** Wie arbeitet das System grundsätzlich?
    
- **Interne Prozesse:** Welche Verarbeitungsschritte führt es aus?
    
- **Verantwortlichkeiten:** Welche Aufgaben übernimmt das System und wofür ist es ausdrücklich nicht verantwortlich?
    
- **Ein- und Ausgabedaten:** Welche Daten werden aufgenommen, verarbeitet, weitergegeben oder bereitgestellt?
    

Prozesse, Verantwortlichkeiten und IO-Daten **SOLLTEN** bevorzugt in Tabellen dargestellt werden.

Verantwortlichkeiten und Nicht-Verantwortlichkeiten **MÜSSEN** ausdrücklich voneinander getrennt werden.

Prozesse **SOLLTEN** als tatsächliche Verarbeitungsschritte und nicht lediglich als allgemeine Funktionsbeschreibung dargestellt werden.

### ⚠️ 3.0 Verhalten

Beschreibt das Verhalten des Systems unter normalen und besonderen Bedingungen.

- **Thread-Sicherheit:** Welches Thread-Verhalten besteht?
    
- **Performance:** Welche Performance-Regeln oder Einschränkungen bestehen?
    
- **Voraussetzungen:** Welche Bedingungen müssen für den Betrieb erfüllt sein?
    
- **Garantien und Invarianten:** Welche Eigenschaften und Regeln gelten dauerhaft?
    
- **Fehlerverhalten:** Wie werden Fehler und ungültige Zustände behandelt?
    

Performance-Regeln und Verhaltensweisen **SOLLTEN** in erklärendem Fließtext beschrieben werden. Garantien und Invarianten **SOLLTEN** bevorzugt tabellarisch dargestellt werden.

### 🩷 4.0 Cycle

Beschreibt den Lifecycle des Systems und seine Rolle innerhalb der Engine.

- **Frame- oder System-Cycle:** Wie ist der Lifecycle aufgebaut?
    
- **Rolle im Lifecycle:** Welche Aufgaben übernimmt das System innerhalb der einzelnen Phasen?
    
- **Auswirkungen:** Was passiert, wenn einzelne Lifecycle-Schritte nicht oder in falscher Reihenfolge ausgeführt werden?
    

Der Lifecycle **SOLLTE** durch erklärenden Fließtext und eine nachvollziehbare Beschreibung der einzelnen Phasen dargestellt werden.

### 🐍 5.0 Pipeline

Beschreibt den Fluss von Daten, Events oder Commands durch das System.

- **Daten- und Ereignisfluss:** Wie gelangen Informationen in das System und wie werden sie weitergegeben?
    
- **Verarbeitungsschritte:** Welche Stationen durchlaufen die Informationen?
    

Komplexere Abläufe **SOLLTEN** durch geeignete Diagramme, beispielsweise Mermaid-Graphen, dargestellt werden.

### 📂 6.0 Verweise

Beschreibt die relevanten Verbindungen und Abhängigkeiten des Systems.

- **Komponentenbeziehungen:** Mit welchen Klassen, Interfaces und Systemen ist das System verbunden?
    
- **Zugehörige Komponenten:** Welche relevanten Schnittstellen, Enums, Klassen und Systeme gehören zum Zusammenhang?
    
- **Weiterführende Dokumentation:** Welche weiteren Dokumente sind für das Verständnis relevant?
    

Zugehörige Komponenten **SOLLTEN** bevorzugt in Tabellen dargestellt werden. Komplexe Beziehungen **SOLLTEN** durch geeignete Diagramme, beispielsweise Mermaid-Klassendiagramme, visualisiert werden.

---

## 📜 Dokumentationsregeln

- Jede Dokumentation **SOLL** nur Informationen enthalten, die für das Verständnis des beschriebenen Systems relevant sind.
    
- Architektur, Verantwortlichkeiten, Verhalten und Datenflüsse **MÜSSEN** aus dem tatsächlichen Code und den bekannten Architekturentscheidungen abgeleitet werden.
    
- **Nicht bestätigte Annahmen DÜRFEN NICHT** als bestehende Architektur dokumentiert werden.
    
- Verantwortlichkeiten und **Nicht-Verantwortlichkeiten SOLLEN** ausdrücklich voneinander getrennt werden.
    
- Prozesse **SOLLEN** als tatsächlicher Ablauf und nicht als allgemeine Beschreibung dargestellt werden.
    
- Tabellen **SOLLTEN** verwendet werden, wenn Informationen dadurch übersichtlicher und vergleichbarer werden.
    
- Erklärende Zusammenhänge und Architekturentscheidungen **SOLLTEN** in verständlichem Fließtext beschrieben werden.
    
- Diagramme **DÜRFEN NICHT** lediglich Code wiederholen, sondern sollen Beziehungen oder Abläufe sichtbar machen.
    
- Diagramme **SOLLTEN** die dargestellten Zusammenhänge verständlicher machen, statt Informationen aus anderen Abschnitten unnötig zu duplizieren.
    
- Änderungen an der Implementierung, die die dokumentierte Architektur beeinflussen, **MÜSSEN** auch in der zugehörigen Markdown-Dokumentation berücksichtigt werden.
    
- Informationen **SOLLTEN** dem Abschnitt zugeordnet werden, dessen Themenbereich sie unmittelbar betreffen. Wiederholungen zwischen Abschnitten sind zu vermeiden.
    

### 🎯 Grundprinzip

Die Markdown-Dokumentation soll nach Möglichkeit folgende Zusammenhänge verständlich machen:

> **Wo befindet es sich? → Warum existiert es? → Wie funktioniert es? → Wofür ist es verantwortlich? → Unter welchen Bedingungen arbeitet es? → Wie durchläuft es seinen Lifecycle? → Wie fließen Daten durch es? → Mit welchen Komponenten ist es verbunden?**