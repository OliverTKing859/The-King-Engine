---
Datum: 27.07.2026
Aktualisiert: 06.08.2026
Siehe auch: 
  - "[[Vec3F]]"
  - "[[Aabb]]"
  - "[[Frustum]]"
  - "[[Ray]]"
tags:
  - Documentation
  - Mathematics
  - Geometry
---

# 📷 Plane & Plane-Side

Die `readonly struct Plane<T>` repräsentiert eine unendliche 3D-Ebene, mathematisch definiert durch die Ebenengleichung $Normal \cdot P + D = 0$. Das Enum `PlaneSide` beschreibt die räumliche Orientierung eines Punktes relativ zur Ebene (`Front`, `Back`, `On`). Sie wird bei Frustum-Culling, Kollisionsprüfungen, Clipping-Passes, Planar-Reflections und Wasseroberflächen-Physik eingesetzt.

---

## 🏗️ Architektur

### ❓ Wo befindet sich diese Klasse?

* **Engine Layer**: `Mathematics`
    
* **Namespace**:
    
    * **Schnittstelle**: `IEquatable<Plane<T>>`
        
    * **Implementierung**: `TKingEngine.Mathematics.Geometry.Plane<T>`, `TKingEngine.Mathematics.Geometry.PlaneSide`
        

### ❓ Warum existiert diese Klasse?

Die Klasse bietet eine mathematische Abstraktion für 3D-Ebenen im CPU-Bereich. Sie stellt Hilfsfunktionen für Culling, Klassifizierung von Punkten und Raycasting bereit.

### ❓ Welche Beziehungen hat die Klasse zu anderen Klassen?

* **Verträge / Schnittstellen**:
    
    * `IEquatable<Plane<T>>` – *Schnittstelle zur Auswertung struktureller Gleichheit zweier Ebenen.*
        
    * `IFloatingPointIeee754<T>` – *Generic Math Interface zur Einschränkung des generischen Datentyps T auf IEEE 754 Fließkommazahlen.*
        
* **Klasseneigenschaften**:
    
    * `readonly struct` *(Unveränderliche Werttyp-Struktur).*
        
    * `enum PlaneSide` *(Orientierungselement mit den Werten `Front`, `Back`, `On`).*
        
* **Kopplungen / Bezogene Typen**:
    
    * `Vec3D<T>` – *Wird zur Repräsentation der Normalen (`Normal`) und von Raumpunkten genutzt.*
        
    * `Frustum<T>` – *In der Dokumentation referenzierte Zielstruktur für Culling-Passes.*
        
    * `MathConstants<T>` – *Liefert zentrale numerische Toleranzen für Normalisierung, Geometrieklassifikation und Schnittberechnungen.*
        

### ❓ Warum wurde diese Architektur entschieden?

* **Gründe für das Design**:
    
* **CPU-Side Culling Helper**: Wurde als reine CPU-Hilfsstruktur konzipiert (kein direktes GPU-Gegenstück; für Shader werden `vec4`-Parameter empfohlen).
    
* **Performance & Immutabilität**: Als `readonly struct` ist die Ebene unveränderlich und speichereffizient.
    
* **Flexible Konstruktion und automatische Stabilisierung**:
    
    * Die Konstruktorvariante mit Normalvektor und Distanz normalisiert die Eingabe automatisch.
        
    * Dadurch bleiben Distanzberechnungen unabhängig von der ursprünglichen Länge des Normalvektors.
        
    * Ungültige oder nahezu Null-Normalen erzeugen keine undefinierten Werte, sondern werden als leere Ebene (`Normal = Zero`, `D = Zero`) behandelt.
        

### ❓ Fehlerverhalten?

Die Struktur besitzt mehrere mathematische Schutzmechanismen:

* **Konstruktor (`Plane(normal, d)`)**
    
    * Prüft die Länge der Normalen gegen:
        
        * `MathConstants<T>.NormalizationEpsilon`
            
    * Bei einer ungültigen Normalen wird eine Null-Ebene erzeugt:
        
        * `Normal = Vec3F<T>.Zero`
            
        * `D = T.Zero`
            
* **`FromPoints`**
    
    * Prüft, ob die drei Punkte kollinear sind.
        
    * Bei fehlender Ebenendefinition wird eine `ArgumentException` ausgelöst.
        
