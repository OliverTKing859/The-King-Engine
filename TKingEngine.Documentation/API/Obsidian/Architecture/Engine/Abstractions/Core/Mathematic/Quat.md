---
Datum: 27.07.2026
tags:
  - Documentation
  - Abstraction
  - Mathematic
---

# 📷 `Quat<T>`

Die Struktur `Quat<T>` stellt einen generischen Quaternion-Datentyp innerhalb der Mathematik-Abstraktion der `TKingEngine` dar.

Sie dient zur Beschreibung von dreidimensionalen Rotationen, Orientierungen und Interpolationen ohne Abhängigkeit von externen Mathematik-Bibliotheken.

Die Implementierung basiert vollständig auf .NET Generic Math und verwendet einen Gleitkomma-Typ `T`, welcher durch `IFloatingPointIeee754<T>` eingeschränkt wird.

## 🏗️ Architektur

### ❓ Wo befindet sich diese Klasse?

- **Engine Layer**:
    
    - `Abstractions`
        
- **Namespace**:
    
    - `TKingEngine.Abstractions.Core.Mathematics`
        
- **Typ**:
    
    - `readonly struct`
        
- **Generischer Parameter**:
    
    - `T`
        
        - Muss `IFloatingPointIeee754<T>` implementieren.
            
        - Vorgesehene Typen sind Gleitkommatypen wie `float` oder `double`.
            

### ❓ Warum existiert diese Klasse?

`Quat<T>` existiert als mathematische Abstraktion für Quaternionen innerhalb der Engine.

Die Struktur kapselt Operationen für:

- dreidimensionale Rotation.
    
- Objektorientierung.
    
- Kamera-Rotation.
    
- Rotationsinterpolation.
    
- Zusammensetzung mehrerer Rotationen.
    

Quaternionen werden verwendet, um Rotationen ohne Gimbal Lock darzustellen und stabile Rotationsberechnungen zu ermöglichen.

Die Struktur besitzt bewusst keine direkte GPU-Layout-Repräsentation.

Quaternion-Werte sollen vor einer GPU-Verwendung in Matrizen umgewandelt werden.

### ❓ Welche Beziehungen hat die Klasse zu anderen Klassen?

- **Verträge / Schnittstellen**:
    
    - `IEquatable<Quat<T>>`
        
        - Ermöglicht typisierte Gleichheitsvergleiche zwischen Quaternionen.
            
- **Abhängige mathematische Typen**:
    
    - `Vec3D<T>`
        
        - Wird für Rotationsachsen, Richtungsvektoren und Vektorrotationen verwendet.
            
- **Externe Typkonflikte**:
    
    - `System.Numerics.Quaternion`
        
        - Existiert mit gleichem Namen.
            
        - Bei gleichzeitiger Verwendung muss der Typname qualifiziert werden.
            

### ❓ Hat die Klasse Gemeinsamkeiten mit einer anderen Klasse?

- Nicht relevant.
    

### ❓ Warum wurde diese Architektur entschieden?

#### Warum wurde diese umgesetzt?

Die Struktur wurde umgesetzt, um eine eigene generische Quaternion-Implementierung innerhalb der Engine-Mathematik bereitzustellen.

Dadurch besitzt die Engine:

- Keine Abhängigkeit von externen Mathematik-Bibliotheken.
    
- Unterstützung verschiedener Gleitkommatypen über Generic Math.
    
- Eine eigene einheitliche mathematische Abstraktion.
    

#### Hätte es Alternativen gegeben?

- Eine Verwendung von `System.Numerics.Quaternion` wäre möglich gewesen.
    
- Diese Alternative wurde nicht verwendet, da die Engine eine eigene generische Mathematik-Schicht besitzt.
    

### ❓ Fehlerverhalten?

- Bei Quaternionen mit Länge `0`:
    
    - `Normalize()` gibt `Identity` zurück.
        
    - `Inverse()` gibt `Identity` zurück.
        

- Bei einer ungültigen Rotationsachse in `FromAxisAngle()`:
    
    - Wenn die Achse keine Länge besitzt, wird `Identity` zurückgegeben.
        

- Bei degenerierten Richtungsvektoren in `LookRotation()`:
    
    - Eine alternative X-Achsen-Kreuzung wird verwendet.
        

- Es existiert keine explizite Exception-Behandlung.
    
