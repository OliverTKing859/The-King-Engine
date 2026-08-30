---
Datum: 26.07.2026
Siehe auch:
  - "[[Engine Architektur]]"
  - "[[Engine Emoji Vokabular]]"
  - "[[Engine Lifecycle]]"
  - "[[Engine Module Lifecycle]]"
  - "[[Engine Schichtensystem]]"
  - "[[Engine Threading]]"
  - "[[XML Formatierung]]"
  - "[[XML Referenz]]"
tags:
  - Documentation
  - Engine
  - TKE
  - Module
  - Threading
---

# 🧵 Engine Threading

> Standardmäßig sind alle Programmelemente der **TKingEngine** **nicht thread-sicher**.

Die Threading-Regeln sind **Engine-universell** und gelten unabhängig davon,

ob die jeweilige Eigenschaft innerhalb einer XML-Dokumentation,

Markdown-Dokumentation oder einer anderen technischen Dokumentation beschrieben wird.

---

## 📜 Regeln

* Alle Programmelemente gelten standardmäßig als **Not Thread-Safe**, sofern die Dokumentation nichts anderes angibt.
    
* **Not Thread-Safe** wird **nicht** explizit in der XML-Dokumentation erwähnt.
    
* Nur **Abweichungen vom Standard** werden dokumentiert.
    
* Thread-Eigenschaften gehören ausschließlich in `<remarks>`, wenn sie für die korrekte Verwendung relevant sind.
    

---

## 📋 Zu dokumentierende Ausnahmen

### ⚠️ Einschränkungen & Warnungen

**Wichtiger Warnmarker:** Signalisiert Architektur-Ausnahmen, Thread-Grenzen oder kritische Schichten-Restriktionen.

### ♻️ Thread-Sicher (Thread-Safe)

Signalisiert, dass eine Komponente oder Methode bedenkenlos von mehreren Threads gleichzeitig aufgerufen werden kann.

### ❗ Nicht-Thread-Sicher (Not-Thread-Safe)

Signalisiert, dass eine Komponente oder Methode nicht von mehreren Threads gleichzeitig aufgerufen werden sollte.

### ⛔ Nur Haupt-Thread (Main Thread)

**Kritischer Marker:** Signalisiert, dass eine Komponente exklusiv auf dem Engine-Main-Thread aufgerufen werden muss.

### 🔒 Intern Synchronisiert

Kennzeichnet Komponenten, die intern über Locks oder Mutexe selbst für ihre Thread-Sicherheit sorgen.

---

## 🎯 Begründung

Die überwiegende Mehrheit der Engine besteht aus normalen Datenstrukturen und Verwaltungsobjekten, die keine interne Synchronisation besitzen.

Eine explizite Kennzeichnung jeder Klasse als **Not Thread-Safe** würde keinen zusätzlichen Informationsgewinn liefern und die Dokumentation unnötig verlängern.

Stattdessen wird **Not Thread-Safe** als allgemeiner Standard der Engine definiert.

Dokumentiert werden ausschließlich bewusste Abweichungen von diesem Standard.

---

## 📂 Verwendung in der XML-Dokumentation

Thread-Eigenschaften werden in der XML-Dokumentation nur dann angegeben,

wenn sie für die korrekte Verwendung eines Programmelements relevant sind.

Die konkrete Platzierung innerhalb einer XML-Dokumentation wird in [[XML Formatierung|XML Formatierung]] beschrieben.

Die Muster für konkrete Programmelemente befinden sich in [[API/Obsidian/Architecture/XML/Extras/XML Referenz|XML Referenz]].