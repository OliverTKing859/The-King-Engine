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

Die **Markdown-Dokumentation** ist ein zentraler Bestandteil der Dokumentation innerhalb der **TKingEngine**,

als **eigener Layer** beschreibt wird. Geneinsam mit der **XML-Dokumentation** bildet sie die **Wissensgrundlage** der Engine nach **außen** dar und unterstützt sowohl **Entwickler** als auch **KI-Systeme (LLMs)** beim Verständnis eines **Architektur**

Beide **Dokumentationsarten** verfolgen unterschiedliche Aufgaben und ergänzen sich gegenseitig:

* Die `.md`\*Dokumentation beantwortet die Frage:
    
    > **„Warum existiert dieses System und wie funktioniert es?“**
        
* Die `XML-Summary` [[XML Architektur|Dokumentation]] beantwortet die Frage:
    
    > **„Was ist dieses Programmelement, welche Verantwortung besitzt es und wie wird es verwendet?“**
        

Während die **XML-Dokumentation** die **direkte Bedeutung** von `Klassen`, `Methoden` und `Eigenschaften`

weitere direkt im Quellcode beschreibt, dokumentiert die **Markdown-Dokumentation** die **Makro-Architektur**, das **Zusammenspiel ganzer Systeme**, explizite **Verantwortungen** und **Abgrenzungen (Nicht-Verantwortlichkeiten)** sowie **Lifecycles** und **Pipelines**.

Durch den gezielten **Einsatz** von **Diagrammen (z. B. Graphen)** bleiben selbst **komplexe Systeme** leicht **beschreibbar** und **wartbar**.

## 📖 Dokumentationsphilosophie

Die **Markdown-Dokumentation** der **TKingEngine** folgt einem **fragebasierten Dokumentationsmodell**. Anstatt freie Themen zu beschreiben, **beantwortet** jede **Dokumentation** eine feste Menge **semantisch definierter Fragen**. Dadurch entsteht eine **einheitliche Wissensrepräsentation**, die sowohl für **Entwickler** als auch für **KI-Systeme** leicht interpretierbar ist.

## 🎯 Ziel

* **Architekturentscheidungen festhalten:** Transparenz darüber schaffen, *warum* Systeme so gebaut wurden, wie sie sind.
    
* **Einarbeitung beschleunigen:** Entwicklern einen schnellen Einstieg und Interaktionsmöglichkeiten bieten.
    
* **Mensch & KI vereinen:** Sowohl für Entwickler nach mehrmonatigen Pausen als auch für LLMs sofort verständlich bleiben.
    
* **Fokus auf das Wesentliche:** Keine generischen Fließtexte oder belanglosen Standardbeispiele, sondern echte Identität, saubere Struktur und praxisnahe Relevanz.
    

## 📜 Allgemeine Regeln

* Informationen **SOLLTEN** nur einmal dokumentiert werden. Duplikate über mehrere Abschnitte hinweg SIND VERBOTEN.
    
* Nicht zutreffende Abschnitte **SOLLTEN** entfallen oder ausdrücklich als *„Nicht relevant“* gekennzeichnet werden.
    
* Diagramme **SOLLTEN** eingesetzt werden, wenn Prozesse, Lifecycles oder Datenflüsse dadurch verständlicher werden.
    

---

## 🎯 Begründung

Die Reihenfolge der Dokumentation ist bewusst fest definiert.

Sie folgt dem natürlichen Verständnisprozess eines Entwicklers oder KI-Systems:

1. **Wo befindet sich die Klasse?**
    
2. **Warum existiert sie?**
    
3. **Wie arbeitet sie?**
    
4. **Unter welchen Bedingungen arbeitet sie?**
    
5. **Wann arbeitet sie?**
    
6. **Mit wem arbeitet sie zusammen?**
    

Dadurch muss weder ein **Entwickler** noch ein **KI-System** entscheiden, an welcher Stelle

bestimmte **Informationen** zu erwarten sind.

Jeder Abschnitt beantwortet ausschließlich eine **klar definierte Fragestellung**.

