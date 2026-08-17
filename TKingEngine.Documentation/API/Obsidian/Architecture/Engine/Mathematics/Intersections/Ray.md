---
Datum: 27.07.2026
Aktualisiert: 06.08.2026
Siehe auch: 
  - "[[Vec3F]]"
  - "[[Aabb]]"
  - "[[Plane]]"
  - "[[Frustum]]"
tags:
  - Documentation
  - Mathematics
  - Intersections
---

# ➖ Ray

Die `readonly struct Ray<T>` repräsentiert einen unendlichen 3D-Strahl im dreidimensionalen Raum, definiert durch einen Ursprungspunkt (`Origin`) und einen normalisierten Richtungsvektor (`Direction`). Sie wird für Mouse-Picking im Screen Space, Line-of-Sight-Prüfungen, Physik-Raycasts, volumetrische Schnittmengen und den Aufbau von Kamera-Frustums eingesetzt.

## 🏗️ Architektur

### ❓ Wo befindet sich diese Klasse?

* **Engine Layer**: `Mathematics`
    
* **Namespace**:
    
    * **Schnittstelle**: `IEquatable<Ray<T>>`
        
    * **Implementierung**: `TKingEngine.Mathematics.Intersections.Ray<T>`
        

### ❓ Warum existiert diese Klasse?

Die Klasse existiert, um eine mathematische Abstraktion eines unendlichen 3D-Strahls bereitzustellen. Sie dient als Grundlage für räumliche Berechnungen wie Strahl-Ebenen- und Strahl-Kugel-Schnittmengenprüfungen sowie zur Punktberechnung entlang einer Trajektorie.

### ❓ Welche Beziehungen hat die Klasse zu anderen Klassen?

* **Verträge / Schnittstellen**:
    
    * `IEquatable<Ray<T>>` – *Schnittstelle zur Auswertung struktureller Gleichheit zweier Strahl-Instanzen.*
        
    * `MathConstants<T>` – *stellt zentrale numerische Toleranzwerte für Normalisierung und Schnittberechnungen bereit.*
        
* **Klasseneigenschaften**:
    
    * `readonly struct` (Unveränderliche Werttyp-Struktur).
        
* **Kopplungen / Bezogene Typen**:
    
    * `Vec3F<T>` – *Wird zur Repräsentation von Origin und Direction verwendet.*
        
    * `Plane<T>` – *Zielstruktur für Schnittmengenberechnungen über die Methode Intersects.*
        
    * `Aabb<T>` – *In der Dokumentation referenzierte Zielstruktur für volumetrische Intersektionen.*
        
    * `Frustum<T>` – *In der Dokumentation referenzierte Zielstruktur für volumetrische Intersektionen.*
        

### ❓ Warum wurde diese Architektur entschieden?

* **Zentrale numerische Stabilität**:
    
    * Die Struktur verwendet `MathConstants<T>` anstelle von lokalen Konstanten.
        
    * Dadurch werden Normalisierungs- und Intersection-Berechnungen konsistent über das gesamte Mathematiksystem behandelt.
        
* **Ungültige Richtungsvektoren werden früh erkannt**:
    
    * Der Konstruktor prüft vor der Normalisierung, ob die quadrierte Länge des Richtungsvektors unterhalb von `NormalizationEpsilonSquared` liegt.
        
    * Ein Null- oder nahezu Null-Vektor erzeugt keine ungültige Richtung, sondern löst kontrolliert eine Exception aus.
        

### ❓ Fehlerverhalten?

Der Konstruktor besitzt eine explizite Validierung des Richtungsvektors. Ein Nullvektor oder nahezu ungültiger Richtungsvektor erzeugt eine `ArgumentException`.

Negative Kugelradien werden bei `IntersectsSphere` nicht als Exception behandelt, sondern liefern kontrolliert `false` zurück.

## ⚙️ Funktionsmechanismus

### ❓ Wie funktioniert die Klasse?

`Ray<T>` hält zwei `Vec3F<T>`-Felder: `Origin` und `Direction`. Bei der Erstellung wird die eingegebene Richtung automatisch normalisiert. Die Methode `GetPoint(distance)` berechnet Koordinaten über die Formel $Origin + Direction \times Distance$. `Intersects(plane, out distance)` leitet die Anfrage direkt an `plane.Raycast(...)` weiter. `IntersectsSphere(...)` berechnet die Schnittmenge mit einer Kugel mathematisch über Vektorprojektion, Abstandsberechnungen und Sehnenlängen.

### ❓ Welche Prozesse führt sie aus?

1. **Konstruktor (`Ray`)**: Speichert den Ursprung und überprüft zunächst die quadrierte Länge des Richtungsvektors. Liegt diese unterhalb von `MathConstants<T>.NormalizationEpsilonSquared>`, wird eine `ArgumentException` ausgelöst. Anschließend wird der gültige Richtungsvektor normalisiert gespeichert.
    
    1. Origin wird unverändert gespeichert.
        
    2. Die quadratische Länge des Richtungsvektors wird berechnet.
        
    3. Prüfung gegen Normalisierungstoleranz. 
        
    4. Bei ungültiger Richtung Exception.
        
    5. Gültige Richtung wird normalisiert gespeichert.
        
2. **Punktberechnung (`GetPoint`)**: Berechnet einen Vektorpunkt im 3D-Raum basierend auf einer Skalardistanz entlang des Strahls.
    
