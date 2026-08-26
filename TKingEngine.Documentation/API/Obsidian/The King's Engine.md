---
Datum: 25.08.2026
Siehe auch:
  - "[[Engine Schichtensystem]]"
Tags:
  - Documentation
  - Engine
  - TKE
---

# Was ist die The King's Engine (TKE)

Die **The King's Engine (TKE)** ist eine modulare und abstrahierte Game Engine, die aus klar voneinander getrennten Engine-Schichten und Modulen besteht.

Sie etabliert eine eigene Engine-Schicht zwischen dem Spiel und den plattform- bzw. technologiespezifischen Implementierungen. Dadurch soll die Engine nicht von einzelnen Technologien abhängig sein, sondern diese innerhalb ihrer eigenen Architektur kontrolliert und übersetzt einsetzen können.

TKE definiert dabei selbst die Konzepte und Schnittstellen, mit denen ein Spiel arbeitet. Die darunterliegenden Backends und Technologien sind Implementierungen dieser Konzepte und nicht deren Grundlage.

Das grundlegende Verhältnis ist:

```text
Game
  ↓
TKingEngine
  ↓
Engine-Abstraktionen
  ↓
Backend / Plattform
  ↓
Wrapper / API
  ↓
Technologie
```

Beispielsweise kann ein Graphics-Backend Vulkan oder DirectX 12 verwenden, ohne dass diese Technologien die öffentliche Engine-Architektur bestimmen.

TKE soll dadurch eine eigene, kontrollierte Umgebung für die Entwicklung von Spielen bereitstellen.

# Philosophie der Engine

Die Philosophie von TKE basiert auf klaren Verantwortlichkeiten, modularer Erweiterbarkeit und der bewussten Trennung zwischen Engine-Konzepten und technologischen Implementierungen.

Die grundlegenden Prinzipien sind:

- **Klare Verantwortlichkeiten**  
    Jedes System und jedes Modul besitzt eine klar definierte Aufgabe.
    
- **Modulares Modell statt monolithischer Engine**  
    Funktionalität wird in eigenständige Module aufgeteilt, die unabhängig entwickelt und erweitert werden können.
    
- **Abstraktion statt Technologieabhängigkeit**  
    Die Engine definiert ihre eigenen Konzepte und abstrahiert die darunterliegenden Technologien.
    
- **Öffentliche API als stabile Grenze**  
    Die Public API stellt die kontrollierte Kommunikationsgrenze zwischen der Engine und ihren Benutzern dar.
    
- **Technologien dürfen die Engine nicht diktieren**  
    Eine verwendete Technologie darf die Architektur der Engine nicht bestimmen. Sie wird an die Architektur der Engine angepasst.
    
- **Die Engine definiert die Konzepte, nicht das Backend**  
    Ein Backend implementiert die Anforderungen der Engine und gibt nicht deren öffentliche Struktur vor.
    
- **Erweiterbarkeit**  
    Neue Module, Systeme und Backends sollen hinzugefügt werden können, ohne bestehende Teile der Engine unnötig verändern zu müssen.
    
- **Performance als architektonisches Ziel**  
    Performance wird bereits bei der Architektur berücksichtigt und nicht erst nach der Implementierung als Optimierungsproblem behandelt.
    

# Das Ziel

Das Ziel von TKE ist es, eine moderne, performante und explizite Entwicklungsumgebung bereitzustellen, die sich durch ihre modulare Architektur langfristig erweitern lässt.

Neue Systeme und Funktionen sollen als eigenständige Module integriert werden können, ohne dass dadurch die Verantwortlichkeiten anderer Systeme verschwimmen oder eine zunehmende Abhängigkeit innerhalb der Engine entsteht.

TKE verfolgt dabei bewusst nicht das Ziel, jede bestehende Plattform oder jede veraltete Technologie kompatibel zu halten.

Stattdessen soll die Engine moderne Technologien und aktuelle Sprach- und Plattformmöglichkeiten nutzen können, um eine technisch zeitgemäße Grundlage für zukünftige Spieleentwicklung zu schaffen.

Kompatibilität ist daher ein unterstützendes Ziel, aber kein übergeordnetes Architekturprinzip.

Die Engine soll nicht ihre Architektur an vorhandene Technologien anpassen müssen. Stattdessen baut sie eine eigene Umgebung auf und integriert externe Technologien kontrolliert über definierte Grenzen.

# Was TKE nicht sein soll

TKE soll keine Sammlung von direkten Wrappern für externe Technologien sein.

Insbesondere soll die Engine nicht lediglich:

```text
Vulkan → Wrapper → Game
DirectX → Wrapper → Game
Windowing Library → Game
```

bereitstellen.

Stattdessen soll die Engine eigene Konzepte definieren:

```text
Game
 ↓
TKE
 ↓
TKE-Konzept
 ↓
TKE-Implementierung
 ↓
Backend
 ↓
externe Technologie
```

