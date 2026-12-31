---
Datum: 27.07.2026
Aktualisiert: 06.08.2026
Siehe auch: 
  - "[[Plane]]"
  - "[[Frustum]]"
  - "[[Ray]]"
tags:
  - Documentation
  - Mathematics
  - Geometry
---

# 📦 `Aabb<T>`

Die Struktur `Aabb<T>` repräsentiert eine achsparallele Bounding-Box (Axis-Aligned Bounding Box) im dreidimensionalen Raum durch ihre minimalen und maximalen Eckpunkte.

## 🏗️ Architektur

### ❓ Wo befindet sich diese Klasse?

* **Engine Layer**: `Mathematics`
    
* **Namespace**:
    
    * **Schnittstelle**: Nicht relevant.
        
    * **Implementierung**: `TKingEngine.Mathematics.Geometry`
        

### ❓ Warum existiert diese Klasse?

Die Klasse existiert, um achsparallele Bounding-Volumen bereitzustellen, die für Broad-Phase-Kollisionsabfragen, Viewport-Frustum-Culling, hierarchische räumliche Beschleunigungsstrukturen (Octrees/BVH) sowie schnelle Raycast-Vorfilterung verwendet werden.

### ❓ Welche Beziehungen hat die Klasse zu anderen Klassen?

* **Verträge / Schnittstellen**:
    
    * `IEquatable<Aabb<T>>` – ermöglicht typsichere Gleichheitsprüfung zwischen zwei `Aabb<T>`-Instanzen.
        
* **Generische Restriktion**: `T` muss `IFloatingPointIeee754<T>` und `IMinMaxValue<T>` implementieren.
    
* **Direkte Code-Abhängigkeiten**:
    
    * `Vec3F<T>` – die Struktur besteht aus den zwei `readonly`-Feldern `Min` und `Max` vom Typ `Vec3F<T>` und nutzt dessen Operationen (`Sub`, `Add`, `Clamp`, `Min`, `Max`, `Distance`, `DistanceSquared`) durchgängig.
        
    * `Mat4x4<T>` – dient als Eingabetyp der Transformationsmatrix in `TransformedBy` und wird dort über `TransformPoint` sowie die Matrixkomponenten `M11`–`M33` verwendet.
        
    * `MathConstants<T>` – stellt numerische Toleranzwerte wie `GeometryEpsilon` für stabile geometrische Vergleiche bereit, beispielsweise bei parallelen Ray-Axis-Slab-Tests.
          
* **Klasseneigenschaften**:
    
    * `readonly struct` (unveränderlicher Wert-Typ).
        

#### **Schnittstellen-Dokumentationen**

##### `IEquatable<Aabb<T>>`

Definiert die Methode `Equals(Aabb<T> other)`, welche die Gleichheit von `Min` und `Max` prüft.

### ❓ Warum wurde diese Architektur entschieden?

* **Empty als mathematischer Akkumulator**: `Empty` liefert eine invertierte Box (`Min = T.MaxValue`, `Max = T.MinValue`), die als Startzustand für Konsolidierungsschleifen (z. B. in `FromPoints`) dient und beim ersten `Expand`- bzw. `Union`-Aufruf automatisch auf die eingefügten Koordinaten „einschnappt".
    
* **Arvo's Fast-Bounding-Box-Transformation**: `TransformedBy` reprojiziert `Center` und `Extents` mithilfe absoluter Matrixzeilenwerte, anstatt alle acht Eckpunkte einzeln zu transformieren – eine dokumentierte Performance-Optimierung.
    
* **Keine Min/Max-Validierung**: Die Struktur validiert nicht explizit, dass `Min` komponentenweise unterhalb von `Max` liegt. Eine invertierte Box ist laut Quellcode-Dokumentation ein bewusst zulässiger Zustand für Akkumulations-Schleifen.
    
* **Hätte es Alternativen gegeben?**: Nicht im Quellcode dokumentiert.

### ❓ Fehlerverhalten?

* Es werden keine Exceptions geworfen.
    
* `SlabIntersect` behandelt den Sonderfall eines zur Achse parallelen Strahls (`|direction| < MathConstants<T>.GeometryEpsilon`) explizit:
     
    * Die Prüfung gilt nur dann als gültig, wenn der Startpunkt bereits innerhalb des betreffenden Achsen-Slabs liegt.
        
* Eine ungültige Min/Max-Konfiguration (invertierte Box) wird nicht als Fehler behandelt, sondern als gültiger Akkumulator-Zustand toleriert.
    