- Fehler werden nicht über `try-catch` behandelt.
    

---

# ⚙️ Funktionsmechanismus

## ❓ Wie funktioniert die Klasse?

`Quat<T>` speichert eine Quaternion über vier unveränderliche Komponenten:

- `X`
    
- `Y`
    
- `Z`
    
- `W`
    

Die Struktur ist als `readonly struct` definiert.

Dadurch können Quaternion-Werte nicht nach der Erstellung verändert werden.

Die wichtigsten Funktionen sind:

- Erzeugung von Rotationen.
    
- Normalisierung.
    
- Kombination von Rotationen.
    
- Rotation von Vektoren.
    
- Interpolation zwischen Rotationen.
    
- Vergleich von Quaternionen.
    

## ❓ Welche Prozesse führt sie aus?

### 1. Quaternion-Erstellung

Die Struktur kann direkt über den Konstruktor erstellt werden:

- Übergabe von:
    
    - `x`
        
    - `y`
        
    - `z`
        
    - `w`
        

Zusätzlich existieren Factory-Methoden:

- `FromAxisAngle()`
    
    - Erstellt Rotation aus Achse und Winkel.
        

- `FromEuler()`
    
    - Erstellt Rotation aus Yaw, Pitch und Roll.
        

- `LookRotation()`
    
    - Erstellt Rotation aus Forward- und Up-Vektor.
        

### 2. Normalisierung

Die Struktur kann Quaternionen auf Einheitslänge bringen.

Methode:

- `Normalize()`
    

Verhalten:

- Berechnet Länge.
    
- Teilt Komponenten durch die Länge.
    
- Gibt bei Länge `0` die Identitätsrotation zurück.
    

### 3. Rotationsoperationen

Unterstützte Operationen:

- Multiplikation zweier Quaternionen.
    

```text
Quat * Quat
```

- Rotation eines Vektors.
    

```text
Quat * Vec3D
```

Die Vektorrotation verwendet eine optimierte Quaternion-Vektor-Berechnung ohne temporäres Quaternion-Objekt.

### 4. Interpolation

Unterstützte Interpolationen:

- `Lerp()`
    
    - Lineare Interpolation.
        
    - Normalisiert das Ergebnis.
        
- `Slerp()`
    
    - Sphärische Interpolation.
        
    - Behält konstante Winkelgeschwindigkeit bei.
        
    - Verwendet bei nahezu identischen Quaternionen automatisch `Lerp()`.
        

### ❓ Was darf sie nicht tätigen?

- Keine GPU-Datenrepräsentation bereitstellen.
    
- Keine direkte GPU-Upload-Logik durchführen.
    
- Keine Objektverwaltung übernehmen.
    
- Keine Transformationshierarchie verwalten.
    

### ❓ Macht sie für eine andere Klasse Aufgaben oder für sich?

Die Struktur arbeitet ausschließlich für ihre eigene mathematische Repräsentation.

Sie stellt mathematische Operationen bereit, die von anderen Systemen wie Transformationen oder Kameras verwendet werden können.

## ❓ Welche Verantwortungen besitzt die Klasse?

### Verantwortlich für:

- Speicherung einer Quaternion.
    
- Quaternion-Erstellung.
    
- Quaternion-Mathematik.
    
- Rotationsberechnung.
    
- Interpolation zwischen Rotationen.
    
- Vergleich von Quaternion-Werten.
    

### Ausdrücklich nicht verantwortlich für:

- Verwaltung von Objekten.
    
- Speicherung von Transformationszuständen.
    
- GPU-Kommunikation.
    
- Rendering.
    
- Animationsteuerung.
    

## ❓ Welche IO-Daten (`Input & Output`) Daten fließen durch?

### Input:

- Quaternion-Komponenten:
    
    - `X`
        
    - `Y`
        
    - `Z`
        
    - `W`
        
- Rotationsparameter:
    
    - Achse (`Vec3D<T>`)
        
    - Winkel (`T`)
        
    - Euler-Winkel (`T`)
        
    - Richtungsvektoren (`Vec3D<T>`)
        
- Andere Quaternionen:
    
    - `Quat<T>`
        

### Output:

- Neue Quaternionen:
    
    - `Quat<T>`
        
- Rotierte Vektoren:
    
    - `Vec3D<T>`
        
