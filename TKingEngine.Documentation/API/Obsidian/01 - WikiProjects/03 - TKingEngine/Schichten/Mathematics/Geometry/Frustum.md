---
Datum: 27.07.2026
Aktualisiert: 06.08.2026
Siehe auch: 
  - "[[Aabb]]"
  - "[[Plane]]"
  - "[[Ray]]"
tags:
  - Documentation
  - Mathematics
  - Geometry
---

# 📷 FrustumPlane

Das Enum `FrustumPlane` identifiziert eine der sechs Ebenen, die das Begrenzungsvolumen eines `Frustum<T>` definieren.

## 🏗️ Architektur

### ❓ Wo befindet sich diese Klasse?

* **Engine Layer**: `Mathematics`
    
* **Namespace**:
    
    * **Schnittstelle**: Nicht relevant.
        
    * **Implementierung**:
        
        * `TKingEngine.Mathematics.Geometry.Frustum<T>`
            
        * `TKingEngine.Mathematics.Geometry.FrustumPlane`
            

### ❓ Warum existiert diese Klasse?

Das Enum existiert, um die sechs Clipping-Ebenen eines `Frustum<T>` (`Left`, `Right`, `Bottom`, `Top`, `Near`, `Far`) typsicher zu identifizieren und als Schlüssel für den Indexer-Zugriff auf eine konkrete Ebene bereitzustellen.

### ❓ Welche Beziehungen hat die Klasse zu anderen Klassen?

* Wird als Schlüsseltyp im Indexer `Frustum<T>.this[FrustumPlane]` verwendet, um die entsprechende `Plane<T>`-Instanz abzurufen.
    

### ❓ Warum wurde diese Architektur entschieden?


### ❓ Fehlerverhalten?

Nicht relevant.

---

## ⚙️ Funktionsmechanismus

### ❓ Wie funktioniert die Klasse?

Das Enum besitzt sechs Werte (`Left`, `Right`, `Bottom`, `Top`, `Near`, `Far`), die jeweils eine Seite des Frustums repräsentieren.

### ❓ Welche Prozesse führt sie aus?

Nicht relevant.

### ❓ Welche Verantwortungen besitzt die Klasse?

* **Verantwortlich für**: Typsichere Identifikation einer der sechs Frustum-Ebenen.
    
* **Ausdrücklich nicht verantwortlich für**: Die eigentliche Ebenen-Definition oder -Berechnung – dies übernimmt `Plane<T>` innerhalb von `Frustum<T>`.
    

### ❓ Welche IO-Daten (Input & Output) fließen durch?

Nicht relevant.

---

## ⚠️ Verhalten

Nicht relevant.

---

## 🩷 Cycle

Nicht relevant.

---

## 🐍 Pipeline

Nicht relevant.

---

## 📂 Verweise

### ❓ Wie sieht die Verbindung der Klasse zu anderen Daten/Komponenten aus?

* **Klassen/Structs**:
    
    * `Frustum<T>` – verwendet dieses Enum als Indexer-Schlüssel.
        

---

# 🎥 `Frustum<T>`

Die Struktur `Frustum<T>` repräsentiert das Kamera-Sichtvolumen (View Frustum) als sechs nach innen gerichtete räumliche Clipping-Ebenen und dient primär dem Sichtbarkeits-Culling.

## 🏗️ Architektur

### ❓ Wo befindet sich diese Klasse?

* **Engine Layer**: `Abstractions`
    
* **Namespace**:
    
    * **Schnittstelle**: Nicht relevant.
        
    * **Implementierung**: `TKingEngine.Abstractions.Core.Geometry`
        

### ❓ Warum existiert diese Klasse?

Die Klasse existiert, um das Kamera-Sichtvolumen als sechs Clipping-Ebenen (`Left`, `Right`, `Bottom`, `Top`, `Near`, `Far`) abzubilden und darauf aufbauend Sichtbarkeits-Culling (Punkt- und AABB-Tests gegen das Sichtvolumen) zu ermöglichen.

### ❓ Welche Beziehungen hat die Klasse zu anderen Klassen?

