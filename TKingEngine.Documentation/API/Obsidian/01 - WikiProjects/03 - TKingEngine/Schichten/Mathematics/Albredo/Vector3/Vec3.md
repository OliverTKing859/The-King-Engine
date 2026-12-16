---
Datum: 06.08.2026
Siehe auch:
  - "[[Vec2]]"
  - "[[Vec2F]]"
  - "[[Vec2I]]"
  - "[[Vec3F]]"
  - "[[Vec3I]]"
  - "[[Vec4]]"
  - "[[Vec4F]]"
  - "[[Vec4I]]"
  - "[[Mat4x4]]"
  - "[[Quat]]"
tags:
  - Documentation
  - Mathematics
  - Albredo
  - Vector3
---

# 🧮 Vec3

Die Struktur `Vec3` bildet ein sequenzielles 3D-Vektor-Layout mit 32-Bit-Fließkommakomponenten für den nativen GPU-Buffer-Transport.

## 🏗️ Architektur

### ❓ Wo befindet sich diese Klasse?

- **Engine Layer**: `Mathematics`
    
- **Namespace**:
    
    - **Schnittstelle**: Nicht relevant.
        
    - **Implementierung**: `TKingEngine.Mathematics.Albredo.Vector3`
        

### ❓ Warum existiert diese Klasse?

Die Klasse existiert als sequenzielle Datenstruktur (`x, y, z`), um ein natives, GPU-kompatibles Speicherlayout für den Transport von Vertex-Attributen bereitzustellen. Sie ist explizit als Interop-Datenstruktur für native Grafik-APIs gedacht, nicht für CPU-seitige Gameplay-Berechnungen.

### ❓ Welche Beziehungen hat die Klasse zu anderen Klassen?

- **Verträge / Schnittstellen**: Nicht relevant. Die Struktur implementiert kein Interface.
    

- **Klasseneigenschaften**:
    
    - `[StructLayout(LayoutKind.Sequential)]` – garantiert ein zusammenhängendes, sequenzielles Speicherlayout.
        

- **Verwandte Typen**: `Vec3<T>` – das generische Gegenstück für CPU-seitige Vektor-Algebra (laut Quellcode-Dokumentation referenziert).
    

#### **Schnittstellen-Dokumentationen**

Nicht relevant.

### ❓ Warum wurde diese Architektur entschieden?

- **Warum wurde diese umgesetzt?**: Um eine kontinuierliche Byte-Anordnung (`x, y, z`) zu garantieren, die exakt mit gängigen 32-Bit-Fließkomma-GPU-Vertex-Formaten übereinstimmt.
    

- **Hätte es Alternativen gegeben?**: Nicht im Quellcode dokumentiert.
    

### ❓ Fehlerverhalten?

- Nicht im Quellcode ersichtlich. Die Struktur enthält ausschließlich Feldzuweisungen und keine Methoden, die Exceptions werfen.
    

---

## ⚙️ Funktionsmechanismus

### ❓ Wie funktioniert die Klasse?

- **Welche Aufgabe hat diese Klasse?**: Sie hält die Komponenten `X`, `Y` und `Z` als öffentliche `float`-Felder in sequenzieller Speicheranordnung und stellt einen Konstruktor sowie die statischen Instanzen `Zero` und `One` bereit.
    
- **Was passiert, wenn sie die Aufgabe nicht tätigt?**: Nicht im Quellcode ersichtlich.
    

### ❓ Welche Prozesse führt sie aus?

- **Was ist ihre Aufgabe?**: Bereitstellung und Initialisierung von 3D-Koordinatenwerten für den GPU-Datentransport.
    
- **Was darf sie nicht tätigen?**: Nicht im Quellcode definiert.
    
- **Macht sie für eine andere Klasse Aufgaben oder für sich?**: Sie stellt reine Datenhaltung für sich selbst dar; algebraische Operationen werden nicht von ihr ausgeführt.
    

### ❓ Welche Verantwortungen besitzt die Klasse?

- **Verantwortlich für**:
    
    - Bereitstellung eines GPU-kompatiblen, sequenziellen Speicherlayouts für 3D-Koordinaten.
        
    - Initialisierung von `X`-, `Y`- und `Z`-Komponentenwerten.
        

- **Ausdrücklich nicht verantwortlich für**:
    
    - Algebraische Vektoroperationen (Addition, Skalierung, Kreuzprodukt usw.) – dafür ist `Vec3F<T>` & `Vec3I<T>` zuständig.
        

### ❓ Welche IO-Daten (Input & Output) fließen durch?

- **Input**: `float x`, `float y`, `float z` über den Konstruktor.
    
- **Output**: `X`, `Y`, `Z` (öffentliche Felder), sowie eine formatierte Zeichenkette über `ToString()`.
    
- **Datenfluss**: Die übergebenen Fließkommawerte werden direkt und unverändert in die Felder `X`, `Y` und `Z` geschrieben.
    

---

## ⚠️ Verhalten

### ❓ Welches Thread-Verhalten besteht?

* **Not Thread-Safe**. Nicht explizit im Quellcode dokumentiert.
    

### ❓ Hat es besondere Performance Regeln?

- `[StructLayout(LayoutKind.Sequential)]` garantiert ein zusammenhängendes Speicherlayout, das für die direkte Übergabe an native GPU-Buffer optimiert ist.
    

### ❓ Gibt es bestimmte Vorraussetzungen?

- Nicht im Quellcode definiert.
    

### ❓ Welche Garantien bzw. Invarianten gelten?

- **Garantie**: Sequenzielles Speicherlayout der Komponenten in der Reihenfolge `x, y, z`, entsprechend gängiger 32-Bit-Fließkomma-GPU-Vertex-Formate.
    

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
    
    - `Vec3F<T>` & `Vec3I<T>` – generisches CPU-seitiges Gegenstück (im Quellcode per `<seealso>` referenziert).
        

---
