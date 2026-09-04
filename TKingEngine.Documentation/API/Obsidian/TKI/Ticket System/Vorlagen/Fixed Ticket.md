---
Datum: 01.09.2026
Siehe auch:
  - "[[Ticket System]]"
  - "[[API/Obsidian/TKI/Ticket System/Vorlagen/Normal Ticket]]"
  - "[[API/Obsidian/TKI/Ticket System/Vorlagen/Refining Ticket]]"
Tags:
  - TKI
  - Agency
  - Ticket
---

# 🐛 TKI – Fixed Ticket

> Ein Fixed Ticket beschreibt die Untersuchung und Behebung eines bestehenden Fehlers.

---

## 🎯 Zweck

Ein Fixed Ticket wird verwendet, wenn TKE ein Verhalten zeigt, das nicht dem erwarteten Zustand entspricht.

Typische Beispiele:

- Crash
    
- falsches Verhalten
    
- fehlerhafte Berechnung
    
- Lifecycle-Fehler
    
- Speicherfehler
    
- Rendering-Fehler
    
- Race Condition
    
- Regression
    
- unerwarteter Zustand
    

Ein Fixed Ticket dient der **Fehlerbehebung**.

---

## 🧱 Aufbau

```text
--- Ticket
Name:
Datum:
Typ: Fixed Ticket

--- Data
Thema:

Bug:

--- Info
Fehler:

Aufgabe:

Referenzen:

--- Goal
Ziel:

--- Addition
Zusatz Informationen
```

---

## 📋 Felder

### 🎫 Ticket

#### `Name`

Eindeutige Ticketnummer.

Format:

```text
TKT-0001
```

#### `Datum`

Datum der Erstellung.

#### `Typ`

Muss lauten:

```text
Fixed Ticket
```

---

### 📊 Data

#### `Thema`

Thematischer Bereich des Fehlers.

Beispiel:

```text
TKE.Graphics Schicht
```

#### `Bug`

Kurze Bezeichnung des Fehlertyps.

Beispiel:

```text
Lifecycle Fehler
```

oder:

```text
Memory Leak
```

Die konkrete Bug-Klassifikation ist nicht fest auf eine bestimmte Liste beschränkt.

---

### ℹ️ Info

#### `Fehler`

Beschreibt das beobachtete Fehlverhalten.

Dabei sollte möglichst klar werden:

- Was passiert?
    
- Wann passiert es?
    
- Was wäre stattdessen zu erwarten?
    
- Ist der Fehler reproduzierbar?
    

#### `Aufgabe`

Beschreibt den Auftrag zur Fehlerbehebung.

Dabei geht es nicht nur darum, das sichtbare Symptom zu beseitigen.

TKI soll nach Möglichkeit die Ursache des Fehlers verstehen und beheben.

#### `Referenzen`

Relevante Stellen des Projekts.

Beispielsweise:

```text
TKE.Graphics
Renderer
Swapchain
Camera
Program.cs
```

Auch Logs, Tests oder andere Tickets können referenziert werden.

---

### 🎯 Goal

#### `Ziel`

Beschreibt den erwarteten Zustand nach der Fehlerbehebung.

Beispiel:

```text
Der Graphics-Lifecycle soll korrekt initialisiert und beendet werden,
ohne dass Ressourcen vorzeitig freigegeben werden.
```

---

### ➕ Addition

Optionale Zusatzinformationen.

Beispielsweise:

- Log-Ausgaben
    
- Reproduktionsschritte
    
- bekannte Zusammenhänge
    
- Workarounds
    
- Hinweise
    
- betroffene Plattformen
    

---

## 📝 Vorlage

```text
--- Ticket
Name: TKT-0001
Datum: 01.09.2026
Typ: Fixed Ticket

--- Data
Thema: TKE.Graphics Schicht

Bug: Lifecycle Fehler

--- Info
Fehler:

Aufgabe:

Referenzen:

--- Goal
Ziel:

--- Addition
Zusatz Informationen:
```

---

## 🔍 Fehlerbehebung

Ein Fixed Ticket sollte grundsätzlich zwischen **Symptom und Ursache** unterscheiden.

```mermaid
flowchart TD
    B["🐛 Beobachteter Fehler"]
    A["🔎 Analyse"]
    C["🧠 Ursache"]
    F["🔧 Fix"]
    T["🧪 Test"]
    R["🔍 Review"]

    B --> A
    A --> C
    C --> F
    F --> T
    T --> R
```

Ein Fix, der lediglich das sichtbare Symptom verdeckt, gilt nicht automatisch als erfolgreiche Fehlerbehebung.

---

## 🔄 Regression

Nach der Behebung sollte geprüft werden, ob der Fehler erneut auftreten kann.

Wenn sinnvoll, sollte ein entsprechender Test ergänzt oder angepasst werden.

---

## 🧱 Grundprinzip

> **Ein Fixed Ticket beschreibt, was nicht funktioniert und welchen korrekten Zustand die Fehlerbehebung herstellen soll.**