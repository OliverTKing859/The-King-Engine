---
Datum: 27.07.2026
Aktualisiert: 06.08.2026
Siehe auch:
  - "[[Vec2]]"
  - "[[Vec2F]]"
  - "[[Vec2I]]"
  - "[[Vec3]]"
  - "[[Vec3F]]"
  - "[[Vec3I]]"
  - "[[Vec4]]"
  - "[[Vec4F]]"
  - "[[Vec4I]]"
  - "[[Frustum]]"
  - "[[Quat]]"
tags:
  - Documentation
  - Mathematics
  - Albredo
---

# 🧮 `Mat4x4` / `Mat4x4<T>`

Die Strukturen `Mat4x4` und `Mat4x4<T>` stellen 4×4-Matrizen innerhalb der Mathematik-Abstraktion der `TKingEngine` bereit.

Dabei besitzen beide Strukturen unterschiedliche Verantwortungen:

* `Mat4x4`
    
    * GPU-orientierte Speicherrepräsentation.
        
    * Dient ausschließlich als natives Datenlayout für Grafik-APIs.
        
* `Mat4x4<T>`
    
    * Generische CPU-Mathematikstruktur.
        
    * Dient für Transformationen, Kameraberechnungen und Projektionsmatrizen.
        

Beide Strukturen verwenden dieselbe Matrixkomponenten-Struktur mit 16 Elementen (`M11` bis `M44`), besitzen jedoch unterschiedliche Einsatzbereiche.

## 🏗️ Architektur

### ❓ Wo befindet sich diese Klasse?

* **Engine Layer**:
    
    * `Mathematics`
        
* **Namespace**:
    
    * `TKingEngine.Mathematics.Albredo`
        
* **Enthaltene Strukturen**:
    
    * `Mat4x4`
        
        * Nicht generisch.
            
        * GPU Layout Struktur.
            
    * `Mat4x4<T>`
        
        * Generische CPU Mathematik-Struktur.
            

### ❓ Warum existiert diese Klasse?

#### `Mat4x4`

`Mat4x4` existiert als Speicherlayout für Grafikdaten.

Die Struktur garantiert:

* Sequentielle Speicheranordnung.
    
* 16 zusammenhängende `float` Werte.
    
* Direkte Eignung für native GPU Buffer.
    
* Verwendung für Uniform Buffers und Push Constants.
    

Die Struktur besitzt keine mathematischen Transformationsoperationen.

#### `Mat4x4<T>`

`Mat4x4<T>` existiert als generische Mathematik-Abstraktion für 4×4 Transformationen.

Sie stellt Operationen bereit für:

* Translation.
    
* Skalierung.
    
* Rotation.
    
* Kameraansichten.
    
* Perspektivprojektionen.
    
* Matrixmultiplikation.
    
* Invertierung.
    
* Vektortransformationen.
    

Die Implementierung verwendet .NET Generic Math und besitzt keine Abhängigkeit zu externen Grafik- oder Mathematik-Bibliotheken.

### ❓ Welche Beziehungen hat die Klasse zu anderen Klassen?

#### Hat die Klasse Verträge oder Abstraktionen?

* `Mat4x4`
    
    * Keine Interfaces.
    
