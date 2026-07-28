---
Datum: 27.07.2026
tags:
  - Documentation
  - Abstraction
  - Geometry
---

# 📷 Plane & Plane-Side

Die `readonly struct Plane<T>` repräsentiert eine unendliche 3D-Ebene, mathematisch definiert durch die Ebenengleichung $Normal \cdot P + D = 0$. Das Enum `PlaneSide` beschreibt die räumliche Orientierung eines Punktes relativ zur Ebene (`Front`, `Back`, `On`). Sie wird bei Frustum-Culling, Kollisionsprüfungen, Clipping-Passes, Planar-Reflections und Wasseroberflächen-Physik eingesetzt.

---

## 🏗️ Architektur

### ❓ Wo befindet sich diese Klasse?

- **Engine Layer**: `Abstractions.Core.Geometry`
    
- **Namespace**:
    
    - **Schnittstelle**: `IEquatable<Plane<T>>`
    
    - **Implementierung**: `TKingEngine.Abstractions.Core.Geometry.Plane<T>`, `TKingEngine.Abstractions.Core.Geometry.PlaneSide`
    



### ❓ Warum existiert diese Klasse?

Die Klasse bietet eine mathematische Abstraktion für 3D-Ebenen im CPU-Bereich. Sie stellt Hilfsfunktionen für Culling, Klassifizierung von Punkten und Raycasting bereit.

### ❓ Welche Beziehungen hat die Klasse zu anderen Klassen?

- **Verträge / Schnittstellen**:
    
    - `IEquatable<Plane<T>>` – *Schnittstelle zur Auswertung struktureller Gleichheit zweier Ebenen.*
        
    - `IFloatingPointIeee754<T>` – *Generic Math Interface zur Einschränkung des generischen Datentyps T auf IEEE 754 Fließkommazahlen.*
        
- **Klasseneigenschaften**:
    
    - `readonly struct` (Unveränderliche Werttyp-Struktur).
        
    - `enum PlaneSide` (Orientierungselement mit den Werten `Front`, `Back`, `On`).
        
- **Kopplungen / Bezogene Typen**:
    
    - `Vec3D<T>` – *Wird zur Repräsentation der Normalen (`Normal`) und von Raumpunkten genutzt.*
        
    - `Frustum<T>` – *In der Dokumentation referenzierte Zielstruktur für Culling-Passes.*
        

### ❓ Warum wurde diese Architektur entschieden?

- **Gründe für das Design**:
    
- **CPU-Side Culling Helper**: Wurde als reine CPU-Hilfsstruktur konzipiert (kein direktes GPU-Gegenstück; für Shader werden `vec4`-Parameter empfohlen).
    
- **Performance & Immutabilität**: Als `readonly struct` ist die Ebene unveränderlich und speichereffizient.
    
- **Flexible Konstruktion**: Kann über Normale und Distanz, Normale und Punkt auf der Ebene oder über drei Raum-Punkte (`FromPoints`) initialisiert werden.
    

### ❓ Fehlerverhalten?

Im bereitgestellten Quellcode ist keine explizite Exception-Behandlung enthalten.

- In `Normalize()` wird bei einer Null-Normalen (`length == T.Zero`) das bestehende Objekt unbeschädigt zurückgegeben, um Division durch Null zu vermeiden.
    
- In `Raycast(...)` wird bei einer zu geringen Nenner-Differenz (`T.Abs(denominator) < T.Epsilon`) `false` mit `distance = T.Zero` zurückgegeben.
    

---

## ⚙️ Funktionsmechanismus

### ❓ Wie funktioniert die Klasse?

`Plane<T>` speichert eine Normale (`Normal`) und einen Distanz-Offset (`D`). `FromPoints` berechnet die Normale über das Kreuzprodukt von zwei Richtungsvektoren ($b - a \times c - a$) und normalisiert diese. `DistanceToPoint` ermittelt den vorzeichenbehafteten Abstand via $Normal \cdot Point + D$. `CassifyPoint` nutzt diesen Abstand und vergleicht ihn mit einer Toleranz (`epsilon`), um Werte im `PlaneSide`-Enum einzustufen. `Raycast` bestimmt den Schnittpunkt eines Strahls über das Skalarprodukt der Normalen mit der Strahlrichtung.

### ❓ Welche Prozesse führt sie aus?

1. **Konstruktion (`Plane`)**: Speichert `Normal` und `D` direkt oder berechnet $D = -Normal \cdot PointOnPlane$.
    
2. **Punktbasierte Erzeugung (`FromPoints`)**: Erzeugt eine Ebene aus drei gegen den Uhrzeigersinn gewickelten Punkten via Kreuzprodukt und `Normalize()`.
    
3. **Normalisierung (`Normalize`)**: Skaliert Normale und $D$ durch die Länge der Normalen (sofern $Length > 0$).
    