- Skalare Werte:
    
    - Länge (`T`)
        
    - Skalarprodukt (`T`)
        
    - Vergleichswerte (`bool`)
        

### Datenfluss:

```text
Rotationsdaten
      |
      v
Quat<T>
      |
      +--> Rotation
      |
      +--> Interpolation
      |
      +--> Quaternion Operationen
      |
      v
Quat<T> / Vec3D<T>
```

---

# ⚠️ Verhalten

## ❓ Ist es Multi-Thread Safe oder Main-Thread ONLY?

`Quat<T>` ist durch seine Definition als `readonly struct` grundsätzlich wertbasiert und besitzt keinen internen veränderbaren Zustand.

Daher:

- Thread-Sicherheit bezüglich interner Mutation ist gegeben.
    
- Es existieren keine internen Ressourcen oder Zustände.
    

## ❓ Hat es besondere Performance Regeln?

Die Struktur verwendet:

- `readonly struct`
    
    - Vermeidet Referenztypen und Heap-Allokationen.
        
- `MethodImplOptions.AggressiveInlining`
    
    - Für viele mathematische Operationen aktiviert.
        
- Keine externen Mathematikbibliotheken.
    
- `LengthSquared()` vermeidet unnötige Quadratwurzelberechnungen.
    

## ❓ Gibt es bestimmte Voraussetzungen?

- Der Typparameter `T` muss `IFloatingPointIeee754<T>` implementieren.
    
- Eingaben müssen gültige mathematische Werte darstellen.
    

Besonders:

- Rotationsachsen sollten nicht degeneriert sein.
    
- Richtungsvektoren in `LookRotation()` sollten eine gültige Orientierung beschreiben.
    

## ❓ Welche Garantien bzw. Invarianten gelten?

- Quaternion-Komponenten bleiben nach Erstellung unverändert.
    
- `Identity` repräsentiert immer:
    

```text
(0, 0, 0, 1)
```

- Normalisierte Quaternionen besitzen Einheitslänge.
    
- Rotationsergebnisse werden durch Quaternion-Operationen erzeugt.
    
- Quaternion-Multiplikation ist nicht kommutativ.
    
    - Die Reihenfolge der Multiplikation beeinflusst das Ergebnis.
        

---

# 🩷 Cycle

## ❓ Was ist ihr Cycle?

Nicht relevant.

`Quat<T>` besitzt keinen eigenen Engine-Lifecycle.

## ❓ Welche Aufgabe hat die Klasse in diesem Cycle?

Nicht relevant.

## ❓ Was passiert wenn die Klasse diesen Cycle nicht abarbeitet?

Nicht relevant.

---

# 🐍 Pipeline

## ❓ Wie ist von der Klasse ihre Verbindung zu anderen Daten in Form eines Diagramms?

Die Struktur besitzt keine eigene Pipeline.

Der Datenfluss besteht ausschließlich aus mathematischen Eingaben und Ergebnissen.

```mermaid
graph TD

    Vec3D[Vec3D<T>] -->|Achse / Richtung| Quat[Quat<T>]
    RotationData[Rotationsdaten] --> Quat

    Quat -->|Rotation| ResultQuat[Quat<T>]
    Quat -->|Vektor Rotation| ResultVector[Vec3D<T>]

```

## ❓ Was beschreibt das Diagramm?

Das Diagramm beschreibt die mathematische Verarbeitung:

- Vektoren und Rotationsdaten erzeugen Quaternionen.
    
- Quaternionen erzeugen neue Rotationen.
    
- Quaternionen können Vektoren transformieren.
    

---

# 📂 Verweise

## ❓ Wie sieht die Verbindung der Klasse zu anderen Daten/Komponenten aus?

- **Klassen**:
    
    - `Vec3D<T>`
        
        - Wird für Rotationsachsen und Vektorrotation verwendet.
            
- **Interfaces**:
    
    - `IEquatable<Quat<T>>`
        
        - Definiert Gleichheitsvergleich.
            
- **Weitere Dokumentation**:
    
    - `Vec3D<T>` Mathematik-Struktur
        
        - Verwandter mathematischer Datentyp.
            

```mermaid
graph TD

    Vec3D[Vec3D<T>]
        .-> Quat[Quat<T>]

    Equality[IEquatable<Quat<T>>]
        .-> Quat

```

---
