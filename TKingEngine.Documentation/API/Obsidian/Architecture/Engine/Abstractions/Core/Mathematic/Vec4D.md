---
Datum: 27.07.2026
tags:
  - Documentation
  - Abstraction
  - Mathematic
---

# 🧮 Vec4D

Die Struktur `Vec4D` bildet ein sequenzielles 4D-Vektor-Layout mit 32-Bit-Fließkommakomponenten für den nativen GPU-Buffer-Transport.

## 🏗️ Architektur

### ❓ Wo befindet sich diese Klasse?

- **Engine Layer**: `Abstractions`
    
- **Namespace**:
    - **Schnittstelle**: Nicht relevant.
        
    - **Implementierung**: `TKingEngine.Abstractions.Core.Mathematics`
        

### ❓ Warum existiert diese Klasse?

Die Klasse existiert als sequenzielle Datenstruktur (`x, y, z, w`), um ein natives, GPU-kompatibles Speicherlayout mit vorhersehbarem Alignment für den direkten Datentransport an native Grafik-APIs und Shader-Uniforms bereitzustellen.

### ❓ Welche Beziehungen hat die Klasse zu anderen Klassen?

- **Verträge / Schnittstellen**: Nicht relevant. Die Struktur implementiert kein Interface.
    
- **Klasseneigenschaften**:
    - `[StructLayout(LayoutKind.Sequential)]` – garantiert ein zusammenhängendes, sequenzielles Speicherlayout.
        
- **Verwandte Typen**: `Vec4D<T>` – das generische Gegenstück für CPU-seitige Vektor-Algebra (laut Quellcode-Dokumentation referenziert).
    

#### **Schnittstellen-Dokumentationen**

Nicht relevant.

### ❓ Warum wurde diese Architektur entschieden?

- **Warum wurde diese umgesetzt?**: Um ein striktes, sequenzielles Speicherlayout zu garantieren, das vorhersehbares Alignment und direkte Interoperabilität mit nativen Grafik-APIs und Shader-Uniforms sicherstellt.
    
- **Hätte es Alternativen gegeben?**: Nicht im Quellcode dokumentiert.
    

### ❓ Fehlerverhalten?

- Nicht im Quellcode ersichtlich. Die Struktur enthält ausschließlich Feldzuweisungen und keine Methoden, die Exceptions werfen.
    

---

## ⚙️ Funktionsmechanismus

### ❓ Wie funktioniert die Klasse?

- **Welche Aufgabe hat diese Klasse?**: Sie hält die Komponenten `X`, `Y`, `Z` und `W` als öffentliche `float`-Felder in sequenzieller Speicheranordnung und stellt einen Konstruktor sowie die statischen Instanzen `Zero` und `One` bereit.
    
- **Was passiert, wenn sie die Aufgabe nicht tätigt?**: Nicht im Quellcode ersichtlich.
    

### ❓ Welche Prozesse führt sie aus?

- **Was ist ihre Aufgabe?**: Bereitstellung und Initialisierung von 4D-Koordinatenwerten für den GPU-Datentransport.
    
- **Was darf sie nicht tätigen?**: Nicht im Quellcode definiert.
    
- **Macht sie für eine andere Klasse Aufgaben oder für sich?**: Sie stellt reine Datenhaltung für sich selbst dar; algebraische Operationen werden nicht von ihr ausgeführt.
    

### ❓ Welche Verantwortungen besitzt die Klasse?

- **Verantwortlich für**:
    
    - Bereitstellung eines GPU-kompatiblen, sequenziellen Speicherlayouts für 4D-Koordinaten.
        
    - Initialisierung von `X`-, `Y`-, `Z`- und `W`-Komponentenwerten.
        
- **Ausdrücklich nicht verantwortlich für**:
    
    - Algebraische Vektoroperationen (Addition, Skalierung usw.) – dafür ist `Vec4D<T>` zuständig.
        

### ❓ Welche IO-Daten (Input & Output) fließen durch?

- **Input**: `float x`, `float y`, `float z`, `float w` über den Konstruktor.
    
- **Output**: `X`, `Y`, `Z`, `W` (öffentliche Felder), sowie eine formatierte Zeichenkette über `ToString()`.
    
- **Datenfluss**: Die übergebenen Fließkommawerte werden direkt und unverändert in die Felder `X`, `Y`, `Z` und `W` geschrieben.
    

---

## ⚠️ Verhalten

### ❓ Ist es Multi-Thread Safe oder Main-Thread ONLY?

- Nicht explizit im Quellcode dokumentiert. Als reiner Werttyp (`struct`) ohne intern geteilten Zustand wird jede Instanz beim Zuweisen kopiert.
    