* **Verträge / Schnittstellen**:
    
    * `IEquatable<Frustum<T>>` – ermöglicht typsichere Gleichheitsprüfung zwischen zwei `Frustum<T>`-Instanzen.
        
* **Generische Restriktion**: `T` muss `IFloatingPointIeee754<T>` und `IMinMaxValue<T>` implementieren.
    
* **Direkte Code-Abhängigkeiten**:
    
    * `Plane<T>` – die Struktur besteht aus sechs `readonly Plane<T>`-Feldern (`Left`, `Right`, `Bottom`, `Top`, `Near`, `Far`).
        
    * `Vec3F<T>` – wird zur Konstruktion der Ebenen-Normalen in `FormViewProjection` sowie zur Ermittlung des "positive vertex" in `IsInFrontOfOrIntersecting` verwendet.
          
    * `MathConstants<T>` – stellt die geometrischen Toleranzwerte für stabile Culling-Vergleiche bereit.
        
    * `Mat4x4<T>` – dient als Eingabetyp der kombinierten View-Projection-Matrix in der Factory-Methode `FormViewProjection`.
        
    * `Aabb<T>` – dient als Eingabetyp für den Schnitttest `Intersects`.
        
    * `FrustumPlane` – wird als Indexer-Schlüssel verwendet (`this[FrustumPlane]`).
        
* **Klasseneigenschaften**:
    
    * `readonly struct` (unveränderlicher Wert-Typ).
        

#### **Schnittstellen-Dokumentationen**

##### `IEquatable<Frustum<T>>`

Definiert die Methode `Equals(Frustum<T> other)`, welche die Gleichheit aller sechs Ebenen (`Left`, `Right`, `Bottom`, `Top`, `Near`, `Far`) prüft.

### ❓ Warum wurde diese Architektur entschieden?

* **Warum wurde diese umgesetzt?**: Die sechs Ebenen werden mittels des Gribb-Hartmann-Algorithmus aus einer kombinierten View-Projection-Matrix extrahiert.
    
* **Konventionsabhängigkeit**: `FormViewProjection` kombiniert Spalten (statt Zeilen) der Matrix, da `Mat4x4<T>` eine Row-Vector-Multiplikation (`v' = v · M`) verwendet. Ändert sich die zugrunde liegende Matrix-Konvention auf Column-Vektoren, muss die Extraktionslogik auf Zeilen-Extraktion umgestellt werden.
    
* **Tiefenbereich-Abhängigkeit**: Die Struktur setzt einen 0..1-Tiefenbereich (Vulkan-/Direct3D-Stil) voraus, passend zu Projektionsmatrizen aus `Mat4x4<T>.CreatePerspective`. Bei Verwendung von Projektionsmatrizen mit -1..1-Tiefenbereich (OpenGL-Stil) muss die Formel zur Extraktion der Near-Ebene angepasst werden.
    
* **Bewusst ausgelassenes Verhalten**: Ein binäres Kreuzprodukt bzw. alternative Extraktionsverfahren sind nicht im Quellcode dokumentiert.
    
* Einheitliche numerische Toleranzen:
      
    * Die Struktur verwendet `MathConstants<T>.GeometryEpsilon` anstatt eigener Grenzwerte.
          
    * Dadurch bleiben Frustum-Culling, Plane-Klassifikation und andere geometrische Operationen mathematisch konsistent.
          

### ❓ Fehlerverhalten?

* Der Indexer `this[FrustumPlane]` wirft eine `ArgumentOutOfRangeException`, wenn ein nicht abgedeckter `FrustumPlane`-Wert übergeben wird (`default`-Zweig des `switch`-Ausdrucks).
    
* Darüber hinaus ist keine weitere explizite Fehlerbehandlung im Quellcode ersichtlich.
    

---

## ⚙️ Funktionsmechanismus

### ❓ Wie funktioniert die Klasse?

Die Struktur hält sechs `readonly Plane<T>`-Felder. Sie kann entweder direkt über den Konstruktor mit sechs expliziten Ebenen erzeugt werden, oder über die Factory-Methode `FormViewProjection` aus einer kombinierten View-Projection-Matrix (`Mat4x4<T>`) abgeleitet werden. Zusätzlich stellt sie einen Indexer sowie die Testmethoden `Contains` und `Intersects` bereit.

