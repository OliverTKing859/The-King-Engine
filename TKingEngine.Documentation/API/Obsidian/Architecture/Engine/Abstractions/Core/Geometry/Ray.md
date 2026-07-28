---
Datum: 27.07.2026
tags:
  - Documentation
  - Abstraction
  - Geometry
---

# ➖ Ray

Die `readonly struct Ray<T>` repräsentiert einen unendlichen 3D-Strahl im dreidimensionalen Raum, definiert durch einen Ursprungspunkt (`Origin`) und einen normalisierten Richtungsvektor (`Direction`). Sie wird für Mouse-Picking im Screen Space, Line-of-Sight-Prüfungen, Physik-Raycasts, volumetrische Schnittmengen und den Aufbau von Kamera-Frustums eingesetzt.

## 🏗️ Architektur

### ❓ Wo befindet sich diese Klasse?

- **Engine Layer**: `Abstractions.Core.Geometry`
    
- **Namespace**:
    
    - **Schnittstelle**: `IEquatable<Ray<T>>`
        
    - **Implementierung**: `TKingEngine.Abstractions.Core.Geometry.Ray<T>`
        

### ❓ Warum existiert diese Klasse?

Die Klasse existiert, um eine mathematische Abstraktion eines unendlichen 3D-Strahls bereitzustellen. Sie dient als Grundlage für räumliche Berechnungen wie Strahl-Ebenen- und Strahl-Kugel-Schnittmengenprüfungen sowie zur Punktberechnung entlang einer Trajektorie.

### ❓ Welche Beziehungen hat die Klasse zu anderen Klassen?

- **Verträge / Schnittstellen**:
    
    - `IEquatable<Ray<T>>` – _Schnittstelle zur Auswertung struktureller Gleichheit zweier Strahl-Instanzen._
        
    - `IFloatingPointIeee754<T>` – _Generic Math Interface zur Einschränkung des generischen Datentyps T auf IEEE 754 Fließkommazahlen._
        
- **Klasseneigenschaften**:
    
    - `readonly struct` (Unveränderliche Werttyp-Struktur).
        
- **Kopplungen / Bezogene Typen**:
    
    - `Vec3D<T>` – _Wird zur Repräsentation von Origin und Direction verwendet._
        
    - `Plane<T>` – _Zielstruktur für Schnittmengenberechnungen über die Methode Intersects._
        
    - `Aabb<T>` – _In der Dokumentation referenzierte Zielstruktur für volumetrische Intersektionen._
        
    - `Frustum<T>` – _In der Dokumentation referenzierte Zielstruktur für volumetrische Intersektionen._
        

### ❓ Warum wurde diese Architektur entschieden?

- **Gründe für das Design**:
    
    - **Vorhersehbare Normalisierung**: Der Richtungsvektor wird direkt im Konstruktor mittels `Normalize()` normalisiert. Dadurch wird sichergestellt, dass berechnete Distanzwerte direkt metrischen Weltraum-Längen entsprechen und `GetPoint` vorhersagbar arbeitet.
        
    - **Delegierung dynamischer Volumina**: Schnittmengenprüfungen gegen dynamische Volumina (wie `Aabb<T>` oder `Frustum<T>`) werden auf den jeweiligen Zielstrukturen implementiert.
        
    - **Immutabilität**: Als `readonly struct` ist die Instanz nebenwirkungsfrei und speichereffizient.
        

### ❓ Fehlerverhalten?

Im Quellcode sind keine expliziten `try-catch`-Blöcke oder Fehlerbehandlungen enthalten. Ausnahmen oder mathematische Ungültigkeiten (z. B. bei der Weiterleitung an Unter-Methoden) werden an den Aufrufer weitergegeben.

## ⚙️ Funktionsmechanismus

### ❓ Wie funktioniert die Klasse?

`Ray<T>` hält zwei `Vec3D<T>`-Felder: `Origin` und `Direction`. Bei der Erstellung wird die eingegebene Richtung automatisch normalisiert. Die Methode `GetPoint(distance)` berechnet Koordinaten über die Formel $Origin + Direction \times Distance$. `Intersects(plane, out distance)` leitet die Anfrage direkt an `plane.Raycast(...)` weiter. `IntersectsSphere(...)` berechnet die Schnittmenge mit einer Kugel mathematisch über Vektorprojektion, Abstandsberechnungen und Sehnenlängen.

### ❓ Welche Prozesse führt sie aus?

1. **Konstruktor (`Ray`)**: Speichert den Ursprung und normalisiert die übergebene Richtung via `direction.Normalize()`.
    
2. **Punktberechnung (`GetPoint`)**: Berechnet einen Vektorpunkt im 3D-Raum basierend auf einer Skalardistanz entlang des Strahls.
    
