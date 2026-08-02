---
Datum: 02.08.2026
Siehe auch:
tags:
  - Engine
  - Architecture
  - Interior
  - Layer
---
# Layers



---

## 🧱 TKE.Abstraction (veraltet)

> Status: ✅ Stabil aber veraltetes Konzept

Der #Abstraction enthält ausschließlich Verträge, Strukturen, Settings - **keine Logik**, **keine Abhängigkeiten**, **keine konkreten Klassen**.

 Aktuell beinhaltet es folgende Funktionen:

* `Interfaces`
    
* `Structs`
    
* `Enums`
      

Die *Abstraktionsschicht* beantwortet folgende Frage: "*Was sollte das überhaupt beinhalten*".

Es gibt sozusagen vor welche **Konzepte die Engine** überhaupt beinhaltet.

Aktuell kennt und soll auch **keine Abhängigkeiten** kennen.

> **Abstractionen** dürfen von keiner anderen Engine-Schicht wissen. Sie ist die Basis, auf der alle anderen aufbauen.

---

## 🎮 TKE.API (Architecture 4.0)

> Status: 🔮 Zukunft

Der #API Engine-Layer ist der öffentliche Zugang zu den gesamten Features der **Module**, der Engine.

Ab hier beginnt die Bindung zwischen Engine und Game selbst. 

Aktuell beinhaltet es folgende Funktionen:

* Nichts, es ist nur eine Idee zur Ordnung der alten #Abstraction Layer.
  
Die **API**-Schicht beantwortet folgende Frage: "*Wo bekomme ich die Nutzung-Features der Engine*".

Es ist der Schlüssel für die Nutzung der **Module** in der Engine selbst, um die Nutzung der Engine überhaupt zu ermöglichen.

Aktuell kennt die Engine keine Abhängigkeiten.

> **API**-Schicht beinhaltet **keine Klassen**, nur Interfaces, um die Neutralität zwischen **Engine** und **Game** zu ermöglichen. Das die Engine **nicht wissen** muss was das Game macht sondern es nur befolgt.

---

## 🖼️ TKE.Assets

> Status: 🔮 Zukunft

Der #Assets Layer ist die Konstrolle der Engine, wie das Verhalten der Engine-Ressourcen verwaltet wird.

Es beeinflusst den Pfad der Assets, Asset-Cache und Asset-Pipeline.

Es Lädt die Assets von:

* **Texture**
    
* **Models** (Mesh-Dateien)
    
* **Shader**
      
* **JSON** (oder ähnliche Formate)
    

Die **Assets** beantworten folgende Frage: "*Woher kommen die Ressourcen der Anwendung*".

Es ist für die **Engine** das **Aussehen**.

Aktuell hat es keine Abhängigkeiten, da es noch nicht integriert worden ist.

> **Assets** beinhalten von dem **Game** oder der **Engine** das am meisten **Festspeicher** lastigste Element. Aber ist auch gleichzeitig einer der **Wichtigsten** Elemente eines **Programmes**.

---

## 📜 TKE.Composition

> Status: ✅ Stabil

Der #Composition ist ein **Engine-Layer** das der **Engine Komponenten** erlaubt. Es beinhaltet **Klassen** als auch **Verträge** in **gemeinsamer Nutzung**. 