* **`Normalize()`**
    
    * Verhindert Division durch Null.
        
        * Eine bereits ungültige Ebene wird unverändert zurückgegeben.
            
* **`Raycast()`** - Parallele Strahlen werden über:
    
    * `MathConstants<T>.IntersectionEpsilon` erkannt.
        
    * Ergebnis: - `false` - `distance = T.Zero`
        

---

## ⚙️ Funktionsmechanismus

### ❓ Wie funktioniert die Klasse?

`Plane<T>` speichert eine normalisierte Normale (`Normal`) und den Distanzterm (`D`).

Der Konstruktor normalisiert die Ebenengleichung automatisch, indem beide Werte mit der inversen Normalenlänge skaliert werden.

`FromPoints` erzeugt die Normale über ein Kreuzprodukt zweier Richtungsvektoren und validiert vorher, ob die drei Punkte tatsächlich eine Ebene bilden.

Alle Distanz-, Klassifizierungs- und Raycast-Berechnungen verwenden zentrale numerische Grenzwerte aus `MathConstants<T>`.

### ❓ Welche Prozesse führt sie aus?

1. **Konstruktion (`Plane`)**:
    
    1. Berechnet die Länge der übergebenen Normalen.
        
    2. Prüft gegen `MathConstants<T>.NormalizationEpsilon`.
        
    3. Bei gültiger Länge: - Normalisiert die Normale. - Skaliert den Distanzterm entsprechend.
        
    4. Bei ungültiger Länge: - Erstellt eine Null-Ebene.
        
2. **Punktbasierte Erzeugung (`FromPoints`)**: Erzeugt eine Ebene aus drei gegen den Uhrzeigersinn gewickelten Punkten via Kreuzprodukt und `Normalize()`.
    
    * Berechnet die Kreuzprodukt-Normale.
        
    * Prüft die quadratische Länge gegen:
        
    * `MathConstants<T>.NormalizationEpsilonSquared`
        
    * Kollineare Punkte werden abgelehnt.
        
    
3. **Normalisierung (`Normalize`)**: Skaliert Normale und $D$ durch die Länge der Normalen (sofern $Length > 0$).
    
4. **Abstandsberechnung (`DistanceToPoint`)**: Berechnet den vorzeichenbehafteten Abstand zu einem Punkt.
    
5. **Punkt-Klassifizierung (`CassifyPoint`)**: Gibt `PlaneSide.Front`, `PlaneSide.Back` oder `PlaneSide.On` basierend auf einer numerischen Toleranz zurück. Die parameterlose Überladung verwendet automatisch: `MathConstants<T>.GeometryEpsilon`
    
6. **Orientierungsumkehr (`Flip`)**: Invertiert die Normale (`Negate()`) und negiert den Distanzwert $-D$.
    
7. **Strahl-Schnittpunkt (`Raycast`)**: Der Schnittpunkttest verwendet: `MathConstants<T>.IntersectionEpsilon` um nahezu parallele Strahlen stabil zu erkennen.
    
8. **Gleichheitsprüfungen (`Equals`, `operator==`, `operator!=`, `GetHashCode`, `ToString`)**: Evaluieren `Normal` und `D`.
    
* **Was darf sie nicht tätigen?**: Die Instanz darf nach der Initialisierung nicht verändert werden.
    
* **Macht sie für eine andere Klasse Aufgaben oder für sich?**: Sie führt mathematische Transformationen und Räumlichkeitsprüfungen für das Engine-System aus.
    

### ❓ Welche Verantwortungen besitzt die Klasse?

* **Verantwortlich für**:
    
    * Die exakte Repräsentation einer 3D-Ebene ($Normal \cdot P + D = 0$).
        
    * Das Berechnen von Abständen und Punkt-Orientierungen.
        
    * Das Durchführen von Raycast-Schnittmengenanalysen.
        
    * Normalisierung und Stabilisierung der Ebenendarstellung.
        
    * Schutz vor ungültigen Normalen.
        
    * Numerisch robuste Klassifizierungs- und Schnittberechnungen.
        
* **Ausdrücklich nicht verantwortlich für**:
    
    * Die direkte Übergabe als Shader-Ressource an die GPU.
        

### ❓ Welche IO-Daten (Input & Output) fließen durch?