* `Mat4x4<T>
    
    * `IEquatable<Mat4x4<T>>`
        
        * Ermöglicht typisierten Gleichheitsvergleich.
            

#### Hat die Klasse Gemeinsamkeiten mit einer anderen Klasse?

Gemeinsamkeiten:

* `Mat4x4`
    
* `Mat4x4<T>`
    

Beide:

* Repräsentieren eine 4×4 Matrix.
    
* Verwenden die Komponenten:
    
    * `M11`
        
    * `M12`
        
    * `M13`
        
    * `M14`
        
    * bis
        
    * `M44`
        

Unterschied:

* `Mat4x4` verwendet fest `float`.
    
* `Mat4x4<T>` verwendet einen generischen Gleitkommatyp.
    

#### ❓ Warum wurde diese Architektur entschieden?

### Warum wurde diese umgesetzt?

Die Trennung zwischen `Mat4x4` und `Mat4x4<T>` ermöglicht eine klare Trennung zwischen:

* CPU-Mathematik.
    
* GPU-Datenübertragung.
    

`Mat4x4<T>` bleibt unabhängig von Grafik-APIs und ermöglicht mathematische Berechnungen mit unterschiedlichen Gleitkommatypen.

`Mat4x4` stellt dagegen ein fest definiertes Speicherlayout für native Grafikoperationen bereit.

### ❓ Fehlerverhalten?

#### `Mat4x4`

* Keine explizite Fehlerbehandlung vorhanden.
    

#### `Mat4x4<T>`

Bei ungültigen Zuständen:

* Matrixindex außerhalb des Bereichs in `this[row, col]`:
    
    * Wirft `ArgumentOutOfRangeException`.
        
* Matrix ohne Inverse:
    
    * `Invert()` gibt `Identity` zurück.
        
* Keine explizite `try-catch` Fehlerbehandlung vorhanden.
    

#### `CreatePerspective()`

* `aspectRatio <= 0`
    
    * `ArgumentOutOfRangeException`
        
* `near <= 0`
    
    * `ArgumentOutOfRangeException`
        
* `far <= near`
    
    * `ArgumentOutOfRangeException`
        

---

## ⚙️ Funktionsmechanismus

### ❓ Wie funktioniert die Klasse?

### `Mat4x4`

`Mat4x4` speichert 16 `float` Werte sequenziell.

Die Struktur besitzt:

* Öffentliche Matrixkomponenten.
    
* Einen Konstruktor zur Initialisierung aller Werte.
    

Sie führt keine mathematischen Operationen aus.

### `Mat4x4<T>`

`Mat4x4<T>` speichert 16 unveränderliche Matrixkomponenten.

Die Struktur besitzt:

* `readonly` Felder.
    
* Generische Gleitkommaarithmetik.
    
* Methoden zur Erstellung und Verarbeitung von Matrizen.
    

Alle Operationen erzeugen neue Matrixinstanzen.

### ❓ Welche Prozesse führt sie aus?

#### Matrix-Erstellung

Unterstützte Factory-Methoden:

* `Identity
    
    * Erstellt eine Identitätsmatrix.
        
* `CreateTranslation()`
    
    * Erstellt eine Verschiebungsmatrix.
        
