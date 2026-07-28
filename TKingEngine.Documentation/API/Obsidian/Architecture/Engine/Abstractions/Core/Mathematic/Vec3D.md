---
Datum: 27.07.2026
tags:
  - Documentation
  - Abstraction
  - Mathematic
---

# 🧮 Vec3D

Die Struktur `Vec3D` bildet ein sequenzielles 3D-Vektor-Layout mit 32-Bit-Fließkommakomponenten für den nativen GPU-Buffer-Transport.

## 🏗️ Architektur

### ❓ Wo befindet sich diese Klasse?

- **Engine Layer**: `Abstractions`
    
- **Namespace**:
    
    - **Schnittstelle**: Nicht relevant.
        
    - **Implementierung**: `TKingEngine.Abstractions.Core.Mathematics`
        

### ❓ Warum existiert diese Klasse?

Die Klasse existiert als sequenzielle Datenstruktur (`x, y, z`), um ein natives, GPU-kompatibles Speicherlayout für den Transport von Vertex-Attributen bereitzustellen. Sie ist explizit als Interop-Datenstruktur für native Grafik-APIs gedacht, nicht für CPU-seitige Gameplay-Berechnungen.

### ❓ Welche Beziehungen hat die Klasse zu anderen Klassen?

- **Verträge / Schnittstellen**: Nicht relevant. Die Struktur implementiert kein Interface.
    

- **Klasseneigenschaften**:
    
    - `[StructLayout(LayoutKind.Sequential)]` – garantiert ein zusammenhängendes, sequenzielles Speicherlayout.
        

- **Verwandte Typen**: `Vec3D<T>` – das generische Gegenstück für CPU-seitige Vektor-Algebra (laut Quellcode-Dokumentation referenziert).
    

#### **Schnittstellen-Dokumentationen**

Nicht relevant.

### ❓ Warum wurde diese Architektur entschieden?

- **Warum wurde diese umgesetzt?**: Um eine kontinuierliche Byte-Anordnung (`x, y, z`) zu garantieren, die exakt mit gängigen 32-Bit-Fließkomma-GPU-Vertex-Formaten übereinstimmt.
    

- **Hätte es Alternativen gegeben?**: Nicht im Quellcode dokumentiert.
    

### ❓ Fehlerverhalten?

- Nicht im Quellcode ersichtlich. Die Struktur enthält ausschließlich Feldzuweisungen und keine Methoden, die Exceptions werfen.
    

---

## ⚙️ Funktionsmechanismus

### ❓ Wie funktioniert die Klasse?

- **Welche Aufgabe hat diese Klasse?**: Sie hält die Komponenten `X`, `Y` und `Z` als öffentliche `float`-Felder in sequenzieller Speicheranordnung und stellt einen Konstruktor sowie die statischen Instanzen `Zero` und `One` bereit.
    
- **Was passiert, wenn sie die Aufgabe nicht tätigt?**: Nicht im Quellcode ersichtlich.
    

### ❓ Welche Prozesse führt sie aus?

- **Was ist ihre Aufgabe?**: Bereitstellung und Initialisierung von 3D-Koordinatenwerten für den GPU-Datentransport.
    
- **Was darf sie nicht tätigen?**: Nicht im Quellcode definiert.
    
- **Macht sie für eine andere Klasse Aufgaben oder für sich?**: Sie stellt reine Datenhaltung für sich selbst dar; algebraische Operationen werden nicht von ihr ausgeführt.
    

### ❓ Welche Verantwortungen besitzt die Klasse?

- **Verantwortlich für**:
    
    - Bereitstellung eines GPU-kompatiblen, sequenziellen Speicherlayouts für 3D-Koordinaten.
        
    - Initialisierung von `X`-, `Y`- und `Z`-Komponentenwerten.
        

- **Ausdrücklich nicht verantwortlich für**:
    
    - Algebraische Vektoroperationen (Addition, Skalierung, Kreuzprodukt usw.) – dafür ist `Vec3D<T>` zuständig.
        

### ❓ Welche IO-Daten (Input & Output) fließen durch?

- **Input**: `float x`, `float y`, `float z` über den Konstruktor.
    
- **Output**: `X`, `Y`, `Z` (öffentliche Felder), sowie eine formatierte Zeichenkette über `ToString()`.
    
- **Datenfluss**: Die übergebenen Fließkommawerte werden direkt und unverändert in die Felder `X`, `Y` und `Z` geschrieben.
    

---

## ⚠️ Verhalten

### ❓ Ist es Multi-Thread Safe oder Main-Thread ONLY?

