# Ticket

- Name: TKE.Graphics – Neue Graphics-Schicht & Graphics-Pipeline
    
- Datum: 07.09.2026
    
- Typ: Normal Ticket
    

---

# Data

- Thema: Einführung der neuen `TKE.Graphics`-Schicht, Entkopplung von `TKE.Infrastructure` und Aufbau der vollständigen Graphics-Daten-, API-, Modul- und Lifecycle-Pipeline.
    
- Größe: Sehr Groß / Komplex
    
- Priorität: Hoch
    

---

# Info

- Kontext:
    

Die bisherige Graphics-Struktur von TKE soll grundlegend neu aufgebaut und klar von der bestehenden `TKE.Infrastructure`-Schicht entkoppelt werden.

`TKE.Graphics` bildet dabei die fundamentale Graphics-Schicht und definiert die Graphics-bezogenen Daten, Verträge und Abstraktionen. Sie soll nicht selbst die Engine-interne Verarbeitung übernehmen, sondern die Grundlage für verschiedene Graphics-Backends wie Vulkan, DirectX 12 und OpenGL bilden.

Die Backend-Anbindung erfolgt unter anderem über Silk.NET. Backend-/Wrapper-Daten müssen dabei in engine-interne Graphics-Daten und Verträge überführt werden.

Bestehende Resolver-Systeme aus `TKE.Infrastructure` sollen nicht direkt Bestandteil der Graphics-Implementierung werden. Die benötigten Verantwortlichkeiten müssen so herausgelöst bzw. abstrahiert werden, dass `TKE.Graphics` unabhängig von `TKE.Infrastructure` funktionieren kann. 

Die Verarbeitung der Graphics-Daten erfolgt anschließend innerhalb von `TKE.Modules.Graphics`. Dort befinden sich die Engine-internen Systeme und Manager, welche auf den Contracts und Daten aus `TKE.Graphics` aufbauen.

Die Graphics-Funktionalität wird über eine Public API / Facade kontrolliert nach außen exponiert. Diese stellt die Grundlage für zukünftige spezialisierte Graphics-Systeme wie Renderer, Shader, Texture und Mesh dar.

Die Graphics-Pipeline muss anschließend vollständig in den Engine-Lifecycle integriert werden:

`TKE.Graphics`  
→ `TKE.Modules.Graphics`  
→ Graphics Public API / Facade  
→ Graphics Manager  
→ `TKE.Root.Module.GraphicsModule`  
→ Renderer Manager  
→ `TKE.Root.Module.RendererModule`

Dabei müssen die Verantwortlichkeiten zwischen den einzelnen Schichten klar getrennt bleiben.

- Aufgabe:
    

1. Neue `TKE.Graphics`-Schicht einführen.
    
2. Graphics-relevante Contracts, Datenstrukturen und Abstraktionen aus der bisherigen Struktur herauslösen und an der korrekten Stelle in `TKE.Graphics` etablieren.
    
3. `TKE.Graphics` vollständig von `TKE.Infrastructure` entkoppeln.
    
4. Bestehende Infrastructure-Abhängigkeiten, insbesondere Resolver-Funktionalität, analysieren und notwendige Verantwortlichkeiten so abstrahieren oder verschieben, dass Graphics nicht von Infrastructure-Implementierungen abhängig ist.
    
5. Eine Graphics-Datenpipeline für unterschiedliche Graphics-Backends etablieren.
    
    Unterstützte bzw. vorbereitete Backends:
    
    - Vulkan
        
    - DirectX 12
        
    - OpenGL
        
    
    Silk.NET kann dabei als Backend-/API-Abstraktionsschicht verwendet werden.
    
6. Backend-/Wrapper-Daten in engine-interne Graphics-Daten und Contracts überführen.
    
7. Die Kommunikation zwischen Window System und Graphics so definieren, dass notwendige Surface-, Window- und Konfigurationsinformationen an die Graphics-Schicht übergeben werden können, ohne dass Renderer direkt vom Window System abhängig wird.
    
8. `TKE.Modules.Graphics` als Engine-interne Verarbeitungsschicht aufbauen.
    
9. Einen Graphics Manager etablieren, der die Graphics-Systeme innerhalb der Engine koordiniert, ohne zu einem God Object zu werden.
    
