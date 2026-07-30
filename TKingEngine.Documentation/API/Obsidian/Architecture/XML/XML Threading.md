---
Datum: 28.07.2026
Siehe auch:
  - "[[XML Architektur]]"
  - "[[XML Emoji Vokabular]]"
  - "[[XML Muster]]"
Tags: 
  - Threads
  - XML
---


### 🧵 Threading

> Standardmäßig sind alle Programmelemente der **TKingEngine** **nicht thread-sicher**.

#### 📜 Regeln

* Alle Programmelemente gelten standardmäßig als **Not Thread-Safe**, sofern die Dokumentation nichts anderes angibt.
    
* **Not Thread-Safe** wird **nicht** explizit in der XML-Dokumentation erwähnt.
    
* Nur **Abweichungen vom Standard** werden dokumentiert.
    
* Thread-Eigenschaften gehören ausschließlich in `<remarks>`, wenn sie für die korrekte Verwendung relevant sind.
    

#### Zu dokumentierende Ausnahmen

* 🎯 **Main Thread Only** – Das Programmelement darf ausschließlich vom Main Thread verwendet werden.
    
* ✅ **Thread-Safe** – Gleichzeitiger Zugriff aus mehreren Threads wird unterstützt.
    
* 🔒 **Internally Synchronized** – Thread-Sicherheit wird durch interne Synchronisation gewährleistet.
    

### 🎯 Begründung

Die überwiegende Mehrheit der Engine besteht aus normalen Datenstrukturen und Verwaltungsobjekten, die keine interne Synchronisation besitzen. Eine explizite Kennzeichnung jeder Klasse als **Not Thread-Safe** würde keinen zusätzlichen Informationsgewinn liefern und die Dokumentation unnötig verlängern.

Stattdessen wird **Not Thread-Safe** als allgemeiner Standard der Engine definiert. Dokumentiert werden ausschließlich bewusste Abweichungen von diesem Standard.