- Nicht explizit im Quellcode dokumentiert. Als reiner Werttyp (`struct`) ohne intern geteilten Zustand wird jede Instanz beim Zuweisen kopiert.
    

### ❓ Hat es besondere Performance Regeln?

- `[StructLayout(LayoutKind.Sequential)]` garantiert ein zusammenhängendes Speicherlayout, das für die direkte Übergabe an native GPU-Buffer optimiert ist.
    

### ❓ Gibt es bestimmte Vorraussetzungen?

- Nicht im Quellcode definiert.
    

### ❓ Welche Garantien bzw. Invarianten gelten?

- **Garantie**: Sequenzielles Speicherlayout der Komponenten in der Reihenfolge `x, y, z`, entsprechend gängiger 32-Bit-Fließkomma-GPU-Vertex-Formate.
    

---

## 🩷 Cycle

Nicht relevant.

---

## 🐍 Pipeline

Nicht relevant.

---

## 📂 Verweise

### ❓ Wie sieht die Verbindung der Klasse zu anderen Daten/Komponenten aus?

- **Klassen**:
    
    - `Vec3D<T>` – generisches CPU-seitiges Gegenstück (im Quellcode per `<seealso>` referenziert).
        

---

# 🧮 `Vec3D<T>`

Die Struktur `Vec3D<T>` ist ein generischer, unveränderlicher 3D-Vektor für CPU-seitige Mathematik, Gameplay-Berechnungen, World-Space-Operationen und Physik-Simulationen.

## 🏗️ Architektur

### ❓ Wo befindet sich diese Klasse?

- **Engine Layer**: `Abstractions`
    
- **Namespace**:
    
    - **Schnittstelle**: Nicht relevant.
        
    - **Implementierung**: `TKingEngine.Abstractions.Core.Mathematics`
        

### ❓ Warum existiert diese Klasse?

Die Klasse existiert, um hochperformante 3D-Vektoroperationen mittels .NET Generic Math bereitzustellen, unabhängig von externen Grafik- oder Vendor-Bibliotheken.

### ❓ Welche Beziehungen hat die Klasse zu anderen Klassen?

- **Verträge / Schnittstellen**:
    
    - `IEquatable<Vec3D<T>>` – ermöglicht typsichere Gleichheitsprüfung zwischen zwei `Vec3D<T>`-Instanzen.
        
- **Generische Restriktion**: `T` muss `INumber<T>` implementieren (.NET Generic Math Interface).
    
- **Klasseneigenschaften**:
    
    - `readonly struct` (unveränderlicher Werttyp).
        
- **Verwandte Typen**: `Vec3D` – das sequenzielle GPU-Layout-Gegenstück (im Quellcode per `<seealso>` referenziert).
    

#### **Schnittstellen-Dokumentationen**

##### `IEquatable<Vec3D<T>>`

Definiert die Methode `Equals(Vec3D<T> other)`, welche die komponentenweise Gleichheit von `X`, `Y` und `Z` prüft.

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
    
- **Macht sie für eine andere Klasse Aufgaben oder für sich?**: Sie führt reine Selbstberechnungen aus und liefert bei jeder Operation eine neue `Vec3D<T>`-Instanz zurück.
    

### ❓ Welche Verantwortungen besitzt die Klasse?

- **Verantwortlich für**:
    
    - CPU-seitige, generische 3D-Vektor-Algebra.
        
    - Bereitstellung von Länge-, Distanz- und Interpolationsberechnungen.
        
    - Gleichheitsvergleiche über `IEquatable<Vec3D<T>>`.
        
- **Ausdrücklich nicht verantwortlich für**:
    
    - GPU-Speicherlayout bzw. Interop-Datentransport – dafür ist `Vec3D` zuständig.
        

### ❓ Welche IO-Daten (Input & Output) fließen durch?

- **Input**: Skalarwerte `T` (Komponenten, Skalare) sowie andere `Vec3D<T>`-Instanzen als Operanden.
    
- **Output**: Neue `Vec3D<T>`-Instanzen (bei algebraischen Operationen), skalare Werte `T` (bei `Dot`, `Length`, `LengthSquared`, `Distance`, `DistanceSquared`), sowie `bool` (bei `Equals` und Vergleichsoperatoren).
    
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
    
    - `IEquatable<Vec3D<T>>`
        
- **Klassen**:
    
    - `Vec3D` – sequenzielles GPU-Layout-Gegenstück (im Quellcode per `<seealso>` referenziert).
        

---