10. Eine Public API / Graphics Facade etablieren.
    
    Die Public API bildet den kontrollierten Einstiegspunkt für die Graphics-Funktionalität und soll zukünftigen Systemen Ressourcen und Zugriffsmöglichkeiten bereitstellen.
    
    Die API muss insbesondere auf zukünftige Systeme vorbereitet sein:
    
    - Renderer
        
    - Shader
        
    - Texture
        
    - Mesh
        
11. Die spezialisierten Graphics-Systeme modular und voneinander entkoppelt halten.
    
    Insbesondere darf beispielsweise:
    
    - Renderer nicht direkt Texture kennen.
        
    - Renderer nicht direkt Mesh kennen.
        
    - Renderer nicht direkt Shader kennen.
        
    - Shader nicht direkt Renderer kennen.
        
    - Mesh nicht direkt Texture kennen.
        
    - Texture nicht direkt Mesh kennen.
        
    
    Die Kommunikation soll über definierte Contracts, Ressourcen und die Public API erfolgen.
    
12. `TKE.Root.Module.GraphicsModule.cs` an die neue Graphics-Struktur anbinden.
    
13. Graphics in den zentralen Engine-Lifecycle integrieren.
    
14. Einen Renderer Manager etablieren, der die Renderer-/Frame-Verarbeitung mit dem Engine-Lifecycle verbindet.
    
15. Die Frame-Lifecycle-Verarbeitung so vorbereiten, dass der Renderer später unabhängig von konkreten Window-, Swapchain-, Shader-, Mesh- oder Texture-Implementierungen arbeiten kann.
    
16. `TKE.Root.Module.RendererModule.cs` an den neuen Renderer-Lifecycle anbinden.
    
17. Die komplette Abhängigkeitspipeline überprüfen und sicherstellen, dass keine versteckten oder zyklischen Abhängigkeiten zwischen den Schichten entstehen.
    
18. Bestehende Graphics-Implementierungen, die durch die neue Architektur ersetzt werden, migrieren oder entfernen.
    
19. Die Architektur so vorbereiten, dass zukünftige Graphics-Module und weitere Backends integriert werden können, ohne die bestehende Engine-Struktur erneut grundlegend verändern zu müssen.
    
20. Die gesamte neue Struktur kompilierbar, testbar und mit klaren Verantwortungsgrenzen implementieren.
    

- Referenzen:
    
    - TKE.Infrastructure
        
    - TKE.Graphics
        
    - TKE.Modules.Graphics
        
    - TKE.Root.Module.GraphicsModule
        
    - TKE.Root.Module.RendererModule
        
    - Renderer Manager
        
    - Graphics Manager
        
    - Graphics Public API / Facade
        
    - Window System
        
    - Swapchain
        
    - Vulkan
        
    - DirectX 12
        
    - OpenGL
        
    - Silk.NET
        

---

# Goal

- Ziel:
    

Eine vollständig neue, modulare und backend-unabhängige Graphics-Architektur für TKE etablieren.

Die finale Pipeline soll konzeptionell folgende Verantwortungsstruktur besitzen:

`Graphics Backend / Silk.NET`  
→ `TKE.Graphics`  
→ `TKE.Modules.Graphics`  
→ `Graphics Public API / Facade`  
→ `Graphics Manager`  
→ `GraphicsModule`  
→ `Renderer Manager`  
→ `RendererModule`  
→ `Engine Lifecycle`

`TKE.Graphics` stellt dabei die fundamentalen Graphics-Contracts und Engine-unabhängigen Graphics-Daten bereit.

`TKE.Modules.Graphics` verarbeitet diese Daten und stellt die Engine-interne Graphics-Infrastruktur bereit.

Die Public API / Facade dient als kontrollierte Schnittstelle für die zukünftigen Graphics-Systeme.

Der Renderer wird über den Renderer Manager in den Engine-Lifecycle integriert und übernimmt die Frame-Verarbeitung, ohne direkte Abhängigkeiten zu Window, Swapchain, Shader, Mesh oder Texture zu besitzen.

Das Ergebnis soll eine saubere Grundlage für die zukünftige Entwicklung von:

- Vulkan Rendering
    
- DirectX 12 Rendering
    
