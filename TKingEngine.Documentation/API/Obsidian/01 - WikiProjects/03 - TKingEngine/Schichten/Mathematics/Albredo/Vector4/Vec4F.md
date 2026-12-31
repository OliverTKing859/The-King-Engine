---
Datum: 06.08.2026
Siehe auch:
  - "[[Vec2]]"
  - "[[Vec2F]]"
  - "[[Vec2I]]"
  - "[[Vec3]]"
  - "[[Vec3F]]"
  - "[[Vec3I]]"
  - "[[Vec4]]"
  - "[[Vec4I]]"
  - "[[Mat4x4]]"
  - "[[Quat]]"
tags:
  - Documentation
  - Mathematics
  - Albredo
  - Vector4
---

# 🧮 `Vec4F<T>`

Die Struktur `Vec4F` ist ein generischer, unveränderlicher 4D-Vektor für CPU-seitige mathematische Operationen, darunter homogene Koordinatentransformationen, RGBA-Farbvektor-Mathematik und Shader-Parameter.

## 🏗️ Architektur

### ❓ Wo befindet sich diese Klasse?

* **Engine Layer**: `Mathematics`
    
* **Namespace**:
    
    * **Schnittstelle**: Nicht relevant.
        
    * **Implementierung**: `TKingEngine.Mathematics.Albredo.Vector4`
        

### ❓ Warum existiert diese Klasse?

Die Klasse existiert, um generische 4D-Vektoroperationen auf CPU-Basis bereitzustellen – u. a. für Gameplay-Mechaniken, Physik-Berechnungen, homogene Koordinatentransformationen (Transform · Vec4), RGBA-Farbvektor-Mathematik, Shader-Parameter und Quaternion-nahe räumliche Mathematik – unabhängig von externen Grafikbibliotheken.

### ❓ Welche Beziehungen hat die Klasse zu anderen Klassen?

* **Verträge / Schnittstellen**:
    
    * `IEquatable<Vec4F<T>>` – ermöglicht typsichere Gleichheitsprüfung zwischen zwei `Vec4F<T>`-Instanzen.
        
* **Generische Restriktion**: `T` muss `INumber<T>` implementieren (.NET Generic Math Interface).
    
* **Klasseneigenschaften**:
    * `readonly struct` (unveränderlicher Werttyp).
        
* **Direkte Code-Abhängigkeit**: `Vec3F<T>` – wird über einen zusätzlichen Konstruktor (`Vec4F(Vec3F<T> xyz, T w)`) sowie über die Swizzle-Eigenschaft `Xyz` (liefert `Vec3F<T>` unter Verwerfung von `W`) direkt verwendet.
    
* **Verwandte Typen**: `Vec4F` – das sequenzielle GPU-Layout-Gegenstück (im Quellcode per `<seealso>` referenziert).
    

#### **Schnittstellen-Dokumentationen**

##### `IEquatable<Vec4F<T>>`

Definiert die Methode `Equals(Vec4F<T> other)`, welche die komponentenweise Gleichheit von `X`, `Y`, `Z` und `W` prüft.

### ❓ Warum wurde diese Architektur entschieden?

* **Warum wurde diese umgesetzt?**: Um ein immutables Design mittels .NET Generic Math zu verfolgen, das unabhängig von externen Grafik-Bibliotheken funktioniert.
    
* **Hätte es Alternativen gegeben?**: Nicht im Quellcode dokumentiert. Laut Quellcode-Dokumentation wurde ein binäres Kreuzprodukt bewusst weggelassen, da dieses in 4D ohne einen zusätzlichen Vektor-Operanden (äußere Algebra) nicht eindeutig definiert ist.
    

### ❓ Fehlerverhalten?

* Nicht im Quellcode ersichtlich. Es ist keine explizite Fehlerbehandlung (`try-catch`) enthalten.
    

---

## ⚙️ Funktionsmechanismus

### ❓ Wie funktioniert die Klasse?

* **Welche Aufgabe hat diese Klasse?**: Sie hält die unveränderlichen Komponenten `X`, `Y`, `Z` und `W` vom generischen Typ `T` und stellt algebraische Operationen, Längen-/Distanzberechnungen, Interpolationsfunktionen sowie eine Swizzle-Eigenschaft (`Xyz`) bereit.
    
* **Was passiert, wenn sie die Aufgabe nicht tätigt?**: Nicht im Quellcode ersichtlich.
    

### ❓ Welche Prozesse führt sie aus?

* **Grundoperationen**: `Add`, `Sub`, `Scale`, `Negate`, `Abs`.
    
* **Produkte**: `Dot` (Skalarprodukt). Ein Kreuzprodukt ist nicht vorhanden (bewusst ausgelassen, da in 4D nicht eindeutig definiert).
    
* **Länge / Normalisierung**: `LengthSquared`, `Length`, `Normalize`.
    