### ❓ Hat es besondere Performance Regeln?

- `[StructLayout(LayoutKind.Sequential)]` garantiert ein zusammenhängendes Speicherlayout mit vorhersehbarem Alignment, optimiert für native Grafik-Buffer und Shader-Uniforms.
    

### ❓ Gibt es bestimmte Vorraussetzungen?

- Nicht im Quellcode definiert.
    

### ❓ Welche Garantien bzw. Invarianten gelten?

- **Garantie**: Sequenzielles Speicherlayout der Komponenten in der Reihenfolge `x, y, z, w`, entsprechend gängiger 32-Bit-Fließkomma-GPU-Vertex-Formate.
    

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
    
    - `Vec4D<T>` – generisches CPU-seitiges Gegenstück (im Quellcode per `<seealso>` referenziert).
        

---

# 🧮 `Vec4D<T>`

Die Struktur `Vec4D` ist ein generischer, unveränderlicher 4D-Vektor für CPU-seitige mathematische Operationen, darunter homogene Koordinatentransformationen, RGBA-Farbvektor-Mathematik und Shader-Parameter.

## 🏗️ Architektur

### ❓ Wo befindet sich diese Klasse?

- **Engine Layer**: `Abstractions`
    
- **Namespace**:
    
    - **Schnittstelle**: Nicht relevant.
        
    - **Implementierung**: `TKingEngine.Abstractions.Core.Mathematics`
        

### ❓ Warum existiert diese Klasse?

Die Klasse existiert, um generische 4D-Vektoroperationen auf CPU-Basis bereitzustellen – u. a. für Gameplay-Mechaniken, Physik-Berechnungen, homogene Koordinatentransformationen (Transform · Vec4), RGBA-Farbvektor-Mathematik, Shader-Parameter und Quaternion-nahe räumliche Mathematik – unabhängig von externen Grafikbibliotheken.

### ❓ Welche Beziehungen hat die Klasse zu anderen Klassen?

- **Verträge / Schnittstellen**:
    
    - `IEquatable<Vec4D<T>>` – ermöglicht typsichere Gleichheitsprüfung zwischen zwei `Vec4D<T>`-Instanzen.
        
- **Generische Restriktion**: `T` muss `INumber<T>` implementieren (.NET Generic Math Interface).
    
- **Klasseneigenschaften**:
    - `readonly struct` (unveränderlicher Werttyp).
        
- **Direkte Code-Abhängigkeit**: `Vec3D<T>` – wird über einen zusätzlichen Konstruktor (`Vec4D(Vec3D<T> xyz, T w)`) sowie über die Swizzle-Eigenschaft `Xyz` (liefert `Vec3D<T>` unter Verwerfung von `W`) direkt verwendet.
    
- **Verwandte Typen**: `Vec4D` – das sequenzielle GPU-Layout-Gegenstück (im Quellcode per `<seealso>` referenziert).
    

#### **Schnittstellen-Dokumentationen**

##### `IEquatable<Vec4D<T>>`

Definiert die Methode `Equals(Vec4D<T> other)`, welche die komponentenweise Gleichheit von `X`, `Y`, `Z` und `W` prüft.

### ❓ Warum wurde diese Architektur entschieden?

- **Warum wurde diese umgesetzt?**: Um ein immutables Design mittels .NET Generic Math zu verfolgen, das unabhängig von externen Grafik-Bibliotheken funktioniert.
    
- **Hätte es Alternativen gegeben?**: Nicht im Quellcode dokumentiert. Laut Quellcode-Dokumentation wurde ein binäres Kreuzprodukt bewusst weggelassen, da dieses in 4D ohne einen zusätzlichen Vektor-Operanden (äußere Algebra) nicht eindeutig definiert ist.
    

### ❓ Fehlerverhalten?

- Nicht im Quellcode ersichtlich. Es ist keine explizite Fehlerbehandlung (`try-catch`) enthalten.
    

---

## ⚙️ Funktionsmechanismus

### ❓ Wie funktioniert die Klasse?

- **Welche Aufgabe hat diese Klasse?**: Sie hält die unveränderlichen Komponenten `X`, `Y`, `Z` und `W` vom generischen Typ `T` und stellt algebraische Operationen, Längen-/Distanzberechnungen, Interpolationsfunktionen sowie eine Swizzle-Eigenschaft (`Xyz`) bereit.
    
- **Was passiert, wenn sie die Aufgabe nicht tätigt?**: Nicht im Quellcode ersichtlich.
    

### ❓ Welche Prozesse führt sie aus?

