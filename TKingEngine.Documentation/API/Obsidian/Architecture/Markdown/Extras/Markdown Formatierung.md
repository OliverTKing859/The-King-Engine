---
Datum: 23.07.2026
Aktualisiert: 24.08.2026
Siehe auch:
  - "[[Markdown Architektur]]"
  - "[[Markdown KI Regeln]]"
  - "[[Markdown Strukture]]"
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