---

## ⚙️ Funktionsmechanismus

### ❓ Wie funktioniert die Klasse?

Die Struktur hält die zwei unveränderlichen Eckpunkte `Min` und `Max` vom Typ `Vec3F<T>`. Sie kann direkt über den Konstruktor, über die statische `Empty`-Instanz in Kombination mit `Expand`, über `FromPoints` (Punktwolken-Akkumulation) oder über `FromCenterExtents` erzeugt werden. Darüber hinaus stellt sie abgeleitete Eigenschaften (`Center`, `Size`, `Extents`) sowie Test-, Konsolidierungs-, Abstands-, Raycast- und Transformationsoperationen bereit.

### ❓ Welche Prozesse führt sie aus?

1. **Konstruktion**: Direkte Übergabe von `Min` und `Max` über den Konstruktor.
    
2. **FromPoints**: Startet bei `Empty` und akkumuliert iterativ per `Expand` über alle übergebenen Punkte, bis die minimale einschließende Box entsteht.
    
3. **FromCenterExtents**: Berechnet `Min`/`Max` aus einem Mittelpunkt und Halbausdehnungen (`center - extents`, `center + extents`).
    
4. **Contains / Intersects**: Prüfen komponentenweise, ob ein Punkt innerhalb der Box liegt bzw. ob zwei Boxen sich überlappen.
    
5. **Union / Expand / Inflate / Shrink**: Liefern jeweils neue Bounding-Box-Instanzen.
    
    * `Union` vereinigt zwei Bounding-Boxen.
        
    * `Expand` nimmt einen zusätzlichen Punkt in die Box auf.
        
    * `Inflate` vergrößert die Box gleichmäßig nach außen um einen positiven Randbetrag.
        
    * `Shrink` verkleinert die Box gleichmäßig nach innen um einen positiven Randbetrag.
        
6. **ClosestPoint / Distance / DistanceSquared**: Projizieren einen externen Punkt per `Clamp` auf die Box-Grenzen und berechnen anschließend die (quadrierte) Distanz.
    
7. **Raycast**: Führt pro Achse einen Slab-Schnitttest (`SlabIntersect`) durch, aktualisiert `tMin`/`tMax` und liefert bei gültigem Intervall die Eintrittsdistanz über den `out`-Parameter `distance`.
    
8. **TransformedBy**: Transformiert `Center` per `matrix.TransformPoint`, reprojiziert `Extents` über absolute Matrixzeilenwerte (Arvo-Verfahren) und erzeugt daraus über `FromCenterExtents` die neue, transformierte Box.
    
* **Was darf sie nicht tätigen?**: Nicht im Quellcode definiert.
    
* **Macht sie für eine andere Klasse Aufgaben oder für sich?**: Sie führt räumliche Berechnungen für sich selbst anhand der übergebenen Geometriedaten (`Vec3F<T>`, `Mat4x4<T>`, andere `Aabb<T>`-Instanzen) aus.
    

### ❓ Welche Verantwortungen besitzt die Klasse?

* **Verantwortlich für**:
    
    * Repräsentation eines achsparallelen Bounding-Volumens über `Min`/`Max`.
        
    * Konsolidierung und Größenanpassung von Bounding-Boxen (`Union`, `Expand`, `Inflate`, `Shrink`, `FromPoints`).
        
    * Enthaltens-, Schnitt-, Abstands- und Raycast-Tests.
        
    * Transformation der Box unter einer 4×4-Matrix (`TransformedBy`).
        
* **Ausdrücklich nicht verantwortlich für**:
    
    * Validierung der Min/Max-Beziehung.
        
    * Erzeugung der Transformationsmatrix selbst – dies übernimmt `Mat4x4<T>`.
        

### ❓ Welche IO-Daten (Input & Output) fließen durch?

* **Input**:
    
    * `Vec3F<T> min, max` (Konstruktor).
        
    * `ReadOnlySpan<Vec3F<T>> points` (`FromPoints`).
        
    * `Vec3F<T> center, extents` (`FromCenterExtents`).
        
    * `Vec3F<T> point` (`Contains`, `Expand`, `ClosestPoint`, `Distance`, `DistanceSquared`).
        
    * `Aabb<T> other` (`Intersects`, `Union`).
        
    * `T amount` (`Inflate`, `Shrink`).
        
    * `Vec3F<T> origin, direction` (`Raycast`).
        
    * `Mat4x4<T> matrix` (`TransformedBy`).
        
