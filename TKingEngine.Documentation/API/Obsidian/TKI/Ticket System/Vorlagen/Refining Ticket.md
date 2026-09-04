---
Datum: 01.09.2026
Siehe auch:
  - "[[Ticket System]]"
  - "[[API/Obsidian/TKI/Ticket System/Vorlagen/Normal Ticket]]"
  - "[[API/Obsidian/TKI/Ticket System/Vorlagen/Fixed Ticket]]"
Tags:
  - TKI
  - Agency
  - Ticket
---

# ✨ TKI – Refining Ticket

> Ein Refining Ticket beschreibt die Verbesserung einer bereits funktionierenden Lösung.

---

## 🎯 Zweck

Ein Refining Ticket wird verwendet, wenn eine bestehende Implementierung grundsätzlich funktioniert, aber verbessert werden soll.

Typische Beispiele:

- Code verbessern
    
- Struktur vereinfachen
    
- Architektur verbessern
    
- Performance optimieren
    
- Lesbarkeit erhöhen
    
- unnötige Komplexität entfernen
    
- Dokumentation verbessern
    
- bestehende Implementierung an TKI-/TKE-Prinzipien anpassen
    

Ein Refining Ticket ist **kein Bug-Ticket**.

---

## 🧱 Abgrenzung

Der entscheidende Unterschied:

|Ticket|Zustand|
|---|---|
|🛠️ Normal Ticket|Etwas soll entstehen|
|🐛 Fixed Ticket|Etwas funktioniert nicht korrekt|
|✨ Refining Ticket|Etwas funktioniert, soll aber besser werden|

Beispiel:

> Der Renderer crasht → **Fixed Ticket**

> Der Renderer funktioniert, aber seine Struktur ist unnötig kompliziert → **Refining Ticket**

---

## 🧱 Aufbau

```text
--- Ticket
Name:
Datum:
Typ: Refining Ticket

--- Data
Thema:

--- Info
Kontext:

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
Refining Ticket
```

---

### 📊 Data

#### `Thema`

Thematischer Bereich der Verbesserung.

Beispiel:

```text
TKE.Graphics Schicht
```

---

### ℹ️ Info

#### `Kontext`

Beschreibt den aktuellen Zustand und erklärt, warum eine Verbesserung sinnvoll ist.

Beispielsweise:

```text
Der aktuelle Renderer funktioniert, besitzt jedoch unnötige
Abhängigkeiten zwischen mehreren Komponenten.
```

#### `Aufgabe`

Beschreibt die gewünschte Verbesserung.

Dabei sollte klar sein, was verändert oder optimiert werden soll.

#### `Referenzen`

Verweise auf relevante Komponenten, Klassen, Interfaces oder Dokumentationen.

---

### 🎯 Goal

#### `Ziel`

Beschreibt den gewünschten verbesserten Zustand.

Beispielsweise:

```text
Die Renderer-Komponenten sollen klarer voneinander getrennt sein
und keine unnötigen Abhängigkeiten mehr besitzen.
```

---

### ➕ Addition

Optionale Informationen:

- technische Hinweise
    
- gewünschte Einschränkungen
    
- Architekturüberlegungen
    
- Performance-Anforderungen
    
- Referenzen
    
- bekannte mögliche Lösungswege
    

---

## 📝 Vorlage

```text
--- Ticket
Name: TKT-0001
Datum: 01.09.2026
Typ: Refining Ticket

--- Data
Thema: TKE.Graphics Schicht

--- Info
Kontext:

Aufgabe:

Referenzen:

--- Goal
Ziel:

--- Addition
Zusatz Informationen:
```

---

## 🔍 Refining und Architektur

Ein Refining Ticket kann auch verwendet werden, um eine bestehende Implementierung näher an die gewünschte TKE-Architektur zu bringen.

Dabei gilt:

> Eine Verbesserung muss nicht zwangsläufig eine große Änderung sein.

Auch kleine Änderungen können sinnvoll sein, wenn sie:

- technische Schulden reduzieren
    
- Abhängigkeiten verbessern
    
- Verantwortlichkeiten klarer machen
    
- Code vereinfachen
    
- Wartbarkeit erhöhen
    

---

## 🧪 Verhalten von TKI

TKI soll bei einem Refining Ticket darauf achten, dass die bestehende Funktionalität erhalten bleibt.

Der typische Ablauf ist:

```mermaid
flowchart LR
    E["⚙️ Bestehende Implementierung"]
    A["🔎 Analyse"]
    P["📐 Verbesserung planen"]
    R["✨ Refinement"]
    T["🧪 Tests"]
    V["🔍 Vergleich"]

    E --> A
    A --> P
    P --> R
    R --> T
    T --> V
    V --> E
```

Das Ziel ist nicht:

> „Möglichst viel verändern.“

Sondern:

> **„Den bestehenden Zustand gezielt verbessern.“**

---

## 🧱 Grundprinzip

> **Ein Refining Ticket verbessert etwas, das bereits funktioniert, ohne dass eine Fehlerbehebung der eigentliche Grund für die Änderung ist.**