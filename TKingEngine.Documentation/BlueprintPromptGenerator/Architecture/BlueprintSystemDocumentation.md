# 📘 `System Name` Dokumentation

---

## 🤖 AI-Anweisungen

Füge Dokumentation nur hinzu, wenn sie Wartbarkeit, Lesbarkeit oder das Architekturverständnis verbessert.

Die Dokumentation muss grundsätzlich auf Deutsch verfasst werden.

### Sprachregeln

Die Dokumentation richtet sich an Engine-Entwickler und wird vollständig auf Deutsch geschrieben.

Technische Bezeichner bleiben jedoch immer in ihrer Originalschreibweise erhalten:

* Klassen (`EngineFrameLifecycle`)
* Interfaces (`IFrameLifecycle`)
* Structs (`FrameContext`)
* Enums (`FrameState`)
* Methoden (`BeginFrame()`)
* Properties (`DeltaTime`)
* Namespaces (`TKingEngine.Core.Frame`)
* Systeme (`RenderSystem`, `InputSystem`)
* Module (`RenderModule`)
* APIs und Bibliotheken (`Silk.NET`, `OpenGL`, `Vulkan`)
* Design-Patterns (`Service Locator`, `Event Bus`, `Dependency Injection`)

### Übersetzungsregel

Architekturbegriffe dürfen auf Deutsch beschrieben werden:

| Deutsch               | Original         |
| --------------------- | ---------------- |
| Lebenszyklus          | Lifecycle        |
| Zustandsverwaltung    | State Management |
| Ereignisweiterleitung | Event Routing    |
| Datenfluss            | Data Flow        |
| Abhängigkeiten        | Dependencies     |
| Verantwortlichkeiten  | Responsibilities |
| Pipeline              | Pipeline         |
| Threading-Modell      | Threading Model  |

Code-Bezeichner dürfen niemals übersetzt oder eingedeutscht werden.

#### Beispiel

Gut:

> Das `RenderSystem` verarbeitet Render-Kommandos und erzeugt GPU-Ausgaben.

Nicht erwünscht:

> Das RenderSystem verarbeitet Darstellungs-Kommandos.

Verwende prägnante technische Erklärungen anstelle langer beschreibender Texte.

---

## 🎨 Regeln für Dokumentationsstil & Lesbarkeit (WICHTIG)

Zur Verbesserung von Lesbarkeit und Entwicklererfahrung MUSS die KI folgende Regeln anwenden:

---

### ✨ 1. Prinzip: Visuelle Klarheit zuerst

Dokumentation ist nicht nur Information – sie ist Orientierung.

Deshalb:

* Strukturierte Blöcke statt langer Absätze
* Einrückungen und Gruppierungen verwenden
* Konzepte klar voneinander trennen
* Schnelles Scannen ermöglichen

---

### 🎯 2. Regeln für Emojis

Emojis sind ausschließlich als semantische Marker erlaubt.

#### Erlaubte Verwendung

* Abschnittsüberschriften
* Konzeptgruppierung
* Warnungen oder Einschränkungen

#### Standard-Zuordnung

* 📌 Zusammenfassung / Zweck
* ⚙️ Verantwortlichkeiten
* 🚫 Nicht-Verantwortlichkeiten
* 📥 Eingaben
* 📤 Ausgaben
* 🔄 Pipeline
* 📦 Abhängigkeiten
* 🧠 Architektur
* ⚠️ Einschränkungen
* 🧵 Threading
* 🧪 Sonderfälle

#### Nicht erlaubt

* Emoji-Spam
* Verspielter Schreibstil
* Dekorative Nutzung

---

### 📐 3. Konsistente Struktur

Alle Dokumente müssen einer vorhersehbaren Struktur folgen:

* Gleiche Abschnittsreihenfolge
* Gleiche Überschriftenlogik
* Gleiche Einrückungen
* Gleicher Bullet-Point-Stil

> Ziel ist die sofortige Wiedererkennbarkeit jeder System-Dokumentation.

---

### 🧠 4. Priorität bei der Lesbarkeit

Bei Konflikten gilt folgende Reihenfolge:

1. Klarheit
2. Strukturelle Konsistenz
3. Technische Korrektheit
4. Ausführlichkeit

---

### 🧾 5. Formatierungsregeln

* Kurze Absätze (max. 3–5 Zeilen)
* Aufzählungen bevorzugen
* Wichtige Begriffe mit `Code-Formatting` hervorheben
* `---` nur zwischen Hauptabschnitten verwenden
* Keine erzählerische Sprache

---

### 🎨 6. Stil-Modi

Die KI darf pro Dokument genau einen Stil wählen.

#### 🟢 Minimal-Modus

* Keine Emojis
* Streng technisch
* Optimal für Produktionscode

#### 🟡 Ausgewogener Modus (STANDARD)

* Dezente Emoji-Nutzung
* Klare Struktur
* Beste Balance zwischen Lesbarkeit und Technik

#### 🔴 Erweiterter Modus

* Stärkere visuelle Gruppierung
* Fokus auf Navigation
* Geeignet für Onboarding und Architekturübersichten

---

## 📌 Kurzbeschreibung