Die Struktur dient daher nicht nur der **Lesbarkeit**, sondern gleichzeitig als **semantischer Prompt** für KI-Systeme.

Durch diese feste Reihenfolge entsteht langfristig eine **konsistente Wissensbasis** innerhalb **der gesamten Engine**.

---

## 📐 Dokumentationsstruktur

Jede Markdown-Dokumentation **SOLL** einer einheitlichen Grundstruktur folgen. Die Struktur definiert nicht nur die Reihenfolge der Inhalte, sondern auch die Fragen, die eine Dokumentation beantworten soll.

### 🏗️ Architektur

Beschreibt:

- **Wo befindet sich das System?**
    
- **Warum existiert es?**
    
- **Welche Beziehungen bestehen zu anderen Systemen?**
    
- **Warum wurde diese Architektur gewählt?**
    

### ⚙️ Funktionsmechanismus

Beschreibt:

- **Wie funktioniert das System?**
    
- **Welche Prozesse führt es aus?**
    
- **Welche Verantwortungen besitzt es?**
    
- **Wofür ist es ausdrücklich nicht verantwortlich?**
    
- **Welche Input- und Output-Daten fließen durch das System?**
    

### ⚠️ Verhalten

Beschreibt:

- **Wie verhält sich das System unter normalen Bedingungen?**
    
- **Welches Thread-Verhalten besteht?**
    
- **Welche Performance-Regeln oder Einschränkungen bestehen?**
    
- **Welche Voraussetzungen und Garantien gelten?**
    
- **Wie werden Fehler oder ungültige Zustände behandelt?**
    

### 🩷 Cycle

Beschreibt:

- **Welchen Lifecycle besitzt das System?**
    
- **Welche Aufgabe besitzt es innerhalb dieses Lifecycles?**
    
- **Was passiert, wenn einzelne Lifecycle-Schritte nicht ausgeführt werden?**
    

### 🐍 Pipeline

Beschreibt:

- **Wie fließen Daten, Events oder Commands durch das System?**
    
- **Welche Verarbeitungsschritte durchlaufen sie?**
    

Komplexere Abläufe **SOLLTEN** durch ein geeignetes Diagramm, beispielsweise ein Mermaid-Graph, dargestellt werden.

### 📂 Verweise

Beschreibt:

- **Mit welchen Komponenten, Klassen, Interfaces oder Systemen ist das System verbunden?**
    
- **Welche Abhängigkeiten und Beziehungen sind für das Verständnis relevant?**
    

Komplexe Beziehungen **SOLLTEN** durch geeignete Diagramme dargestellt werden.

---

## 📜 Dokumentationsregeln

- Jede Dokumentation **SOLL** nur Informationen enthalten, die für das Verständnis des beschriebenen Systems relevant sind.
    
- Architektur, Verantwortlichkeiten, Verhalten und Datenflüsse **MÜSSEN** aus dem tatsächlichen Code und den bekannten Architekturentscheidungen abgeleitet werden.
    
- **Nicht bestätigte Annahmen DÜRFEN NICHT** als bestehende Architektur dokumentiert werden.
    
- Verantwortlichkeiten und **Nicht-Verantwortlichkeiten** sollen ausdrücklich voneinander getrennt werden.
    
- Prozesse sollen als tatsächlicher Ablauf und nicht als allgemeine Beschreibung dargestellt werden.
    
- Diagramme **DÜRFEN NICHT** lediglich Code wiederholen, sondern sollen Beziehungen oder Abläufe sichtbar machen.
    
- Änderungen an der Implementierung, die die dokumentierte Architektur beeinflussen, **MÜSSEN** auch in der zugehörigen Markdown-Dokumentation berücksichtigt werden.
    

### 🎯 Grundprinzip

Die Markdown-Dokumentation soll nach Möglichkeit beantworten:

> **Wo ist es? → Warum existiert es? → Wie funktioniert es? → Wofür ist es verantwortlich? → Unter welchen Bedingungen arbeitet es? → Wie durchläuft es seinen Lifecycle? → Wie fließen Daten durch es? → Mit wem ist es verbunden?**

---