### ❓ Welche Prozesse führt sie aus?

1. **Konstruktion**: Direkte Übergabe von sechs `Plane<T>`-Instanzen (`Left`, `Right`, `Bottom`, `Top`, `Near`, `Far`) über den Konstruktor.
    
2. **FormViewProjection**: Kombiniert die Spalten der übergebenen View-Projection-Matrix gemäß Gribb-Hartmann-Verfahren zu sechs Rohebenen und normalisiert jede resultierende Ebene (`Normalize()`).
    
3. **Contains**: Prüft, ob ein `Vec3F<T>`-Punkt innerhalb aller sechs Clipping-Ebenen liegt. Dabei wird `MathConstants<T>.GeometryEpsilon` verwendet, um numerische Ungenauigkeiten an Ebenengrenzen zu tolerieren.
    
4. **Intersects**: Führt für ein `Aabb<T>` pro Ebene den "positive vertex"-Test über die private Hilfsmethode `IsInFrontOfOrIntersecting` aus. Der positive vertex Test verwendet ebenfalls `MathConstants<T>.GeometryEpsilon`. Dadurch werden AABB-Frustum Vergleiche stabil gegenüber kleinen Floating-Point-Abweichungen.
    
5. **IsInFrontOfOrIntersecting** (privat): Ermittelt je nach Vorzeichen der Ebenen-Normale den am weitesten in Normalenrichtung liegenden AABB-Eckpunkt und prüft dessen Abstand zur Ebene.
    
* **Was darf sie nicht tätigen?**: Nicht im Quellcode definiert.
    
* **Macht sie für eine andere Klasse Aufgaben oder für sich?**: Sie führt Culling-Berechnungen für sich selbst aus, basierend auf den ihr übergebenen Geometriedaten (`Vec3F<T>`, `Aabb<T>`).
    

### ❓ Welche Verantwortungen besitzt die Klasse?

* **Verantwortlich für**:
    
    * Repräsentation der sechs Frustum-Clipping-Ebenen.
        
    * Extraktion der Ebenen aus einer kombinierten View-Projection-Matrix.
        
    * Punkt-Enthaltenstest (`Contains`).
        
    * Konservativer AABB-Schnitttest gegen das Sichtvolumen (`Intersects`).
        
* **Ausdrücklich nicht verantwortlich für**:
    
    * Erzeugung der View- oder Projection-Matrix selbst – dies übernimmt `Mat4x4<T>`.
        
    * Exakte, nicht-konservative AABB-Schnittprüfung – laut Quellcode-Dokumentation kann `Intersects` False-Positives liefern.
        

### ❓ Welche IO-Daten (Input & Output) fließen durch?

* **Input**:
    
    * Sechs `Plane<T>`-Instanzen über den Konstruktor.
        
    * `Mat4x4<T> vp` über `FormViewProjection`.
        
    * `Vec3F<T> point` über `Contains`.
        
    * `Aabb<T> box` über `Intersects`.
        
    * `FrustumPlane` über den Indexer.
        
* **Output**:
    
    * `Plane<T>` (Indexer-Zugriff).
        
    * `Frustum<T>` (Rückgabe von `FormViewProjection`).
        
    * `bool` (`Contains`, `Intersects`, `Equals`, Vergleichsoperatoren).
        
    * `string` (`ToString`).
        
* **Datenfluss**: Die View-Projection-Matrix fließt in `FormViewProjection`, wird spaltenweise kombiniert und normalisiert zu sechs `Plane<T>`-Instanzen, aus denen eine `Frustum<T>`-Instanz entsteht. Ein zu testender Punkt oder eine AABB fließt in `Contains` bzw. `Intersects`, wird gegen jede der sechs Ebenen per Abstandsberechnung geprüft und liefert ein boolesches Gesamtergebnis.
    

---

## ⚠️ Verhalten

### ❓ Welches Thread-Verhalten besteht?