Kurzer technischer Überblick über das System.

* Was macht das System?
* Welche Rolle hat es?
* Keine Implementierungsdetails.

---

## 📌 Zweck

Warum existiert dieses System?

* Welches Problem löst es?
* Warum ist es Teil der Engine-Architektur?

---

## ⚙️ Verantwortlichkeiten

Definiere klar, wofür das System verantwortlich ist.

Verantwortlichkeiten müssen eindeutig und isoliert sein.

---

## 🚫 Nicht-Verantwortlichkeiten

Definiere explizit, was das System nicht übernimmt.

Dies verhindert Feature-Creep und überladene Systeme.

---

## 📦 Ownership

Definiert Besitzverhältnisse und Lebenszyklen.

### Besitzt

Welche Objekte oder Ressourcen werden erzeugt und zerstört?

### Besitzt nicht

Welche Objekte werden lediglich verwendet?

### Lebensdauer

Wann wird das System:

* erstellt
* aktiviert
* freigegeben (`Dispose`)
* neu erstellt

---

## 🧵 Threading-Modell

Beschreibt Thread-Garantien und Einschränkungen.

### Thread-Affinität

* Main Thread
* Render Thread
* Worker Thread
* Multi-Threaded
* Thread-Agnostisch

### Thread-Sicherheit

* Ja
* Nein
* Teilweise

### Synchronisationsregeln

* Locks
* Atomare Operationen
* Concurrent Collections
* Immutable Data
* Double Buffering
* Message Queues

### Einschränkungen

* Main Thread niemals blockieren
* Kein GPU-Zugriff außerhalb des Render Threads
* Keine Async-Operationen während des Shutdowns

---

## 🧠 Architektur

Architekturüberblick auf hoher Ebene.

### Layer

* Abstractions
* Core
* Modules
* Infrastructure
* Root

### Architekturstil

* OOP
* ECS
* Data-Oriented
* Event-Driven
* Service-Based
* Pipeline-Based

### Datenfluss

`Input → Verarbeitung → Transformation → Output`

---

## 🧩 Zentrale Datenstrukturen

Beschreibe wichtige:

* Structs
* Klassen
* Handles
* Registries
* Caches
* Container

---

## 🔄 System-Pipeline

> Nur verwenden, wenn ein sinnvoller Ausführungsablauf existiert.

### Pipeline-Diagramm

```mermaid
graph TD
    A[Eingabe] --> B[Verarbeitung]
    B --> C[Validierung]
    C --> D[Laufzeitausführung]
    D --> E[Ausgabe]
```

### Pipeline-Beschreibung

1. Eingabe erreicht das System
2. Validierung und Transformation
3. Laufzeitverarbeitung
4. Ausgabeweiterleitung
5. Fehlerbehandlung

---

## 📥 Eingaben / 📤 Ausgaben

### Eingaben

Welche Daten gelangen in das System?

### Ausgaben

Welche Daten verlassen das System?

---

## 📦 Abhängigkeiten

### Interne Abhängigkeiten

Engine-Systeme und Module.

### Externe Abhängigkeiten

Bibliotheken, Frameworks und APIs.

---

## 🧠 Zustand & Determinismus

### Stateful

* Ja / Nein

### Deterministisch

* Vollständig
* Teilweise
* Nicht deterministisch

### Frame-Abhängigkeit

* Frame-Dependent
* Fixed
* Independent

### Zufälligkeit

* Ja
* Nein
* Seeded

---

## ⚡ Performance-Eigenschaften

### Komplexität

* O(1)
* O(log n)
* O(n)

### Allokationsregeln

* Keine Frame-Allokationen
* Pooling erforderlich
* Stack bevorzugt

### Hot Paths

* Kritische Laufzeitbereiche

---

## ⚠️ Einschränkungen

* Technische Grenzen
* Speichergrenzen
* API-Limitierungen
* Plattformabhängigkeiten

---

## 🚨 Fehlerbehandlung

### Behebbare Fehler

### Fatale Fehler

### Validierungsregeln

---

## 🧪 Sonderfälle

* Leere Zustände
* Fehlende Abhängigkeiten
* Doppelte Registrierungen
* Ungültige Handles
* Race Conditions

---

## 🔧 Erweiterbarkeit

### Unterstützte Erweiterungen

* ...

### Unsichere Änderungen

* ...

---

## 🛡️ Sicherheits- & Stabilitätsregeln

* Keine unsichere Pointer-Exposition
* Externe Eingaben validieren
* Doppeltes Dispose verhindern

---

## 📖 Ausführliche Beschreibung

Detaillierte Erklärung von:

* internem Verhalten
* Lebenszyklus
* Ownership-Regeln
* Architekturentscheidungen
* Optimierungsstrategien
* Designphilosophie

---

# 🧭 Ziel dieser Dokumentation

Das Ziel ist eine Dokumentation, die:

* leicht lesbar ist 👀
* schnell gescannt werden kann ⚡
* architektonische Zusammenhänge sichtbar macht 🧠
* langfristig wartbar bleibt 🔧
* wie eine Engine-Bibel funktioniert statt wie eine trockene API-Referenz