4. **Abstandsberechnung (`DistanceToPoint`)**: Berechnet den vorzeichenbehafteten Abstand zu einem Punkt.
    
5. **Punkt-Klassifizierung (`CassifyPoint`)**: Gibt `PlaneSide.Front`, `PlaneSide.Back` oder `PlaneSide.On` basierend auf `epsilon` zurück.
    
6. **Orientierungsumkehr (`Flip`)**: Invertiert die Normale (`Negate()`) und negiert den Distanzwert $-D$.
    
7. **Strahl-Schnittpunkt (`Raycast`)**: Berechnet die Distanz, nach der ein Strahl die Ebene durchstößt.
    
8. **Gleichheitsprüfungen (`Equals`, `operator==`, `operator!=`, `GetHashCode`, `ToString`)**: Evaluieren `Normal` und `D`.
    

- **Was darf sie nicht tätigen?**: Die Instanz darf nach der Initialisierung nicht verändert werden.
    
- **Macht sie für eine andere Klasse Aufgaben oder für sich?**: Sie führt mathematische Transformationen und Räumlichkeitsprüfungen für das Engine-System aus.
    

### ❓ Welche Verantwortungen besitzt die Klasse?

- **Verantwortlich für**:
    
    - Die exakte Repräsentation einer 3D-Ebene ($Normal \cdot P + D = 0$).
        
    - Das Berechnen von Abständen und Punkt-Orientierungen.
        
    - Das Durchführen von Raycast-Schnittmengenanalysen.
        
- **Ausdrücklich nicht verantwortlich für**:
    
    - Die direkte Übergabe als Shader-Ressource an die GPU.
        

### ❓ Welche IO-Daten (Input & Output) fließen durch?

- **Input**:
    
    - `Vec3D<T> normal`, `T d`, `Vec3D<T> pointOnPlane` im Konstruktor.
        
    - `Vec3D<T> a, b, c` bei `FromPoints`.
        
    - `Vec3D<T> point`, `T epsilon` bei `DistanceToPoint` / `CassifyPoint`.
        
    - `Vec3D<T> origin`, `Vec3D<T> direction` bei `Raycast`.
        
- **Output**:
    
    - `Plane<T>` bei `FromPoints`, `Normalize`, `Flip`.
        
    - `T` bei `DistanceToPoint`.
        
    - `PlaneSide` bei `CassifyPoint`.
        
    - `bool` sowie `out T distance` bei `Raycast`.
        
- **Datenfluss**: Parameter werden in mathematischen Formeln verarbeitet und erzeugen Abstände, Klassifizierungen oder neue Ebenen-Instanzen.
    

---

## ⚠️ Verhalten

### ❓ Ist es Multi-Thread Safe oder Main-Thread ONLY?

- **Multi-Thread Safe**. Als `readonly struct` ist die Struktur vollständig unveränderlich und kann parallel ohne Synchronisierung auf verschiedenen Threads verwendet werden.
    

### ❓ Hat es besondere Performance Regeln?

- Sämtliche Methoden und Operatoren besitzen das Attribut `[MethodImpl(MethodImplOptions.AggressiveInlining)]`, um Aufruf-Overhead zu vermeiden.
    

### ❓ Gibt es bestimmte Vorraussetzungen?

- Der Generische Typ `T` ist an `IFloatingPointIeee754<T>` gebunden.
    
- Für korrekte Distanz- und Klassifizierungsergebnisse (`DistanceToPoint`, `CassifyPoint`, `Raycast`) muss die Normale der Ebene normalisiert sein.
    

### ❓ Welche Garantien bzw. Invarianten gelten?

- **Garantie**: Unveränderbarkeit von `Normal` und `D`.
    

---

## 🩷 Cycle

Nicht relevant. `Plane<T>` und `PlaneSide` nehmen nicht am Orchestrator- oder Lifecycle-Prozess teil.

---

## 🐍 Pipeline

### ❓ Wie ist von der Klasse ihre Verbindung zu anderen Daten in Form eines Diagramms?

Plane Creation (FromPoints / Constructor) ➔ Optional Normalization ➔ Queries (DistanceToPoint / CassifyPoint / Raycast)

---

## 📂 Verweise

### ❓ Wie sieht die Verbindung der Klasse zu anderen Daten/Komponenten aus?

```mermaid
graph TD
    Plane .-> IEquatable
    Plane .-> IFloatingPointIeee754
    Plane --> Vec3D
    Plane --> PlaneSide

```

- **Interfaces**:
    
    - `IEquatable<Plane<T>>`
        
    - `IFloatingPointIeee754<T>`
        


- **Typen & Enums**:
    
    - `PlaneSide`
        
    - `Vec3D<T>`
        
    - `Frustum<T>`
        

---