- **Grundoperationen**: `Add`, `Sub`, `Scale`, `Negate`, `Abs`.
    
- **Produkte**: `Dot` (Skalarprodukt). Ein Kreuzprodukt ist nicht vorhanden (bewusst ausgelassen, da in 4D nicht eindeutig definiert).
    
- **Länge / Normalisierung**: `LengthSquared`, `Length`, `Normalize`.
    
- **Distanz**: `Distance`, `DistanceSquared`.
    
- **Interpolation / Utility**: `Lerp`, `Reflect`, `Clamp`, `Min`, `Max`.
    
- **Swizzling**: `Xyz` – liefert die `X`-, `Y`- und `Z`-Komponenten als `Vec3D<T>`, `W` wird verworfen.
    
- **Operatoren**: `+`, `-` (binär und unär), `*`, `/`, `==`, `!=`.
    
- **Was darf sie nicht tätigen?**: Nicht im Quellcode definiert.
    
- **Macht sie für eine andere Klasse Aufgaben oder für sich?**: Sie führt reine Selbstberechnungen aus und liefert bei jeder Operation eine neue `Vec4D<T>`-Instanz (bzw. `Vec3D<T>` bei `Xyz`) zurück.
    

### ❓ Welche Verantwortungen besitzt die Klasse?

- **Verantwortlich für**:
    
    - CPU-seitige, generische 4D-Vektor-Algebra.
        
    - Bereitstellung von Länge-, Distanz- und Interpolationsberechnungen.
        
    - Swizzling zu `Vec3D<T>` über die `Xyz`-Eigenschaft.
        
    - Gleichheitsvergleiche über `IEquatable<Vec4D<T>>`.
        
- **Ausdrücklich nicht verantwortlich für**:
    
    - GPU-Speicherlayout bzw. Interop-Datentransport – dafür ist `Vec4D` zuständig.
        
    - Eindeutige Kreuzprodukt-Berechnung (in 4D ohne zusätzlichen Operanden nicht definiert).
        

### ❓ Welche IO-Daten (Input & Output) fließen durch?

- **Input**: Skalarwerte `T` (Komponenten, Skalare), andere `Vec4D<T>`-Instanzen als Operanden, sowie optional eine `Vec3D<T>`-Instanz plus `T w` über den zusätzlichen Konstruktor.
    
- **Output**: Neue `Vec4D<T>`-Instanzen (bei algebraischen Operationen), eine `Vec3D<T>`-Instanz (bei `Xyz`), skalare Werte `T` (bei `Dot`, `Length`, `LengthSquared`, `Distance`, `DistanceSquared`), sowie `bool` (bei `Equals` und Vergleichsoperatoren).
    
- **Datenfluss**: Eingabewerte fließen in die jeweilige Berechnungsmethode; das Ergebnis wird stets als neue, unveränderliche Instanz oder als Skalarwert zurückgegeben, ohne die ursprünglichen Operanden zu verändern.
    

---

## ⚠️ Verhalten

### ❓ Ist es Multi-Thread Safe oder Main-Thread ONLY?

- Nicht explizit im Quellcode dokumentiert. Als unveränderlicher Werttyp (`readonly struct`) ohne veränderlichen Zustand ist die Struktur aufgrund des immutablen Designs threadsicher nutzbar.
    

### ❓ Hat es besondere Performance Regeln?

- Alle Methoden und Operatoren sind mit `[MethodImpl(MethodImplOptions.AggressiveInlining)]` markiert, um Inlining zur Laufzeit zu begünstigen.
    
- `Length()` promotet den Wert intern zu `double`, um `System.Math.Sqrt` zu nutzen, und wandelt das Ergebnis anschließend zurück in `T` (`T.CreateChecked`). Dies vermeidet laut Quellcode-Dokumentation eine zusätzliche `IRootFunctions<T>`-Constraint auf `T`.
    

### ❓ Gibt es bestimmte Vorraussetzungen?

- `T` muss die Schnittstelle `INumber<T>` implementieren (generische Mathematik-Restriktion).
    
- Für `Reflect(normal)` muss der übergebene `normal`-Vektor laut Quellcode-Dokumentation bereits normalisiert sein.
    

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
    
    - `IEquatable<Vec4D<T>>`
        
- **Klassen**:
    
    - `Vec4D` – sequenzielles GPU-Layout-Gegenstück (im Quellcode per `<seealso>` referenziert).
        
    - `Vec3D<T>` – direkte Code-Abhängigkeit über Konstruktor-Overload und die `Xyz`-Swizzle-Eigenschaft.
        

---
