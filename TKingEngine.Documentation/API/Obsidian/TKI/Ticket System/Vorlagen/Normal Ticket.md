---
Datum: 01.09.2026
Siehe auch:
  - "[[Ticket System]]"
  - "[[API/Obsidian/TKI/Ticket System/Vorlagen/Fixed Ticket]]"
  - "[[API/Obsidian/TKI/Ticket System/Vorlagen/Refining Ticket]]"
Tags:
  - TKI
  - Agency
  - Ticket
---

# 🛠️ TKI – Normal Ticket

> Ein Normal Ticket beschreibt eine neue Funktion, Erweiterung oder normale Änderung innerhalb von TKE.

---

## 🎯 Zweck

Ein Normal Ticket wird verwendet, wenn etwas **neu entstehen oder regulär verändert** werden soll.

Typische Beispiele:

- neue Klasse
    
- neue Methode
    
- neue Funktion
    
- Erweiterung einer bestehenden Funktion
    
- neue Schnittstelle
    
- Änderung einer bestehenden Architekturkomponente
    
- Implementierung eines neuen Systems
    

Ein Normal Ticket ist **kein Bug-Ticket**.

---

## 🧱 Aufbau

```text
--- Ticket
Name:
Datum:
Typ: Normal Ticket

--- Data
Thema:
Größe:
Priorität:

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

Die Nummer wird fortlaufend vergeben.

#### `Datum`

Datum der Erstellung.

Format:

```text
01.09.2026
```

#### `Typ`

Muss lauten:

```text
Normal Ticket
```

---

### 📊 Data

#### `Thema`

Beschreibt den thematischen Bereich des Tickets.

Beispiel:

```text
TKE.Graphics
```

oder:

```text
TKE.Graphics Schicht
```

#### `Größe`

Beschreibt den Umfang der Aufgabe.

Mögliche Werte:

```text
XS
S
M
L
XL
XXL
```

#### `Priorität`

Beschreibt die Wichtigkeit der Aufgabe.

Mögliche Werte:

```text
1
2
3
4
5
```

---

### ℹ️ Info

#### `Kontext`

Beschreibt, warum die Änderung benötigt wird und in welchem Zusammenhang sie steht.

Der Kontext soll TKI ermöglichen, die Aufgabe innerhalb des bestehenden Systems zu verstehen.

#### `Aufgabe`

Beschreibt konkret, was umgesetzt werden soll.

Die Aufgabe sollte möglichst eindeutig formuliert sein.

#### `Referenzen`

Verweist auf relevante Teile des Projekts.

Beispielsweise:

```text
TKE.Graphics
TKE.Graphics.Renderer
IRenderer
Camera
Program.cs
```

Hier können auch Dokumentationen oder andere Tickets referenziert werden.

---

### 🎯 Goal

#### `Ziel`

Beschreibt den gewünschten Endzustand.

Das Ziel beantwortet:

> **Was soll nach erfolgreicher Bearbeitung vorhanden sein?**

Das Ziel sollte den erwarteten Zustand beschreiben und nicht unnötig die konkrete Implementierung vorwegnehmen.

---

### ➕ Addition

#### `Zusatz Informationen`

Optionale Informationen.

Hier können beispielsweise stehen:

- besondere Anforderungen
    
- Einschränkungen
    
- Hinweise
    
- technische Überlegungen
    
- bekannte Abhängigkeiten
    
- zusätzliche Referenzen
    

---

## 📝 Vorlage

```text
--- Ticket
Name: TKT-0001
Datum: 01.09.2026
Typ: Normal Ticket

--- Data
Thema: TKE.Graphics Schicht
Größe: M
Priorität: 3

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

## 🤖 Verhalten von TKI

TKI interpretiert das Normal Ticket zunächst als Auftrag.

Je nach Größe und Komplexität kann TKI:

1. das Ticket analysieren
    
2. benötigte Informationen bestimmen
    
3. einen Plan erstellen
    
4. geeignete Agency-Rollen bestimmen
    
5. Modelle auswählen
    
6. die Umsetzung durchführen lassen
    
7. Build und Tests ausführen
    
8. das Ergebnis überprüfen
    
9. das Ticket abschließen oder weitere Bearbeitung veranlassen
    

Das Ticket schreibt dabei nicht vor, welches Modell die Aufgabe bearbeiten muss.

---

## 🧱 Grundprinzip

> **Ein Normal Ticket beschreibt, was neu entstehen oder regulär verändert werden soll.**