3. **Ebenen-Schnittpunkt (`Intersects`)**: Leitet Ursprung und Richtung an `Plane<T>.Raycast` weiter und gibt das Ergebnis sowie die Distanz zurück.
    
4. **Kugel-Schnittpunkt (`IntersectsSphere`)**: Berechnet geometrisch den Eintritts- bzw. Nahepunkt zu einer Kugel über Projektion und Quadratwurzelberechnung.
    
5. **Gleichheitsprüfungen (`Equals`, `operator==`, `operator!=`, `GetHashCode`, `ToString`)**: Führt Vergleiche und Hash-Generierungen auf Basis von `Origin` und `Direction` aus.
    

- **Was darf sie nicht tätigen?**: Die Struktur ist immutable und darf ihren internen Zustand nach der Erzeugung nicht verändern.
    
- **Macht sie für eine andere Klasse Aufgaben oder für sich?**: Sie führt eigene mathematische Operationen aus und fungiert als Datenweiterleiter an `Plane<T>`.
    

### ❓ Welche Verantwortungen besitzt die Klasse?

- **Verantwortlich für**:
    
    - Die Verwaltung des Ursprungs und des normalisierten Richtungsvektors.
        
    - Die Berechnung von Punkten entlang des Strahls.
        
    - Die Durchführung von Strahl-Kugel- sowie Strahl-Ebenen-Schnittmengenprüfungen.
        
    - Die Auswertung komponentenweiser Gleichheit.
        
- **Ausdrücklich nicht verantwortlich für**:
    
    - Die direkte Implementierung der Schnittmengenlogik von `Aabb<T>` oder `Frustum<T>`.
        

### ❓ Welche IO-Daten (Input & Output) fließen durch?

- **Input**:
    
    - `Vec3D<T> origin`, `Vec3D<T> direction` im Konstruktor.
        
    - `T distance` in `GetPoint`.
        
    - `Plane<T> plane` in `Intersects`.
        
    - `Vec3D<T> center`, `T radius` in `IntersectsSphere`.
        
- **Output**:
    
    - `Vec3D<T>` bei `GetPoint`.
        
    - `bool` sowie `out T distance` bei `Intersects` und `IntersectsSphere`.
        
    - `int` bei `GetHashCode`.
        
    - `string` bei `ToString`.
        
- **Datenfluss**: Parameter gelangen über Methodenaufrufe in die mathematischen Formeln und erzeugen berechnete Richtungs-, Koordinaten- oder Boolschergebnisse.
    

## ⚠️ Verhalten

### ❓ Ist es Multi-Thread Safe oder Main-Thread ONLY?

- **Multi-Thread Safe**. Da es sich um ein `readonly struct` handelt, ist die Struktur vollkommen unveränderlich (immutable) und kann ohne Thread-Synchronisierung auf mehreren Threads gleichzeitig gelesen werden.
    

### ❓ Hat es besondere Performance Regeln?

- Alle Methoden und Operatoren sind mit `[MethodImpl(MethodImplOptions.AggressiveInlining)]` deklariert, um Methodenaufruf-Overhead zu minimieren.
    

### ❓ Gibt es bestimmte Vorraussetzungen?

- Der Typ-Parameter `T` muss die Bedingung `where T : IFloatingPointIeee754<T>` erfüllen.
    

### ❓ Welche Garantien bzw. Invarianten gelten?

- **Garantie**: `Direction` ist nach der Konstruktion immer ein normalisierter Vektor.
    
- **Garantie**: Unveränderbarkeit der Instanzfelder `Origin` und `Direction`.
    

## 🩷 Cycle

Nicht relevant. `Ray<T>` ist eine mathematische Datenstruktur und nimmt nicht an Orchestrator- oder Lifecycle-Phasen teil.

## 🐍 Pipeline

### ❓ Wie ist von der Klasse ihre Verbindung zu anderen Daten in Form eines Diagramms?

Ray Construction (Origin + Direction) ➔ Direction Normalization ➔ Point / Intersection Processing (GetPoint / Intersects)

## 📂 Verweise

### ❓ Wie sieht die Verbindung der Klasse zu anderen Daten/Komponenten aus?

Code-Snippet

```
graph TD
    Ray .-> IEquatable
    Ray .-> IFloatingPointIeee754
    Ray --> Vec3D
    Ray --> Plane
```

- **Interfaces**:
    
    - `IEquatable<Ray<T>>`
        
    - `IFloatingPointIeee754<T>`
        
- **Typen**:
    
    - `Vec3D<T>`
        
    - `Plane<T>`
        
    - `Aabb<T>`
        
    - `Frustum<T>`