Dadurch bleibt die Technologie austauschbar, während die Engine ihre eigene Identität und Architektur behält.

Ein Wechsel des Backends soll daher nicht automatisch einen Wechsel des Engine-Konzepts erfordern.

# Verantwortungsmodell

Die Architektur von TKE basiert auf einer klaren Trennung der Verantwortlichkeiten.

### Game

Das Spiel verwendet die öffentliche Engine-Schnittstelle und soll nicht wissen müssen, wie die darunterliegenden Systeme technisch implementiert sind.

### TKingEngine / Public API

Die Public API stellt die öffentlichen Konzepte der Engine bereit und definiert, wie andere Software mit TKE kommuniziert.

### Engine-Module

Module kapseln zusammengehörige Funktionalität und stellen eigenständige Engine-Systeme bereit.

Beispiele:

- Window Module
    
- Input Module
    
- Cursor Module
    
- Graphics Module
    
- zukünftige Audio-, Asset-, Physics-, World- oder weitere Module
    

### TKingEngine Internal

Der interne Bereich enthält Implementierungsdetails, die für die Funktionsweise der Engine notwendig sind, aber nicht Bestandteil der öffentlichen API sein sollen.

### Backend

Backends übersetzen die Anforderungen der Engine in konkrete plattform- oder technologiespezifische Implementierungen.

### Wrapper / externe Technologien

Wrapper und externe Bibliotheken stellen den technischen Zugriff auf Betriebssysteme, Grafik-APIs und andere Plattformtechnologien bereit.

Sie sind jedoch keine Grundlage für die öffentliche Architektur von TKE.

# Gesamtarchitektur

```mermaid
graph TD

G[Game] --> TKE[The King Engine - Public API]

TKE --> TKEM[The King Engine - Modules]

TKEM --> WM[Window Module]
TKEM --> IM[Input Module]
TKEM --> CM[Cursor Module]
TKEM --> GM[Graphics Module]

WM --> TKEI[The King Engine - Internal]
IM --> TKEI
CM --> TKEI
GM --> TKEI

TKEI --> TKEB[The King Engine - Backend]

TKEB --> TKEW[The King Engine - Wrapper / Translation]

TKEW --> SN[Silk.NET]
TKEW --> VK[Vulkan]
TKEW --> DX[DirectX 12]

```

Die Richtung der Abhängigkeiten ist dabei bewusst gewählt:

**Höhere Schichten definieren die Anforderungen, niedrigere Schichten erfüllen diese Anforderungen.**

Eine darunterliegende Technologie soll daher nicht bestimmen, wie eine darüberliegende Engine-Schicht aufgebaut sein muss.

# Erweiterbarkeit

TKE wird so entwickelt, dass neue Funktionalität primär durch neue oder erweiterte Module integriert werden kann.

Ein neues System soll möglichst:

1. eine klar definierte Verantwortung besitzen,
    
2. seine Abhängigkeiten explizit definieren,
    
3. über definierte Schnittstellen mit anderen Systemen kommunizieren,
    
4. interne Implementierungsdetails kapseln,
    
5. die bestehende Architektur nicht unnötig verändern.
    

Die Erweiterung der Engine soll dadurch nicht zwangsläufig zu einer Erweiterung der Abhängigkeiten aller bereits bestehenden Systeme führen.

Ein Modul soll nicht deshalb auf ein anderes Modul zugreifen können, weil es technisch möglich ist. Eine Abhängigkeit muss durch die tatsächliche Verantwortung des Systems begründet sein.

# Entwicklung der Engine

TKE wird nicht als vollständig abgeschlossene Engine entworfen, sondern als langfristig erweiterbare Grundlage.

Die Architektur soll deshalb nicht nur die heutigen Anforderungen erfüllen, sondern zukünftige Systeme und Technologien aufnehmen können.

Dabei gilt:

> **Die Engine soll sich weiterentwickeln können, ohne ihre grundlegenden Prinzipien aufgeben zu müssen.**

Die konkrete Implementierung darf sich verändern. Module dürfen ersetzt werden. Backends dürfen hinzukommen oder verschwinden.

Die grundlegende Philosophie und die Verantwortungsgrenzen der Engine sollen dabei jedoch stabil bleiben.

# Langfristige Vision

TKE soll eine unabhängige und moderne Grundlage für die Entwicklung eigener Spiele darstellen.

Die Engine soll nicht nur die technische Umsetzung eines einzelnen Spiels ermöglichen, sondern eine Umgebung schaffen, in der unterschiedliche Spiele und zukünftige Projekte auf derselben technologischen Grundlage entwickelt werden können.

Damit ist TKE nicht ausschließlich ein Bestandteil von **Create your Adventure**, sondern eine eigenständige Engine, deren Entwicklung durch Projekte wie CyA vorangetrieben und praktisch validiert wird.

**Create your Adventure ist ein Ziel der Engine – TKingEngine ist die Grundlage, die darüber hinaus bestehen soll.**