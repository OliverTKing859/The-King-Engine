---
Datum: 06.08.2026
Siehe auch:
  - "[[Vec2]]"
  - "[[Vec2F]]"
  - "[[Vec2I]]"
  - "[[Vec3]]"
  - "[[Vec3I]]"
  - "[[Vec4]]"
  - "[[Vec4F]]"
  - "[[Vec4I]]"
  - "[[Mat4x4]]"
  - "[[Quat]]"
tags:
  - Documentation
  - Mathematics
  - Albredo
  - Vector3
---


# 🧮 `Vec3F<T>`

Die Struktur `Vec3F<T>` ist ein generischer, unveränderlicher 3D-Vektor für CPU-seitige Mathematik, Gameplay-Berechnungen, World-Space-Operationen und Physik-Simulationen.

## 🏗️ Architektur

### ❓ Wo befindet sich diese Klasse?

- **Engine Layer**: `Mathematics`
    
- **Namespace**:
    
    - **Schnittstelle**: Nicht relevant.
        
    - **Implementierung**: `TKingEngine.Mathematics.Albredo.Vector3`
        

### ❓ Warum existiert diese Klasse?

Die Klasse existiert, um hochperformante 3D-Vektoroperationen mittels .NET Generic Math bereitzustellen, unabhängig von externen Grafik- oder Vendor-Bibliotheken.

### ❓ Welche Beziehungen hat die Klasse zu anderen Klassen?

- **Verträge / Schnittstellen**:
    
    - `IEquatable<Vec3F<T>>` – ermöglicht typsichere Gleichheitsprüfung zwischen zwei `Vec3F<T>`-Instanzen.
        
- **Generische Restriktion**: `T` muss `INumber<T>` implementieren (.NET Generic Math Interface).
    
- **Klasseneigenschaften**:
    
    - `readonly struct` (unveränderlicher Werttyp).
        
- **Verwandte Typen**: `Vec3F` – das sequenzielle GPU-Layout-Gegenstück (im Quellcode per `<seealso>` referenziert).
    

#### **Schnittstellen-Dokumentationen**

##### `IEquatable<Vec3F<T>>`

Definiert die Methode `Equals(Vec3F<T> other)`, welche die komponentenweise Gleichheit von `X`, `Y` und `Z` prüft.

### ❓ Warum wurde diese Architektur entschieden?

- **Warum wurde diese umgesetzt?**: Um ein immutables Design zu verfolgen, bei dem jede algebraische Operation eine neue Ergebnisinstanz erzeugt, anstatt den Zustand einer bestehenden Instanz zu verändern.
    
- **Hätte es Alternativen gegeben?**: Nicht im Quellcode dokumentiert.
    

### ❓ Fehlerverhalten?

- Nicht im Quellcode ersichtlich. Es ist keine explizite Fehlerbehandlung (`try-catch`) enthalten.
    

---

## ⚙️ Funktionsmechanismus

### ❓ Wie funktioniert die Klasse?

- **Welche Aufgabe hat diese Klasse?**: Sie hält die unveränderlichen Komponenten `X`, `Y` und `Z` vom generischen Typ `T` und stellt algebraische Operationen, Längen-/Distanzberechnungen sowie Interpolationsfunktionen bereit.
    
- **Was passiert, wenn sie die Aufgabe nicht tätigt?**: Nicht im Quellcode ersichtlich.
    

### ❓ Welche Prozesse führt sie aus?

- **Grundoperationen**: `Add`, `Sub`, `Scale`, `Negate`, `Abs`.
    
- **Produkte**: `Dot` (Skalarprodukt), `Cross` (3D-Vektor-Kreuzprodukt, orthogonal zu beiden Operanden).
    
- **Länge / Normalisierung**: `LengthSquared`, `Length`, `Normalize`.
    
- **Distanz**: `Distance`, `DistanceSquared`.
    
- **Interpolation / Utility**: `Lerp`, `Reflect`, `Clamp`, `Min`, `Max`.
    
- **Operatoren**: `+`, `-` (binär und unär), `*`, `/`, `==`, `!=`.
    
- **Was darf sie nicht tätigen?**: Nicht im Quellcode definiert.
    
- **Macht sie für eine andere Klasse Aufgaben oder für sich?**: Sie führt reine Selbstberechnungen aus und liefert bei jeder Operation eine neue `Vec3F<T>`-Instanz zurück.
    

### ❓ Welche Verantwortungen besitzt die Klasse?

- **Verantwortlich für**:
    
    - CPU-seitige, generische 3D-Vektor-Algebra.
        
    - Bereitstellung von Länge-, Distanz- und Interpolationsberechnungen.
        
    - Gleichheitsvergleiche über `IEquatable<Vec3F<T>>`.
        
- **Ausdrücklich nicht verantwortlich für**:
    
    - GPU-Speicherlayout bzw. Interop-Datentransport – dafür ist `Vec3F` zuständig.
        

### ❓ Welche IO-Daten (Input & Output) fließen durch?

- **Input**: Skalarwerte `T` (Komponenten, Skalare) sowie andere `Vec3F<T>`-Instanzen als Operanden.
    
- **Output**: Neue `Vec3F<T>`-Instanzen (bei algebraischen Operationen), skalare Werte `T` (bei `Dot`, `Length`, `LengthSquared`, `Distance`, `DistanceSquared`), sowie `bool` (bei `Equals` und Vergleichsoperatoren).
    
- **Datenfluss**: Eingabewerte fließen in die jeweilige Berechnungsmethode; das Ergebnis wird stets als neue, unveränderliche Instanz oder als Skalarwert zurückgegeben, ohne die ursprünglichen Operanden zu verändern.
    

---

## ⚠️ Verhalten

### ❓ Ist es Multi-Thread Safe oder Main-Thread ONLY?

- Nicht explizit im Quellcode dokumentiert. Als unveränderlicher Werttyp (`readonly struct`) ohne veränderlichen Zustand ist die Struktur aufgrund des immutablen Designs threadsicher nutzbar.
    

### ❓ Hat es besondere Performance Regeln?

- Alle Methoden und Operatoren sind mit `[MethodImpl(MethodImplOptions.AggressiveInlining)]` markiert, um Inlining zur Laufzeit zu begünstigen.
- `Length()` konvertiert den Wert intern zu `double`, um `System.Math.Sqrt` zu nutzen, und wandelt das Ergebnis anschließend zurück in `T` (`T.CreateChecked`).
    

### ❓ Gibt es bestimmte Vorraussetzungen?

- `T` muss die Schnittstelle `INumber<T>` implementieren (generische Mathematik-Restriktion).
    

### ❓ Welche Garantien bzw. Invarianten gelten?

- **Garantie**: Alle algebraischen Operationen sind immutable – sie erzeugen stets eine neue Instanz, anstatt eine bestehende zu verändern.
    
- **Garantie**: `Normalize()` liefert bei einer Länge von `T.Zero` die Instanz `Zero` zurück, um eine Division durch Null zu vermeiden.
    

---

## 🩷 Cycle

Nicht relevant.

---

## 🐍 Pipeline

Nicht relevant.

---

## 📂 Verweise

### ❓ Wie sieht die Verbindung der Klasse zu anderen Daten/Komponenten aus?

- **Interfaces**:
    
    - `IEquatable<Vec3F<T>>`
        
- **Klassen**:
    
    - `Vec3F` – sequenzielles GPU-Layout-Gegenstück (im Quellcode per `<seealso>` referenziert).
        

---