* **Input**:
    
    * `Vec3D<T> normal`, `T d`, `Vec3D<T> pointOnPlane` im Konstruktor.
        
    * `Vec3D<T> a, b, c` bei `FromPoints`.
        
    * `Vec3D<T> point`, `T epsilon` bei `DistanceToPoint` / `CassifyPoint`.
        
    * `Vec3D<T> origin`, `Vec3D<T> direction` bei `Raycast`.
        
    * `MathConstants<T>`:
        
        * `NormalizationEpsilon`
            
        * `NormalizationEpsilonSquared`
            
        * `GeometryEpsilon`
            
        * `IntersectionEpsilon`
            
* **Output**:
    
    * `Plane<T>` bei `FromPoints`, `Normalize`, `Flip`.
        
    * `T` bei `DistanceToPoint`.
        
    * `PlaneSide` bei `CassifyPoint`.
        
    * `bool` sowie `out T distance` bei `Raycast`.
        
* **Datenfluss**: Parameter werden in mathematischen Formeln verarbeitet und erzeugen Abstände, Klassifizierungen oder neue Ebenen-Instanzen.
    

---

## ⚠️ Verhalten

### ❓ Welches Thread-Verhalten besteht?

* **Not Thread-Safe**. Nicht explizit im Quellcode dokumentiert.
    

### ❓ Hat es besondere Performance Regeln?

* Sämtliche Methoden und Operatoren besitzen das Attribut `[MethodImpl(MethodImplOptions.AggressiveInlining)]`, um Aufruf-Overhead zu vermeiden.
    
* Alle Methoden besitzen weiterhin `[MethodImpl(MethodImplOptions.AggressiveInlining)]`.
    
* Normalisierungs- und Vergleichsoperationen vermeiden unnötige Divisionen durch vorberechnete Grenzwerte.
    
* Die Struktur bleibt ein kleiner immutable Value-Type.
    

### ❓ Gibt es bestimmte Vorraussetzungen?

* Der Generische Typ `T` muss `IFloatingPointIeee754<T>` implementieren.
    
* Für stabile Berechnungen müssen die globalen mathematischen Konstanten von `MathConstants<T>` verfügbar sein.
    
* Für physikalisch korrekte Distanzwerte muss die Ebene normalisiert sein.
    
* Für korrekte Distanz- und Klassifizierungsergebnisse (`DistanceToPoint`, `CassifyPoint`, `Raycast`) muss die Normale der Ebene normalisiert sein.
    

### ❓ Welche Garantien bzw. Invarianten gelten?

* **Garantie**:
    
    * Die Struktur ist unveränderlich.
          
    * Gültige Ebenen besitzen eine normalisierte Normale.
        
    * Raycast- und Distanzoperationen verwenden numerische Schutzgrenzen.
        
* **Garantie nach Konstruktor mit Normal/D**:
    
    * Die Ebenengleichung bleibt mathematisch identisch, wird aber auf Einheitsnormalen skaliert.
        
* **Keine Garantie**:
    
    * Eine direkt über `Plane(normal, pointOnPlane)` erzeugte Ebene ist nicht automatisch normalisiert.
        

---

## 🩷 Cycle

Nicht relevant. `Plane<T>` und `PlaneSide` nehmen nicht am Orchestrator- oder Lifecycle-Prozess teil.

---

## 🐍 Pipeline

### ❓ Wie ist von der Klasse ihre Verbindung zu anderen Daten in Form eines Diagramms?

Plane Creation
(Constructor / FromPoints)
        |
        v
Normal Validation
(MathConstants NormalizationEpsilon)
        |
        v
Normalization
        |
        v
Spatial Queries
(Distance / Classification / Raycast)
        |
        v
Numerical Stable Results
(MathConstants Geometry + Intersection Epsilon)

---

## 📂 Verweise

### ❓ Wie sieht die Verbindung der Klasse zu anderen Daten/Komponenten aus?

```mermaid
graph TD
    Plane .-> IEquatable
    Plane .-> IFloatingPointIeee754
    Plane --> Vec3D
    Plane --> PlaneSide
    Plane --> MathConstants

    MathConstants --> NormalizationEpsilon
    MathConstants --> GeometryEpsilon
    MathConstants --> IntersectionEpsilon
```

* **Interfaces**:
    
    * `IEquatable<Plane<T>>`
        
    * `IFloatingPointIeee754<T>`
        
* **Typen & Enums**:
    
    * `PlaneSide`
        
    * `Vec3D<T>`
        
    * `Frustum<T>`
        
    * `MathConstants<T>`
        

---