- OpenGL Rendering
    
- Renderer
    
- Shader System
    
- Texture System
    
- Mesh System
    
- GPU Resources
    
- Swapchain Management
    
- Command/Frame Management
    
- zukünftigen Graphics-Modulen
    

## Endziel / Funktionaler Abschluss

Das Ticket ist nicht abgeschlossen, sobald lediglich die neue Schichtenstruktur existiert. Die neu aufgebaute Graphics-Pipeline muss am Ende tatsächlich in der Lage sein, ein einfaches Dreieck auf dem Bildschirm darzustellen.

Das Dreieck dient dabei als funktionaler End-to-End-Test der gesamten neuen Architektur.

Dafür müssen alle relevanten Bestandteile der neuen Pipeline korrekt zusammenspielen:

`Graphics Backend`  
→ `TKE.Graphics`  
→ `TKE.Modules.Graphics`  
→ `Graphics Public API / Facade`  
→ `Graphics Manager`  
→ `GraphicsModule`  
→ `Renderer Manager`  
→ `RendererModule`  
→ `Engine Lifecycle`  
→ `Frame`  
→ `Rendering`  
→ `Dreieck`

Das Ziel ist somit nicht die Implementierung eines vollständigen Renderers, sondern der Nachweis, dass die neu geschaffene Architektur von der grundlegenden Graphics-Abstraktion bis zur tatsächlichen Ausgabe eines Frames funktionsfähig ist.

### Ablösung von TKE.Infrastructure.Graphics

Die bisherige `TKE.Infrastructure.Graphics`-Struktur soll durch die neue `TKE.Graphics`-Architektur abgelöst werden.

Nach erfolgreicher Migration darf neuer Graphics-Code nicht mehr auf `TKE.Infrastructure.Graphics` angewiesen sein.

Bestehende Implementierungen aus `TKE.Infrastructure.Graphics` sollen, soweit sie durch die neue Architektur ersetzt werden, migriert, angepasst oder entfernt werden.

Die alte Graphics-Struktur soll nach Abschluss dieses Tickets nicht parallel zur neuen Graphics-Pipeline weiterbetrieben werden.

Damit gilt:

`TKE.Infrastructure.Graphics` → Legacy / wird nicht mehr benötigt

`TKE.Graphics` → neue fundamentale Graphics-Schicht

`TKE.Modules.Graphics` → neue Engine-interne Graphics-Verarbeitung

Die neue Architektur soll somit die alleinige Grundlage für die weitere Graphics-Entwicklung von TKE bilden.

Das erfolgreiche Rendern des Dreiecks stellt den finalen funktionalen Nachweis dar, dass diese Ablösung und die neue Graphics-Pipeline tatsächlich funktionieren.
bilden.

Die Architektur soll insbesondere verhindern, dass sich Graphics-Verantwortlichkeiten erneut mit `TKE.Infrastructure`, Window-Systemen oder spezialisierten Graphics-Modulen vermischen.

---

# Addition

- Zusatz Informationen:
    

Dies ist ein grundlegendes Architektur-Ticket und darf nicht lediglich durch Verschieben bestehender Klassen erfüllt werden.

Bei der Umsetzung sollen Verantwortlichkeiten zuerst analysiert und anschließend an der architektonisch korrekten Stelle etabliert werden.

Besonderes Augenmerk liegt auf der Entkopplung:

`TKE.Infrastructure` ≠ `TKE.Graphics` ≠ `TKE.Modules.Graphics`

sowie auf der Vermeidung versteckter Dependencies.

Die Public API / Facade soll kein God Object werden. Sie dient ausschließlich als kontrollierter Gateway zwischen der Engine und den spezialisierten Graphics-Systemen.

Die spezialisierten Graphics-Module sollen unabhängig voneinander entwickelt werden können.

Die Architektur soll außerdem bereits auf zukünftige Komplexität vorbereitet sein, insbesondere auf Vulkan, DX12, Multi-Threading, Chunking und umfangreiche GPU-Resource-Verwaltung.

Das Ticket gilt erst dann als abgeschlossen, wenn die komplette Graphics-Pipeline architektonisch konsistent implementiert und die Engine-Lifecycle-Anbindung hergestellt wurde.