* **Not Thread-Safe**. Nicht explizit im Quellcode dokumentiert.
    

### ❓ Hat es besondere Performance Regeln?

* Alle Methoden sind mit `[MethodImpl(MethodImplOptions.AggressiveInlining)]` markiert.
    
* `Intersects` nutzt laut Quellcode-Dokumentation den "positive vertex"-Test: Pro Ebene wird nur der in Richtung der Ebenennormale am weitesten liegende AABB-Eckpunkt ausgewertet, anstatt alle acht Eckpunkte zu prüfen – ein explizit als hochoptimiert dokumentierter Culling-Durchgang.
    

### ❓ Gibt es bestimmte Vorraussetzungen?

* `T` muss `IFloatingPointIeee754<T>` und `IMinMaxValue<T>` implementieren.
      
* Die mathematischen Vergleichstoleranzen werden über `MathConstants<T>` bereitgestellt.
    
* `FormViewProjection` setzt eine kombinierte View-Projection-Matrix mit Row-Vector-Konvention (`v' = v · M`) sowie einen 0..1-Tiefenbereich (Vulkan-/Direct3D-Stil) voraus.
    

### ❓ Welche Garantien bzw. Invarianten gelten?

* **Garantie**: `Contains` liefert `true` ausschließlich dann, wenn der Punkt auf der positiven Seite aller sechs Ebenen liegt.
    
* **Garantie (konservativ)**: `Intersects` kann laut Quellcode-Dokumentation unter bestimmten Randkonfigurationen False-Positives liefern (meldet einen Schnitt, obwohl keiner vorliegt) – dies gilt für die Sichtbarkeitsverarbeitung als akzeptabel.
    
* **Garantie**: Der Indexer wirft eine `ArgumentOutOfRangeException` bei einem nicht abgedeckten `FrustumPlane`-Wert.
    
* **Garantie**: Alle geometrischen Grenzvergleiche verwenden eine zentrale Epsilon-Strategie über `MathConstants<T>.GeometryEpsilon`.
    
* **Garantie**: Änderungen an numerischen Toleranzen müssen nur zentral in `MathConstants<T>` erfolgen und beeinflussen alle abhängigen Geometriestrukturen konsistent.
    

---

## 🩷 Cycle

Nicht relevant.

---

## 🐍 Pipeline

### ❓ Wie ist von der Klasse ihre Verbindung zu anderen Daten in Form eines Diagramms?

* **Was beschreibt das Diagramm?**: Den Datenfluss von der kombinierten View-Projection-Matrix über die Ebenen-Extraktion bis zu den Culling-Testmethoden.
    

```mermaid
graph TD
    VP[Mat4x4 View-Projection Matrix]
        -->|Plane Extraction + Normalize| Planes[6x Plane<T>]
        
    MathConstants[MathConstants<T>.GeometryEpsilon]
        -->|Culling tolerance| Planes
        
    Planes --> Frustum[Frustum<T>]
    
    Frustum --> Contains[Contains `Vec3F<T>`]
    Frustum --> Intersects[Intersects `Aabb<T>`]
    
    Intersects --> PositiveVertex[Positive Vertex Test]
```

---

## 📂 Verweise

### ❓ Wie sieht die Verbindung der Klasse zu anderen Daten/Komponenten aus?

* **Interfaces**:
    
    * `IEquatable<Frustum<T>>`
        
* **Enums**:
    
    * `FrustumPlane` – Indexer-Schlüssel zur Auswahl einer der sechs Ebenen.
        
* **Structs**:
    
    * `Plane<T>` – Bestandteil der sechs Frustum–Felder.
        
    * `Vec3F<T>` – verwendet in `FormViewProjection` und `IsInFrontOfOrIntersecting`.
        
    * `Mat4x4<T>` – Eingabetyp der View-Projection-Matrix in `FormViewProjection`.
        
    * `Aabb<T>` – Eingabetyp des Schnitttests in `Intersects`.
        
    * `MathConstants<T>` - Liefert `GeometryEpsilon` für stabile räumliche Vergleiche.
        

---