3. **Ebenen-Schnittpunkt (`Intersects`)**: Leitet Ursprung und Richtung an `Plane<T>.Raycast` weiter und gibt das Ergebnis sowie die Distanz zurück.
    
4. **Kugel-Schnittpunkt (`IntersectsSphere`)**: Berechnet geometrisch den Eintritts- bzw. Nahepunkt zu einer Kugel über Projektion und Quadratwurzelberechnung. Eine Kugel, deren kompletter Schnittbereich hinter dem Ursprung liegt (`tExit < -IntersectionEpsilon`), wird korrekt als nicht getroffen behandelt.
    
5. **Gleichheitsprüfungen (`Equals`, `operator==`, `operator!=`, `GetHashCode`, `ToString`)**: Führt Vergleiche und Hash-Generierungen auf Basis von `Origin` und `Direction` aus.
    
* **Was darf sie nicht tätigen?**: Die Struktur ist immutable und darf ihren internen Zustand nach der Erzeugung nicht verändern.
    
* **Macht sie für eine andere Klasse Aufgaben oder für sich?**: Sie führt eigene mathematische Operationen aus und fungiert als Datenweiterleiter an `Plane<T>`.
    

### ❓ Welche Verantwortungen besitzt die Klasse?

* **Verantwortlich für**:
    
    * Die Verwaltung des Ursprungs und des normalisierten Richtungsvektors.
        
    * Die Berechnung von Punkten entlang des Strahls.
        
    * Die Durchführung von Strahl-Kugel- sowie Strahl-Ebenen-Schnittmengenprüfungen.
        
    * Die Auswertung komponentenweiser Gleichheit.
        
* **Ausdrücklich nicht verantwortlich für**:
    
    * Die direkte Implementierung der Schnittmengenlogik von `Aabb<T>` oder `Frustum<T>`.
        

### ❓ Welche IO-Daten (Input & Output) fließen durch?

* **Input**:
    
    * `Vec3F<T> origin`, `Vec3F<T> direction` im Konstruktor.
        
    * `T distance` in `GetPoint`.
        
    * `Plane<T> plane` in `Intersects`.
        
    * `Vec3F<T> center`, `T radius` in `IntersectsSphere`.
        
* **Output**:
    
    * `Vec3F<T>` bei `GetPoint`.
        
    * `bool` sowie `out T distance` bei `Intersects` und `IntersectsSphere`.
        
    * `int` bei `GetHashCode`.
        
    * `string` bei `ToString`.
        
* **Datenfluss**: Parameter gelangen über Methodenaufrufe in die mathematischen Formeln und erzeugen berechnete Richtungs-, Koordinaten- oder Boolschergebnisse.
    

## ⚠️ Verhalten

### ❓ Welches Thread-Verhalten besteht?

* **Not Thread-Safe**. Nicht explizit im Quellcode dokumentiert.
    

### ❓ Hat es besondere Performance Regeln?

* Alle Methoden und Operatoren sind mit `[MethodImpl(MethodImplOptions.AggressiveInlining)]` deklariert, um Methodenaufruf-Overhead zu minimieren.
    

### ❓ Gibt es bestimmte Vorraussetzungen?

* Der Typ-Parameter `T` muss die Bedingung `where T : IFloatingPointIeee754<T>` erfüllen.
    
* Zusätzlich zu `IFloatingPointIeee754<T>` müssen für stabile Berechnungen gültige `MathConstants<T>` verfügbar sein.
    
* Richtungsvektoren dürfen nicht den Grenzwert `NormalizationEpsilonSquared` unterschreiten.
    

### ❓ Welche Garantien bzw. Invarianten gelten?

* **Garantie:** Ein Ray mit ungültiger Richtung kann nicht erzeugt werden.
    
* **Garantie:** `Direction` ist nach erfolgreicher Konstruktion immer ein normalisierter Vektor.
    
* **Garantie**: Unveränderbarkeit der Instanzfelder `Origin` und `Direction`.
    

## 🩷 Cycle

Nicht relevant. `Ray<T>` ist eine mathematische Datenstruktur und nimmt nicht an Orchestrator- oder Lifecycle-Phasen teil.

## 🐍 Pipeline

### ❓ Wie ist von der Klasse ihre Verbindung zu anderen Daten in Form eines Diagramms?

Ray Construction (Origin + Direction) ➔ Direction Normalization ➔ Point / Intersection Processing (GetPoint / Intersects)

## 📂 Verweise

### ❓ Wie sieht die Verbindung der Klasse zu anderen Daten/Komponenten aus?

Code-Snippet

```mermaid
graph TD
    Ray .-> IEquatable
    Ray .-> IFloatingPointIeee754
    Ray --> Vec3F
    Ray --> Plane
    Ray --> MathConstants
    Ray --> SphereIntersection
    
    MathConstants --> NormalizationEpsilonSquared
    MathConstants --> IntersectionEpsilon
```

* **Interfaces**:
    
    * `IEquatable<Ray<T>>`
        
    * `IFloatingPointIeee754<T>`
        
* **Typen**:
    
    * `Vec3F<T>`
        
    * `Plane<T>`
        
    * `Aabb<T>`
        
    * `Frustum<T>`
        
* **`MathConstants<T>`**
    
    * NormalizationEpsilonSquared
        
    * IntersectionEpsilon
        

---