* **Distanz**: `Distance`, `DistanceSquared`.
    
* **Interpolation / Utility**: `Lerp`, `Reflect`, `Clamp`, `Min`, `Max`.
    
* **Swizzling**: `Xyz` – liefert die `X`-, `Y`- und `Z`-Komponenten als `Vec3F<T>`, `W` wird verworfen.
    
* **Operatoren**: `+`, `-` (binär und unär), `*`, `/`, `==`, `!=`.
    
* **Was darf sie nicht tätigen?**: Nicht im Quellcode definiert.
    
* **Macht sie für eine andere Klasse Aufgaben oder für sich?**: Sie führt reine Selbstberechnungen aus und liefert bei jeder Operation eine neue `Vec4F<T>`-Instanz (bzw. `Vec3F<T>` bei `Xyz`) zurück.
    

### ❓ Welche Verantwortungen besitzt die Klasse?

* **Verantwortlich für**:
    
    * CPU*seitige, generische 4D-Vektor-Algebra.
        
    * Bereitstellung von Länge-, Distanz- und Interpolationsberechnungen.
        
    * Swizzling zu `Vec3F<T>` über die `Xyz`-Eigenschaft.
        
    * Gleichheitsvergleiche über `IEquatable<Vec4F<T>>`.
        
* **Ausdrücklich nicht verantwortlich für**:
    
    * GPU-Speicherlayout bzw. Interop-Datentransport – dafür ist `Vec4F` zuständig.
        
    * Eindeutige Kreuzprodukt-Berechnung (in 4D ohne zusätzlichen Operanden nicht definiert).
        

### ❓ Welche IO-Daten (Input & Output) fließen durch?

* **Input**: Skalarwerte `T` (Komponenten, Skalare), andere `Vec4F<T>`-Instanzen als Operanden, sowie optional eine `Vec3F<T>`-Instanz plus `T w` über den zusätzlichen Konstruktor.
    
* **Output**: Neue `Vec4F<T>`-Instanzen (bei algebraischen Operationen), eine `Vec3F<T>`-Instanz (bei `Xyz`), skalare Werte `T` (bei `Dot`, `Length`, `LengthSquared`, `Distance`, `DistanceSquared`), sowie `bool` (bei `Equals` und Vergleichsoperatoren).
    
* **Datenfluss**: Eingabewerte fließen in die jeweilige Berechnungsmethode; das Ergebnis wird stets als neue, unveränderliche Instanz oder als Skalarwert zurückgegeben, ohne die ursprünglichen Operanden zu verändern.
    

---

## ⚠️ Verhalten

### ❓ Ist es Multi-Thread Safe oder Main-Thread ONLY?

* Nicht explizit im Quellcode dokumentiert. Als unveränderlicher Werttyp (`readonly struct`) ohne veränderlichen Zustand ist die Struktur aufgrund des immutablen Designs threadsicher nutzbar.
    

### ❓ Hat es besondere Performance Regeln?

* Alle Methoden und Operatoren sind mit `[MethodImpl(MethodImplOptions.AggressiveInlining)]` markiert, um Inlining zur Laufzeit zu begünstigen.
    
* `Length()` promotet den Wert intern zu `double`, um `System.Math.Sqrt` zu nutzen, und wandelt das Ergebnis anschließend zurück in `T` (`T.CreateChecked`). Dies vermeidet laut Quellcode-Dokumentation eine zusätzliche `IRootFunctions<T>`-Constraint auf `T`.
    

### ❓ Gibt es bestimmte Vorraussetzungen?

* `T` muss die Schnittstelle `INumber<T>` implementieren (generische Mathematik-Restriktion).
    
* Für `Reflect(normal)` muss der übergebene `normal`-Vektor laut Quellcode-Dokumentation bereits normalisiert sein.
    

### ❓ Welche Garantien bzw. Invarianten gelten?

* **Garantie**: Alle algebraischen Operationen sind immutable – sie erzeugen stets eine neue Instanz, anstatt eine bestehende zu verändern.
    
* **Garantie**: `Normalize()` liefert bei einer Länge von `T.Zero` die Instanz `Zero` zurück, um eine Division durch Null zu vermeiden.
    

---

## 🩷 Cycle

Nicht relevant.

---

## 🐍 Pipeline

Nicht relevant.

---

## 📂 Verweise

### ❓ Wie sieht die Verbindung der Klasse zu anderen Daten/Komponenten aus?

* **Interfaces**:
    
    * `IEquatable<Vec4F<T>>`
        
* **Klassen**:
    
    * `Vec4` – sequenzielles GPU-Layout-Gegenstück (im Quellcode per `<seealso>` referenziert).
        
    * `Vec3F<T>` – direkte Code-Abhängigkeit über Konstruktor-Overload und die `Xyz`-Swizzle-Eigenschaft.
        

---
