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
  - "[[Vec4F]]"
  - "[[Mat4x4]]"
  - "[[Quat]]"
tags:
  - Documentation
  - Mathematics
  - Albredo
  - Vector4
---

# 🧮 `Vec4I<T>`

Die Struktur `Vec4I<T>` ist ein generischer, unveränderlicher 4D-Vektor für CPU-seitige mathematische Operationen.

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
    
    * `IEquatable<Vec4I<T>>` – ermöglicht typsichere Gleichheitsprüfung zwischen zwei `Vec4I<T>`-Instanzen.
        
* **Generische Restriktion**: `T` muss `INumber<T>` implementieren (.NET Generic Math Interface).
    
* **Klasseneigenschaften**:
    * `readonly struct` (unveränderlicher Werttyp).
        
* **Direkte Code-Abhängigkeit**: `Vec3I<T>` – wird über einen zusätzlichen Konstruktor (`Vec4I(Vec3I<T> xyz, T w)`) sowie über die Swizzle-Eigenschaft `Xyz` (liefert `Vec3I<T>` unter Verwerfung von `W`) direkt verwendet.
    
* **Verwandte Typen**: `Vec4` – das sequenzielle GPU-Layout-Gegenstück (im Quellcode per `<seealso>` referenziert).
    

#### **Schnittstellen-Dokumentationen**

##### `IEquatable<Vec4I<T>>`

Definiert die Methode `Equals(Vec4I<T> other)`, welche die komponentenweise Gleichheit von `X`, `Y`, `Z` und `W` prüft.

### ❓ Warum wurde diese Architektur entschieden?

* **Warum wurde diese umgesetzt?**: Um ein immutables Design mittels .NET Generic Math zu verfolgen, das unabhängig von externen Grafik-Bibliotheken funktioniert.
    
* **Hätte es Alternativen gegeben?**: Nicht im Quellcode dokumentiert. Laut Quellcode-Dokumentation wurde ein binäres Kreuzprodukt bewusst weggelassen, da dieses in 4D ohne einen zusätzlichen Vektor-Operanden (äußere Algebra) nicht eindeutig definiert ist.
    

### ❓ Fehlerverhalten?

* Nicht im Quellcode ersichtlich. Es ist keine explizite Fehlerbehandlung (`try-catch`) enthalten.
    

---

## ⚙️ Funktionsmechanismus

### ❓ Wie funktioniert die Klasse?

* **Welche Aufgabe hat diese Klasse?**: Sie hält die unveränderlichen Komponenten `X`, `Y`, `Z` und `W` vom generischen Typ `T` und stellt algebraische Operationen, Utility-Funktionen sowie eine Swizzle-Eigenschaft (`Xyz`) bereit.
    
* **Was passiert, wenn sie die Aufgabe nicht tätigt?**: Nicht im Quellcode ersichtlich.
    

### ❓ Welche Prozesse führt sie aus?

* **Grundoperationen**: `Add`, `Sub`, `Scale`, `Negate`, `Abs`.
    
* **Produkte**: `Dot` (Skalarprodukt). Ein Kreuzprodukt ist nicht vorhanden (bewusst ausgelassen, da in 4D nicht eindeutig definiert).
    
* **Utility**: `Clamp`, `Min`, `Max`.
    
* **Swizzling**: `Xyz` – liefert die `X`-, `Y`- und `Z`-Komponenten als `Vec3I<T>`, `W` wird verworfen.
    
* **Operatoren**: `+`, `-` (binär und unär), `*`, `/`, `==`, `!=`.
    
* **Was darf sie nicht tätigen?**: Nicht im Quellcode definiert.
    
* **Macht sie für eine andere Klasse Aufgaben oder für sich?**: Sie führt reine Selbstberechnungen aus und liefert bei jeder Operation eine neue `Vec4I<T>`-Instanz (bzw. `Vec3I<T>` bei `Xyz`) zurück.
    

### ❓ Welche Verantwortungen besitzt die Klasse?

* **Verantwortlich für**:
    
    * CPU*seitige, generische 4D-Vektor-Algebra.
        
    * Swizzling zu `Vec3I<T>` über die `Xyz`-Eigenschaft.
        
    * Dot Product.
        
    * Gleichheitsvergleiche über `IEquatable<Vec4I<T>>`.
        
* **Ausdrücklich nicht verantwortlich für**:
    
    * GPU-Speicherlayout bzw. Interop-Datentransport – dafür ist `Vec4` zuständig.
        
    * Eindeutige Kreuzprodukt-Berechnung (in 4D ohne zusätzlichen Operanden nicht definiert).
        

### ❓ Welche IO-Daten (Input & Output) fließen durch?

* **Input**: Skalarwerte `T` (Komponenten, Skalare), andere `Vec4I<T>`-Instanzen als Operanden, sowie optional eine `Vec3I<T>`-Instanz plus `T w` über den zusätzlichen Konstruktor.
    
* **Output**: Neue `Vec4I<T>`-Instanzen (bei algebraischen Operationen), eine `Vec3I<T>`-Instanz (bei `Xyz`), skalare Werte `T` (bei `Dot`) sowie `bool` (bei `Equals` und Vergleichsoperatoren).
    
* **Datenfluss**: Eingabewerte fließen in die jeweilige Berechnungsmethode; das Ergebnis wird stets als neue, unveränderliche Instanz oder als Skalarwert zurückgegeben, ohne die ursprünglichen Operanden zu verändern.
    

---

## ⚠️ Verhalten

### ❓ Ist es Multi-Thread Safe oder Main-Thread ONLY?

* Nicht explizit im Quellcode dokumentiert. Als unveränderlicher Werttyp (`readonly struct`) ohne veränderlichen Zustand ist die Struktur aufgrund des immutablen Designs threadsicher nutzbar.
    

### ❓ Hat es besondere Performance Regeln?

* Alle Methoden und Operatoren sind mit `[MethodImpl(MethodImplOptions.AggressiveInlining)]` markiert, um Inlining zur Laufzeit zu begünstigen.
    

### ❓ Gibt es bestimmte Vorraussetzungen?

* `T` muss die Schnittstelle `INumber<T>` implementieren (generische Mathematik-Restriktion).
    

### ❓ Welche Garantien bzw. Invarianten gelten?

* **Garantie**: Alle algebraischen Operationen sind immutable – sie erzeugen stets eine neue Instanz, anstatt eine bestehende zu verändern.
    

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
    
    * `IEquatable<Vec4I<T>>`
        
* **Klassen**:
    
    * `Vec4` – sequenzielles GPU-Layout-Gegenstück (im Quellcode per `<seealso>` referenziert).
        
    * `Vec3I<T>` – direkte Code-Abhängigkeit über Konstruktor-Overload und die `Xyz`-Swizzle-Eigenschaft.
        

---
