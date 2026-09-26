---
Datum: 23.07.2026
Aktualisiert: 24.08.2026
Siehe auch:
  - "[[Markdown Architektur]]"
  - "[[Markdown Referenz]]"
  - "[[Engine Emoji Vokabular]]"
tags:
  - Architecture
  - Formatting
  - Markdown
---

# Markdown Formatierung

Die **Markdown-Dokumentation** soll in der Dokumentation gut lesbar sein.

Aus diesem **Grund** erfolgt in die **TKingEngine** eine **einheitliche Formatierung**. **Ausnahmen** gibt es wenn es bestimmte Klassen mit **bestimmten eigen Regeln** gibt.

Das Muster befindet sich in der [[Markdown Referenz|Referenz]].

### 📜 Regeln

* `ILogger` **MUSS NICHT** aufgelistet werden, da es in der Theorie einfach `Console.Writeline:"";` ist.
    
    * `ILogger` **MUSS NICHT** als Architekturbeziehung dokumentiert werden, da Logging kein Bestandteil der eigentlichen Systemarchitektur ist.
     
* Eine Markdown-Dokumentation **MUSS** in der Reihenfolge sein, wie oben in der Struktur beschrieben.
    
    * Überschrift und die Haupt-Fragen **MÜSSEN** davor entsprechend dem Emoji-Vokabular gekennzeichnet werden. ([[Engine Emoji Vokabular|Siehe Emoji Vokabular]])
        
* Die Unter-Fragen **SOLLEN** nicht nach der Verarbeitung mit aufgeschrieben werden, **NUR** die Antwort
     
* Quellcode **SOLLTE** nur gezeigt werden, wenn dieser zum Verständnis der Architektur beiträgt.
    
* Markdown-Dateien **SOLLTEN** so geschrieben werden, dass sie sowohl von Menschen als auch von KI-Systemen ohne zusätzliche Erläuterung verstanden werden können.
     
* Die Stichpunkte **WERDEN** mit `*` erstellt.
     
* Bei jedem Stichpunkt, **WIRD** mindestens einer Zeile freigelassen.
     
* Die Stickpunkte die eine mit Unterpunkten antworten, MÜSSEN eine Reihe nach vorne gerückt
     
* Die Reihenfolge der Überschriften **MUSS** der Dokumentationsstruktur entsprechen. ([[Markdown Strukture|Siehe Markdown Struktur]])
     
* Jede Hauptüberschrift **MUSS** genau eine fachliche Bedeutung besitzen.
     
* Informationen **DÜRFEN NICHT** mehrfach in verschiedenen Abschnitten beschrieben werden.
     
* Nicht relevante Unterpunkte **SOLLTEN** entfernt oder ausdrücklich als **„Nicht relevant.“** gekennzeichnet werden.
     
* Jede Frage **BEANTWORTET** ausschließlich ihre eigene **Fragestellung**.
     
* Listen **SOLLTEN** verwendet werden, wenn Informationen besser strukturiert dargestellt werden können.
     
* Fließtexte **SOLLTEN** verwendet werden, wenn Zusammenhänge erklärt werden müssen.
     
* Mermaid **SOLLTEN** eingesetzt werden, wenn Prozesse oder Datenflüsse dadurch leichter verständlich werden.
     
* Bei den Mermaid **SOLLEN** nicht `<|..` und `..|>` geschrieben werden, sondern `-->` werden.
     
* Bei den Mermaids **NIEMALS** die Pfeile von Links nach Rechts schreiben.
     
* Bei Interface, Struct Darstellung `.->` **VERWENDEN**.
     
* Bei Abstraction Darstellung `==>` **VERWENDEN**.
     

### 🎯 Begründung

Eine **einheitliche Formatierung** sorgt dafür, dass jede **Dokumentation** unabhängig vom Autor denselben Aufbau besitzt.

Dadurch können **Informationen** schneller gefunden werden, ohne die **gesamte Datei** lesen zu müssen.

Die Dokumentation soll nicht literarisch wirken, sondern **technische Informationen** möglichst eindeutig transportieren.

Markdown dient dabei nicht nur der **Dokumentation für Entwickler**, sondern gleichzeitig als strukturierte **Wissensrepräsentation für KI-Systeme**.

Aus diesem Grund besitzt **jede Überschrift** eine feste **semantische Bedeutung** und darf **nicht** beliebig **umfunktioniert** werden.

## Markdown Struktur

Jede System- oder Klassendokumentation hält folgende Standard-Reihenfolge ein:

```Markdown
* 🏗️ Architektur
    
    * ❓ Wo befindet sich diese Klasse?
        
        * ❔ **Engine Layer**
              
        * ❔ **Klasse**  
              
        * ❔ **Verwendete Abstraktionen**  
              
    * ❓ Warum existiert diese Klasse?
        
    * ❓ Welche Beziehungen hat die Klasse zu anderen Klassen?
        
        * ❔ **Klassenabhängigkeiten**:
            
            * ❔ **Unterklassenabhängigkeiten**
                
        * ❔ **Verträge / Schnittstellen**
            
        * ❔ **Klasseneigenschaften**
            
        * ❔ (Optional) **Klassenspezifische Eigenschaften**
            
    * ❓ Warum wurde diese Architektur entschieden?
        
        * ❔ Warum wurde diese Umgesetzt?
            
        * ❔ Hätte es alternativen gegeben? (falls vorhanden)
            
    * ❓ Fehlerverhalten?
        
        * ❔ Was passiert genau bei Exception Fehlern?
            
        * ❔ Werden Fehler behandelt oder weitergegeben?
            
* ⚙️ Funktionsmechanismus
    
    * ❓ Wie funktioniert die Klasse?
        
        * ❔ Welche Aufgabe hat diese Klasse
            
        * ❔ Was passiert wenn sie die Aufgabe nicht tätigt?
            
    * ❓ Welche Prozesse führt sie aus?
        
        * ❔ Was ist seine Aufgabe?
            
        * ❔ Was darf sie nicht tätigen?
            
        * ❔ Macht sie für eine andere Klasse Aufgaben oder für sich?
            
    * ❓ Welche Verantwortungen besitzt die Klasse?
        
        * **Verantwortlich für**:
            
            * ❔ Wofür ist sie verantwortlich? 
            
        * **Nicht Verantwortlich für**:
            
            * ❔ Wofür ist sie ausdrücklich nicht verantwortlich?
            
        * **Andere Klassen sind verantwortlich für**:
            
            * ❔ Welche Aufgaben gehören bewusst anderen Klassen?
            
    * ❓ Welche `IO-Daten`(`Input & Output`) Daten fließen durch?
        
        * **Input**:
            
            * ❔ Wie ist der `Input`?
            
        * **Output**:
            
            * ❔ Wie ist der `Output`?
            
        * **Datenfluss**:
            
            * ❔ Wie ist der Datenfluss?
            
* ⚠️ Verhalten
    
    * ❓ Welches Thread-Verhalten besteht?
        
        * ❔ Welche Threads-Verhalten ist das? (Auswahl)
            
            * **⚠️ Einschränkungen & Warnungen**
                
            * **♻️ Thread-Sicher (Thread-Safe)**
                
            * **❗Nicht-Thread-Sicher (Not-Thread-Safe)**
                
            * **⛔ Nur Haupt-Thread (Main Thread)**
                
            * **🔒 Intern Synchronisiert**
                
        * ❔ Warum ist dieses Verhalten so?
            
    * ❓ Hat es besondere Performance Regeln?
        
    * ❓ Gibt es bestimmte Vorraussetzungen?
        
    * ❓ Welche Garantien, Invarianten und Regeln gelten?
        
        * **Garantien**:
            
            * ❔ Welche Zustände garantiert die Klasse?
                
        * **Invarianten**:
            
            * ❔ Welche Invarianten besteht in diese Klasse?
                
        * **Welche Regeln**:
            
            * ❔ Welche Regeln dürfen niemals verletzt werden?
                
            * ❔ Gibt es eine feste Reihenfolge oder Abhängigkeiten?
                
* 🩷 Cycle
    
    * ❓ Was ist ihr Cycle?
    
    * ❓ Welche Aufgabe hat die Klasse in diesem Cycle?
    
    * ❓ Was passiert wenn die Klasse diesen Cycle nicht abarbeitet?
    
* 🐍 Pipeline
    
    * ❓ Wie ist von der Klasse ihre Verbindung zu anderen Daten? (In Form eines Mermaid Diagramms)
        
        * ❔ Was beschreibt das Diagramm?
            
        * 🗺️ Mermaid Diagram
            
* 📂 Verweise
    
    * ❓ Wie sieht die Verbindung der Klasse zu anderen Daten/Komponenten aus?
        
        * **Mermaid Diagram**:
            
            * ❔ Wie sind sie miteinander verweist?
                
        * **Interfaces**:
            
        * **Enums**:
            
        * **Klassen**:
            
        * **Systeme**:
                
* 📄 Weitere relevante Dokumentation
    
```