* `CreateScale()
    
    * Erstellt eine Skalierungsmatrix.
        
* `CreateRotationX()`
    
    * Erstellt X-Achsenrotation.
        
* `CreateRotationY()`
    
    * Erstellt Y-Achsenrotation.
        
* `CreateRotationZ()`
    
    * Erstellt Z-Achsenrotation.
        
* `CreateFromQuaternion()`
    
    * Erstellt Rotationsmatrix aus `Quat<T>`.
        

#### Kamera- und Projektionserstellung

* `CreateLookAt()`
    
    * Erstellt eine rechtsdrehende View-Matrix.
        
    * Liegen `eye` und `target` praktisch auf derselben Position,
        
        * wird `Identity` zurückgegeben.
            
    * Ist der Up-Vektor parallel zur Blickrichtung,
        
        * wird automatisch ein alternativer Achsenvektor gewählt.
            
* `CreatePerspective()`
    
    * Erstellt eine perspektivische Projektionsmatrix
        
        * Rechtsgängige Perspektivprojektion mit **Depth Range 0..1 (Vulkan / Direct3D)**.
        
    * Verwendet:
        
        * Rechtsgängiges Koordinatensystem.
            
        * Depth Range `0..1`.
            

#### Matrixoperationen

* `Transpose()`
    
    * Vertauscht Zeilen und Spalten.
        
* `Determinant()`
    
    * Berechnet Determinante.
        
* `Invert()`
    
    * Berechnet inverse Matrix.
        
* `Multiply()`
    
    * Kombiniert zwei Matrizen.
        

#### Vektortransformationen

* `TransformPoint()`
    
    * Transformiert einen Punkt.
        
    * Setzt implizit `W = 1`.
        
    * Führt nach der Transformation eine Perspektivdivision (`x/w`, `y/w`, `z/w`) durch.
        
* `TransformDirection()`
    
    * Transformiert eine Richtung.
        
    * Ignoriert Translation.
        
* `TransformNormal()`
    
    * Transformiert Normalen.
        
        * Für korrekte Normalentransformation unter nicht-uniformer Skalierung muss die Matrix bereits die Inverse-Transpose der Model-Matrix darstellen.
            

### ❓ Was darf sie nicht tätigen?

#### `Mat4x4`

* Keine CPU-Mathematikoperationen durchführen.
    
* Keine Transformationen berechnen.
    

#### `Mat4x4<T>`

* Keine GPU-Datenübertragung durchführen.
    
* Keine Rendering-Kommunikation übernehmen.
    
* Keine Ressourcenverwaltung durchführen.
    

### ❓ Macht sie für eine andere Klasse Aufgaben oder für sich?

Die Strukturen stellen ausschließlich mathematische Datenoperationen bereit.

Sie unterstützen andere Systeme durch:

* Transformationsberechnung.
    
* Kamera-Matrix-Erstellung.
    
* GPU-Datenvorbereitung über `Mat4x4`.
    

### ❓ Welche Verantwortungen besitzt die Klasse?

#### Verantwortlich für:

`Mat4x4`

* GPU-kompatible Speicherung einer Matrix.
    
* Sicherstellung des sequentiellen Layouts.
    

`Mat4x4<T>`

* Speicherung einer generischen 4×4 Matrix.
    
* Durchführung mathematischer Matrixoperationen.
    
* Erstellung von Transformationsmatrizen.
    
* Transformation von Vektordaten.
    
* Berechnung von View-Matrizen.
    
* Berechnung von Projektionsmatrizen.
    

---

#### Ausdrücklich nicht verantwortlich für:

* Rendering.
    
* GPU-Kommunikation.
    
* Bufferverwaltung.
    
* Objekt- oder Szenenverwaltung.
    
* Transformationshierarchien.
    

---

### ❓ Welche IO-Daten (`Input & Output`) Daten fließen durch?

#### Input:

* Matrixkomponenten:
    
    * `M11` bis `M44`
        
* Vektordaten:
    
    * `Vec3F<T>`
        
    * `Vec4F<T>`
        
* Rotationsdaten:
    
    * `Quat<T>`
        
* Transformationswerte:
    
    * Skalierung.
        
    * Position.
        
    * Winkel.
        
    * Kameraparameter.
        

---

#### Output:

* Neue Matrizen:
    
    * `Mat4x4<T>`
        
* Transformierte Vektoren:
    
    * `Vec3F<T>`
        
    * `Vec4F<T>`
        
* Skalare Werte:
    
    * Determinante (`T`)
        
    * Vergleichswerte (`bool`)
        

---

#### Datenfluss:

```text
Transformationsdaten
        |
        v
   Mat4x4<T>
        |
        +--> Matrixoperationen
        |
        +--> Vektortransformation
        |
        v
  Transformierte Daten
