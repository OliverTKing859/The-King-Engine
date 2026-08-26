---
Datum: 22.07.2026
Aktualisiert: 24.08.2026
Siehe auch:
  - "[[XML Formatierung]]"
  - "[[XML KI Regeln]]"
  - "[[XML Referenz]]"
tags:
  - Architecture
  - XML
---

# 📖 XML Architektur

Die **XML-Dokumentation** ist ein zentraler Bestandteil der Dokumentation innerhalb der **TKingEngine**.

Gemeinsam mit der **Markdown-Dokumentation** bildet sie die Wissensgrundlage der Engine und

unterstützt sowohl Entwickler als auch KI-Systeme beim Verständnis des Quellcodes.

Beide Dokumentationsarten verfolgen dabei unterschiedliche Aufgaben und ergänzen sich gegenseitig:

- Die `.md`-[[Markdown Architektur|Dokumentation]] beantwortet die Frage:
    
    > **„Warum existiert dieses System und wie funktioniert es?“**
        
- Die `XML-Summary` Dokumentation beantwortet die Frage:
    
    > **„Was ist dieses Programmelement, welche Verantwortung besitzt es und wie wird es verwendet?“**
        

Während die **Markdown-Dokumentation** die Architektur und das Zusammenspiel ganzer Systeme beschreibt,

dokumentiert die XML-Summary die Bedeutung einzelner `Klassen`, `Methoden`, `Eigenschaften` und

weiterer Programmelemente direkt im Quellcode.

Dadurch bleibt die wichtigste Dokumentation immer unmittelbar dort verfügbar, wo sie benötigt wird.

---

## 🎯 Ziel

Die **XML*Dokumentation** verfolgt mehrere Ziele:

* Sie **beschreibt** die Verantwortung eines Programmelements.
    
* Sie **erleichtert** Entwicklern das Verständnis des Quellcodes.
    
* Sie **unterstützt** LLMs beim korrekten Interpretieren der Engine-Architektur.
    
* Sie **verbessert** die Lesbarkeit der öffentlichen API.
    
* Sie **reduziert** Missverständnisse über die Aufgabe einzelner Klassen und Methoden.
    

XML-Summaries beschreiben **nicht**, wie ein Algorithmus implementiert wurde.

Stattdessen dokumentieren sie **die Identität, Verantwortung und den vorgesehenen Verwendungszweck** eines Programmelements.

---

## 📑 Summary-Struktur

Grundsätzlich **SOLLTE** jedes Programmelement dokumentiert werden, dessen Aufgabe nicht unmittelbar aus seinem Namen hervorgeht.

Hierzu gehören insbesondere:

* `Classes`
    
* `Structs`
    
* `Interfaces`
    
* `Fields`
    
* `Properties`
    
* `Constructors`
    
* `Methods`
    
* `Events`
    

Je größer die Verantwortung eines Programmelements ist, desto ausführlicher **SOLLTE** auch seine XML-Dokumentation ausfallen.

Kleine Felder oder einfache Properties benötigen häufig lediglich eine kurze Definition.

Größere Klassen oder öffentliche APIs dagegen profitieren von einer ausführlichen Dokumentation mit zusätzlichen XML-Tags.

### 📜 Regeln

* Jedes öffentliche Programmelement **MUSS** eine XML-Dokumentation besitzen.
    
* Engine-interne Kernsysteme **SOLLTEN** unabhängig von ihrer Sichtbarkeit dokumentiert werden.
    
* Private Felder und Methoden **SOLLTEN** dokumentiert werden, wenn ihre Aufgabe nicht unmittelbar verständlich ist.
    
* Die XML-Dokumentation **MUSS** in **US-Englisch** geschrieben werden.
    
* XML-Kommentare **MÜSSEN** die Verantwortung eines Programmelements beschreiben und **DÜRFEN NICHT** dessen komplette Implementierung erklären.
    
* Die `<summary>` **beschreibt** die Identität und Hauptverantwortung eines Programmelements.
    
* Zusätzliche Informationen **gehören** in `<remarks>`.
    

---

## 🎯 Begründung

Die XML-Dokumentation dient als unmittelbare Beschreibung des Quellcodes.

Da sie direkt im Code vorhanden ist, kann sie von Entwicklern, IDEs, Dokumentationsgeneratoren und KI-Systemen gleichermaßen verwendet werden.

Im Gegensatz zur Markdown-Dokumentation beschreibt sie keine vollständigen Systeme,

sondern ausschließlich das jeweilige Programmelement selbst.

---