Hier wird definiert, was verschiedene Layer zwischen dem [[EngineLayers#TKE.Root|TKE.Root]] und den **Engine Layern** in Verbindung zueinander brauchen.

Aktuell beinhaltet es folgende Funktionen:

* #Module - *Das Module selbst als Komponente.*
    
* #Runtime - *Für die Module*
    
* #Service - *Für die Module für die Resolver, mehrerer Wrapper Arten.*
    

Der **Composition** beantwortet diese Frage: "*Wie bringe ich verschiedene Komponenten der Engine zusammen?*"

Es ist der Engine Komponenten-Center, um verschiedene Funktionen und Features in eine geordnete, saubere und Konsistente Bindung zu den Layer der Engine zu schaffen.

Aktuell kennt die Engine folgende Abhängigkeiten:

* #Abstraction (ab Arch. 4.0, #Internal)
    

> Composition beinhaltet keine Runtime bzw. Lifecycle an sich, permanente DI Container, Game-Logic, sondern es ist eine sogenannte Vermittlungsschicht. 

---

## ⚙️ TKE.Core

> Status: ✅ Stabil

Der #Core ist das Herz der #Engine. 

Aktuell beinhaltet es folgende Funktionen:

* #Time
    
* #Lifecycle
    
* #FrameCycle
    
* #Loop
    
* #Orchestrator *(für die Modules)*
    
* #Event - *Bus*
    

Der **Core** beantwortet diese Frage: "*Wie läuft die Engine eigentlich?*".

Es ist sozusagen der #Cycle der **Engine** selbst.

Aktuell kennt die Engine folgende Abhängigkeiten:

* #Abstraction (ab Arch. 4.0, #Internal)
    
* #Composition 
      

> **Core** ist damit das **Hirn der Engine** - es treibt die Cycles der Engine an verschiedener Benutzungen.

---

## TKE.Graphics (Architecture 5.0)

> Status: 🔮 Zukunft

Der Layer #Graphics ist das **Herzstück**, um überhaupt etwas **darzustellen**. Hier werden die **GPU-APIs** zu **Engine-Graphics-API** umgebaut. 

Aktuell beinhaltet es **gar nichts**.

Der **Graphics-Layer** beantwortet diese Frage: "*Was stelle ich da?*"

Es bindet die **GPU** mit der **Engine**, um zu versuchen eine **Performante** und zu **gleich vereinfachte** und **modulares Render System** zu **ermöglichen**.

Aktuell kennt es **keine Abhängigkeiten**

> **Graphics** ist von der Engine die **Renderer** - es beeinflusst die Darstellung des Programmes.

---

## TKE.Internal (Architecture 4.0)

> Status: 🔮 Zukunft

Der #Internal Layer ist die **geschlossene Schnittstelle** innerhalb der Engine ohne das es je ein anderes Game oder Anwender sehen kann. Im Vergleich zu [[EngineLayers#🎮 TKE.API (Architecture 4.0)|TKE.API]] die für die** Öffentlichkeit zuständig** ist. Ist **Internal** für die untergeordnete **Schnittstelle der Engine verantwortlich**.

Aktuell beinhaltet es gar nichts

Der **Internal** beantwortet diese Frage: "*Wo sind die Engine relevanten Schnittstellen?*"

Der **Internal** sorgt für die **geschlossene API** der Engine, die ein Modder oder ein Game-Designer **nicht nutzen** soll für seine Anwendung.

Aktuell kennt es **keine Abhängigkeiten** und es *soll* auch keine kennen.

> Internal ist für die Engine die eigentliche Schnittstelle um einige Bindungen zu erschaffen.

---

## TKE.Infrastructure

Der #Infrastructure Layer ist der **Übersetzer der Wrapper** zur **Engine**. Die **Infrastruktur** beinhaltet einen **Resolver System**, der an die #Service **verbunden** ist. Damit es möglich ist mit **Config und Settings**, die **API-Unabhängigkeit** zu **gewährleisten** und **Einstellungen** zu den **Engine Settings** zu beeinflussen.

Aktuell **beinhaltet** es folgendes:

* #SilkNet - für #Input
      
* #SilkNet - für #Window
    
* #SilkNet - für #Cursor
    
* #SilkNet - für #Graphics (Vulkan)
    

Die **Infrastruktur** beantwortet folgende Frage: "*Wie bekommt die Engine, ihre Inputs?*"

Die **Schicht** kennt nur die **Außenwelt** und ist die **Wall für die Engine**.

Aktuell kennt es folgende Abhängigkeiten:

* **Wrapper**
      
    * #SilkNet
          
    * `StbImageSharp`
          
* Engine
      
    * #Abstraction
          

> Die Infrastruktur ist die Übersetzungsschicht der Engine zu Wrappern.

---

## TKE.Mathematics

> Status: ✅ Stabil

Die #Mathematics ist die **mathematische unabhängige Umrechnung** für viele **Anwendungen** der **Engine und Game** selbst.

Aktuell beinhaltet es folgendes:

* **Mathematics**
      
    * [[Vec2D]] (Vector2)
          
    * [[Vec3D]] (Vector3)
          
    * [[Vec4D]] (Vector4)
          
    * [[Quat]] (Quaternion)
          
    * [[Mat4x4]] (Matrix4x4)
          
* **Geometry**
      
    * [[Plane]]
          
    * [[Frustum]]
          
    * [[Aabb]]
          
* **Intersections**
      
    * [[Ray]] (`Raycast`)
          

Die **Mathematik** beantwortet folgende Frage: "*Welche Umrechnungen nutze ich?*".

Um **nicht** von **Wrapper** und **System** selbst abhängig zu sein, gibt es eine **eigenes Layer** für die **Mathematik**

Aktuell kennt es keine **Abhängigkeiten** und es soll auch keine kennen.

> **Mathematics** ist für die Engine die **Mathematische Schnittstelle** für viele Anwendungen.

---

## TKE.Module

> Status: ✅ Stabil

Der #Module Layer ist für Engine die eigentlichen **Features**. Es ist ein **Modulares Konzept**, was dafür sorgt das man ständig die **Engine erweitern** kann. **Ohne** das man immer **wieder** die Engine **Architektur** neu **umbauen** muss.

Aktuell beinhaltet es folgendes:

* #Window
    
* #Cursor
    
* #Input
    
* #Renderer
    

Das **Module** beantwortet folgende Frage: "*Was sind die Features der Engine*".

Jedes **Module besitzt** einen **Manager** der die **Zustände verwaltet**, die **Runtime-Ereignisse** verarbeitet und die **Daten weiterleitet** an die **Module** Klasse selbst.

Aktuell kennt folgende Abhängigkeiten:

* #Abstraction (ab Arch. 4.0, #Internal)
    

> **Module** beinhaltet den **Source-Code** der einzelnen Module, die sie zur **Berechnung** der eigentlichen **Features** von Nöten sind.

---

## TKE.Root

Der #Root ist der **Zusammenschluss** aller **Schichten** und der **Zünder** der **Engine**.

Er ist die **Schicht**, die **alle Schichten** einer **Engine zusammenbringt**, um eine **ausgewogene Aktivierung** zu **gewährleisten**

Aktuell beinhaltet es folgendes:

* #Module für die Runtime (Nicht der eigentliche Source-Code)
    
    * #Window
        
    * #Cursor
        
    * #Input
        
    * #Renderer
        
* #Bootstrapper
    
* #TKingEngine (Main) (Der Zünder)
    

Der **Root** beantwortet folgende Frage: "*Wie kommt alles zusammen?*".

Jedes **Module** kommt hier zusammen in der **`EngineBootstrapper`** als **Methode**.

Aktuell kennt folgende Abhängigkeiten:

* #Abstraction
    
* #Composition
    
* #Core
    
* #Module
    
* NICHT #Infrastructure
    

---