* **Output**:
    
    * `bool` (`Contains`, `Intersects`, `Raycast`, `Equals`, Vergleichsoperatoren).
        
    * `Aabb<T>` (`Union`, `Expand`, `Inflate`, `Shrink`, `TransformedBy`, `FromPoints`, `FromCenterExtents`).
        
    * `Vec3F<T>` (`Center`, `Size`, `Extents`, `ClosestPoint`).
        
    * `T` (`Distance`, `DistanceSquared`, sowie `out distance` bei `Raycast`).
        
    * `string` (`ToString`).
        
* **Datenfluss**: Punkte, Boxen oder Matrizen fließen in die jeweilige Test-, Konsolidierungs- oder Transformationsmethode; das Ergebnis ist stets eine neue `Aabb<T>`-Instanz, ein `Vec3F<T>`-Punkt, ein Skalarwert `T` oder ein boolesches Testergebnis, ohne die ursprüngliche Instanz zu verändern.
    

---

## ⚠️ Verhalten

### ❓ Welches Thread-Verhalten besteht?

* **Not Thread-Safe**. Nicht explizit im Quellcode dokumentiert.
    

### ❓ Hat es besondere Performance Regeln?

* Alle Methoden sind mit `[MethodImpl(MethodImplOptions.AggressiveInlining)]` markiert.
    
* `TransformedBy` implementiert laut Quellcode-Dokumentation Arvo's schnelle Bounding-Box-Transformationsmethode (Reprojektion von Center/Extents über absolute Matrixzeilenwerte) anstelle einer Einzeltransformation aller acht Eckpunkte.
    

### ❓ Gibt es bestimmte Vorraussetzungen?

* `T` muss `IFloatingPointIeee754<T>` und `IMinMaxValue<T>` implementieren.
    
* Bei `Raycast` muss `direction` normalisiert sein, damit die zurückgegebene `distance` einer realen Weltdistanz entspricht.
    

### ❓ Welche Garantien bzw. Invarianten gelten?

* **Garantie**: `Empty` liefert eine invertierte Box (`Min = T.MaxValue`, `Max = T.MinValue`), die als leerer mathematischer Akkumulator fungiert.
    
* **Garantie**: `DistanceSquared`/`Distance` liefern `T.Zero`, wenn der geprüfte Punkt innerhalb der Box liegt.
    
* **Garantie**: `Raycast` liefert bei einem innerhalb der Box liegenden Startpunkt eine Distanz von `T.Zero`.
    
* **Garantie**: `Inflate` akzeptiert ausschließlich positive Randwerte und erweitert die Box symmetrisch entlang aller Achsen.
    
* **Garantie**: `Shrink` akzeptiert ausschließlich positive Randwerte und reduziert die Box symmetrisch entlang aller Achsen.
    
* **Keine Garantie**: Es wird nicht validiert, dass `Min` komponentenweise unterhalb von `Max` liegt.
    
* **Keine Garantie**: Ein zu großer `Shrink`-Wert wird nicht automatisch verhindert und kann eine invertierte Bounding-Box erzeugen.

---

## 🩷 Cycle

Nicht relevant.

---

## 🐍 Pipeline

### ❓ Wie ist von der Klasse ihre Verbindung zu anderen Daten in Form eines Diagramms?

* **Was beschreibt das Diagramm?**: Den Ablauf des Slab-basierten Raycast-Schnitttests (`Raycast`) über alle drei Koordinatenachsen.
    

```mermaid
graph TD
    Ray[Origin + Direction] -->|Achse X| SlabX[SlabIntersect X]
    Ray -->|Achse Y| SlabY[SlabIntersect Y]
    Ray -->|Achse Z| SlabZ[SlabIntersect Z]

    SlabX --> Combine[tMin / tMax aktualisieren]
    SlabY --> Combine
    SlabZ --> Combine

    Combine -->|tMin <= tMax| Result[bool Treffer + distance]
```

---

## 📂 Verweise

### ❓ Wie sieht die Verbindung der Klasse zu anderen Daten/Komponenten aus?

* **Interfaces**:
    
    * `IEquatable<Aabb<T>>`
        
* **Structs**:
    
    * `Vec3F<T>` – Bestandteil der Felder `Min`/`Max` sowie durchgängig für Punktoperationen verwendet.
        
    * `Mat4x4<T>` – Eingabetyp der Transformationsmatrix in `TransformedBy`.
        
* **Weitere Dokumentation**:
    
    * `Frustum<T>` – verwendet `Aabb<T>` als Eingabetyp für den Schnitttest `Intersects`.
        

---
