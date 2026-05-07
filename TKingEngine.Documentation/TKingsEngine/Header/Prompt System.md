# Dokumentation Titel: 'Klasse / System / Subsystem'

## Kurzbeschreibung

// Kurze, präzise technische Zusammenfassung (max 3–5 Sätze)
// Kein Gelaber, nur relevante Infos

---

## Zweck

// Was ist das Ziel dieses Systems?
// Warum existiert es?

---

## Verantwortlichkeiten

// Klare Verantwortungsbereiche (keine Überschneidungen!)
// Was genau macht der Manager
// Was genau macht das eigentliche System?

*
*
*

### Nicht-Verantwortlichkeiten

// Was dieses System EXPLIZIT NICHT macht
// Sehr wichtig für AI, verhindert Overengineering

*
*
*

---
 
## Architektur

// High-Level Aufbau:
// - Layer?
// - ECS / OOP?
// - Datenfluss?

---

## Datenstrukturen

// Definiere zentrale Daten (Structs, Klassen, etc.)

// Beispiel
struct ExampleData
{
    public int Id;
    public Vector3 Position;
}

---

## Pipeline des Systems

### Pipeline

// Schreibe diese Pipeline mit Mermaids Graph TD auf

```mermaid
graph TD
    A[A Example] --> B[B Test]
    B --> C[C Test]
    C --> D[D Test]
    C --> E[E Test]
    D[D Test] --> F[F Goal]
    E[E Test] --> F[F Goal]
```

### Pipeline Beschreibung

// Schritt für Schritt erklären:
// 1. Input wird ...
// 2. Dann passiert ...
// 3. Fehlerfälle: ...

---

## Inputs / Outputs

### Inputs

// Welche Daten kommen rein?

### Outputs

// Welche Daten gehen raus?

---

## Abhängigkeiten

// Externe Systeme / Libraries

*
*
*

---

## State / Determinismus

// Ist das System deterministisch?
// Darf es Random nutzen?
// Ist es frame-dependent?

## Constraints (falls vorhanden)

// Technische Einschränkungen 

* Performance Limits (z.B. O(n), keine Allokationen)
* Threading Regeln
* Speicherregeln

---

## Fehlerfälle / Edge Cases

// Was kann schiefgehen?

*
*
*

---

## Erweiterbarkeit

// Wie kann das System erweitert werden?

---
## Coding Konventionen

// Spezifisch für diese Klasse/System
// Kommentar-Stil, Namenskonventionen etc.

---

## Offene Punkte / TODOs

// Was ist noch nicht implementiert?
// Was muss noch optimiert werden?

*
*
*

---

## Lange Beschreibung (was genau macht mein System da)

---

## Erstellung / Aktualisierung der Dokumentation
| Version | Datum | Kurze Beschreibung |
|---|---|---|
| 1.0 | 01-01-2026 | Beispiel wurde hinzugefügt |

