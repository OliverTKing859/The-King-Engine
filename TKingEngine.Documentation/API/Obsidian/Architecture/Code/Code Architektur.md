---
Datum: 20.07.2026
Aktualisiert: 24.08.2026
Siehe auch:
  - "[[Code Formatierung]]"
  - "[[Code KI Regeln]]"
tags:
  - Architecture
  - Code
---

# 🧱 Klassen Code Architektur

Jede Klasse innerhalb der **TKingEngine** folgt einer einheitlichen Struktur. Ziel dieser Struktur ist es, den Quellcode langfristig **lesbar**, **konsistent**, **leicht navigierbar** und **ästhetisch** zu halten.

Eine konsistente Klassenstruktur erleichtert sowohl Entwicklern als auch KI-Systemen das Verständnis der Engine. Unabhängig davon, welche Klasse geöffnet wird, soll ihre Organisation unmittelbar erkennbar sein.

---

## 🗂️ Klassenstruktur

Die Klassenstruktur der **TKingEngine** folgt einer festen Organisation, die Lesbarkeit, Konsistenz und eine schnelle Navigation innerhalb des Quellcodes fördert.

Nahezu alle Klassen innerhalb der Engine verwenden dieselbe Grundstruktur.

Dadurch befinden sich Felder, Properties, Konstruktoren und Methoden stets an derselben Position.

Nicht jede Klasse benötigt jeden Abschnitt. Falls ein Abschnitt nicht benötigt wird, kann er entfallen.

Die Reihenfolge der vorhandenen Abschnitte bleibt jedoch unverändert.

Der Code wird bewusst großzügig formatiert. Zusätzliche Leerzeilen und eine klare Trennung logischer Bereiche verbessern die Übersichtlichkeit und erleichtern das spätere Erweitern der Klasse.

Dieser Stil kann zwar zu einer höheren Zeilenanzahl führen, erhöht jedoch die Wartbarkeit erheblich.

Da moderne Programmiersprachen und Werkzeuge den Umgang mit umfangreichen Dateien erleichtern, wird dieser Nachteil bewusst in Kauf genommen.

Innerhalb eines logischen Codeblocks **SOLLTEN** zusammengehörige Deklarationen, Parameter oder Zuweisungen vertikal ausgerichtet werden.

Dadurch entstehen gut erkennbare visuelle Spalten, welche die Lesbarkeit zusätzlich verbessern.

Eine Klasse besteht aus mehreren klar definierten Blöcken.

### 📜 Standard-Reihenfolge

- [Using](<Code Formatierung#📂 USING>)
- [Fields](<Code Formatierung#📄 FIELDS und PROPERTIES>)
- [Properties](<Code Formatierung#📄 FIELDS und PROPERTIES>)
- [Events](<Code Formatierung#🎆 EVENTS>) *(falls vorhanden)*
- [Constructor](<Code Formatierung#🐣 CONSTRUCTOR>)
- [Methods / Functions](<Code Formatierung#⚙️ METHODS / FUNKTION>) ¹
- [Helper](<Code Formatierung#👋 HELPER>) *(falls erforderlich)*

### 🎯 Begründung

Jeder Abschnitt besitzt eine klar definierte Aufgabe und Position innerhalb einer Klasse.

Dadurch reduziert sich die Suchzeit erheblich, da Entwickler und KI-Systeme nicht überlegen müssen, an welcher Stelle sich ein bestimmter Bestandteil befindet.

Die Reihenfolge der Blöcke **SOLLTE** innerhalb der gesamten Engine konsistent eingehalten werden.

---

## 🎲 Die Blöcke

Die einzelnen Bestandteile der Klassenstruktur sowie deren konkrete Formatierung befinden sich in [[Code Formatierung]].

Die Regeln für die Verwendung dieser Struktur durch KI-Systeme befinden sich in [[Code KI Regeln]].

---

## 🧭 Architekturprinzip

Die Klassenstruktur trennt bewusst zwischen **Deklaration**, **Initialisierung**, **öffentlicher Funktionalität** und **interner Hilfslogik**.

Dadurch entsteht innerhalb einer Klasse eine klare vertikale Hierarchie:

1. Abhängigkeiten und Namespaces
2. Interner Zustand
3. Öffentliche Eigenschaften und Ereignisse
4. Initialisierung
5. Funktionalität
6. Interne Hilfslogik

Die Struktur soll nicht lediglich ein optisches Muster darstellen.

Sie definiert eine einheitliche Erwartung darüber, **wo welche Art von Code innerhalb einer Klasse zu finden ist**.

Dadurch wird die Navigation innerhalb großer Klassen vorhersehbar und konsistent.

---

## 🎯 Ziel

Die Code-Architektur der **TKingEngine** verfolgt insbesondere folgende Ziele:

- **Lesbarkeit**
- **Konsistenz**
- **Navigation**
- **Wartbarkeit**
- **klare Trennung von Verantwortlichkeiten**
- **bessere Verständlichkeit für Entwickler**
- **bessere Interpretierbarkeit durch KI-Systeme**

Die Struktur soll dabei nicht verhindern, dass Klassen wachsen oder komplexere Systeme enthalten.

Stattdessen soll selbst umfangreicher Code innerhalb einer Klasse einer vorhersehbaren Ordnung folgen.