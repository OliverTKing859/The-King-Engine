---
Datum: 23.07.2026
Aktualisiert: 24.08.2026
Siehe auch:
  - "[[Markdown Architektur]]"
  - "[[Markdown Formatierung]]"
  - "[[Markdown KI Regeln]]"
  - "[[Markdown Referenz]]"
tags:
  - Architecture
  - Markdown
---

# Markdown Dokumentations-Struktur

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

### 🎯 Begründung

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