```

---

## ⚠️ Verhalten

#### ❓ Welches Thread-Verhalten besteht?

* **Not Thread-Safe**. Nicht explizit im Quellcode dokumentiert.
    

Dadurch kann eine Instanz sicher zwischen Threads verwendet werden, solange keine externen Mutationen stattfinden.

`Mat4x4` besitzt öffentliche veränderbare Felder.

Eine Thread-Sicherheitsgarantie ist daher nicht definiert.

---

### ❓ Hat es besondere Performance Regeln?

Ja.

`Mat4x4<T>` verwendet:

* `readonly struct`
    
    * Keine Heap-Allokationen.
        
* `MethodImplOptions.AggressiveInlining`
    
    * Für häufig genutzte mathematische Operationen.
        
* Wertbasierte Rückgabe neuer Matrizen.
    

`Mat4x4` verwendet:

* `StructLayout(LayoutKind.Sequential)`
    
    * Garantiert Speicherlayout.
        
* Alle Methoden erzeugen ausschließlich Value Types.
    
* Keine Heap-Allokationen während normaler Matrixoperationen.
    

---

### ❓ Gibt es bestimmte Voraussetzungen?

#### `Mat4x4`

* Muss für GPU-Kommunikation verwendet werden.
    

---

#### `Mat4x4<T>`

* `T` muss:
    

```text
IFloatingPointIeee754<T>
```

implementieren.

* Kamerafunktionen erwarten gültige Koordinaten.
    
* Perspektivprojektion erwartet:
    
    * Positiven Near-Wert.
        
    * Far-Wert größer als Near.
        

---

### ❓ Welche Garantien bzw. Invarianten gelten?

* `Mat4x4<T>` bleibt unveränderlich.
    
* Die Matrix besitzt immer 16 Komponenten.
    
* `Identity` stellt keine geometrische Transformation dar.
    
* Matrixoperationen erzeugen neue Instanzen.
    
* Die Matrix verwendet:
    
    * Row-vector Multiplikation.
        
    * Row-major Speicherung.
        
* Translation befindet sich in:
    
    * `M41`
        
    * `M42`
        
    * `M43`
        
* Rechtshändiges Koordinatensystem.
    
* Tiefenbereich `0..1`.
    

---

## 🩷 Cycle

### ❓ Was ist ihr Cycle?

Nicht relevant.

Die Strukturen besitzen keinen Engine-Lifecycle.

---

### ❓ Welche Aufgabe hat die Klasse in diesem Cycle?

Nicht relevant.

---

### ❓ Was passiert wenn die Klasse diesen Cycle nicht abarbeitet?

Nicht relevant.

---

## 🐍 Pipeline

### ❓ Wie ist von der Klasse ihre Verbindung zu anderen Daten in Form eines Diagramms?

```mermaid
graph TD

    Vec3F[Vec3F<T>] --CreateTranslation / CreateRotation / CreateScale--> Matrix[Mat4x4<T>]
    Vec4F[Vec4F<T>] --> Matrix

    Quaternion[Quat<T>] --> Matrix

    Matrix --> Transform[Transformierte Daten]

    Matrix --> GPU[Mat4x4 GPU Layout]

```

---

### ❓ Was beschreibt das Diagramm?

Das Diagramm beschreibt:

* Eingang von mathematischen Daten.
    
* Erstellung und Verarbeitung von Matrizen.
    
* Weitergabe transformierter Daten.
    
* Übergang in das GPU-kompatible Layout.
    

---

## 📂 Verweise

### ❓ Wie sieht die Verbindung der Klasse zu anderen Daten/Komponenten aus?

#### Klassen:

* `Vec3F<T>`
    
    * Wird für Translation, Skalierung und Transformation verwendet.
        
* `Vec4F<T>`
    
    * Wird für homogene Vektortransformationen verwendet.
        
* `Quat<T>`
    
    * Wird zur Erstellung von Rotationsmatrizen verwendet.
        

---

#### Interfaces:

* `IEquatable<Mat4x4<T>>`
    

---

#### Weitere Dokumentation:

* `Vec3F<T>`
    
* `Vec4F<T>`
    
* `Quat<T>`
    

---

```mermaid
graph TD

    Vec3F[Vec3F<T>]
        .-> Mat4x4[Mat4x4<T>]

    Vec4F[Vec4F<T>]
        .-> Mat4x4

    Quat[Quat<T>]
        .-> Mat4x4

    IEquatable[IEquatable<Mat4x4<T>>]
        .-> Mat4x4

    Mat4x4
        ==> GPU[Mat4x4 GPU Layout]

```

---
