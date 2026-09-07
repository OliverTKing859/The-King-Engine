# TKE.Graphics

1. ~~**Resolver wiederherstellen**~~
    
    ~~- `TKE.Infrastructure` bekommt seine ursprüngliche Resolver-Struktur zurück.~~
        
    ~~- Keine künstliche Factory als Ersatz, wenn das nicht deiner Architektur entspricht.~~
        
    ~~- `EngineBootstrap` soll nicht plötzlich zum Factory-Orchestrator werden.~~
        
    ~~- Fehlendes `ServiceBackend` wieder korrekt integrieren.~~
        
2. ~~**Renderer aus Graphics herauslösen**~~
    
    ~~- `RendererManager` gehört unter die Renderer-Verantwortung bzw. `RendererModule`.~~
        
    ~~- `GraphicsModule` stellt die Graphics-Infrastruktur bereit.~~
        
    ~~- Renderer konsumiert diese Infrastruktur, besitzt sie aber nicht.~~
        
3. ~~**Ownership von `TKE.Graphics` korrigieren**~~
    
    ~~- Daten, die tatsächlich **engine-internes Zustands-/Verarbeitungsmodell** sind → `TKE.Internal`.~~
        
    ~~- `TKE.Graphics` bleibt bei Graphics-Verträgen, Backend-Abstraktionen und tatsächlich graphics-spezifischen Daten.~~
        
    ~~- Nicht alles, was irgendwie mit Grafik zu tun hat, muss automatisch in `TKE.Graphics`.~~
        
4. **XML-Dokumentation nachziehen**
    
    - Besonders öffentliche APIs, Interfaces, Manager und wichtige interne Architekturpunkte.
        
    - `<summary>`, `<param>`, `<returns>`, `<remarks>` usw.
        
    - Das ist gerade bei TKE wichtig, weil die Architektur dadurch nicht nur im Code, sondern auch in der API sichtbar wird.
        
5. **Code an deine TKE-Philosophie anpassen**
    
    - Das ist wahrscheinlich der größte Punkt.
        
    - Sol hat eine **funktionierende Architektur-Migration** gebaut.
        
    - Du machst daraus anschließend **deine TKE-Architektur**.
        
    - Naming, Verantwortlichkeiten, Abstraktionsgrad, Fehlerbehandlung, Lifecycle-Details, Dependency Direction usw.
        

# CyA muss mehr Schutzgrade bekommen gegenüber die Engine.

# Window Overhaul

## WindowDevice

### GraphicsBackend Mapping

Im Konstruktor:

```
switch(graphicsSettings)
```

Dadurch kennt das Windowing:

- OpenGL
- Vulkan

Eigentlich müsste Windowing gar nichts über Graphics APIs wissen.

Das wäre schöner als Factory.

Zum Beispiel

```
IGraphicsAPIBuilder
```

↓

```
WindowDevice
```

↓

```
GraphicsAPI
```

Dann wäre Windowing vollständig unabhängig vom Rendering.

**Nicht notwendig.**

Aber architektonisch sauberer.

## Dokumentationen

Window -> Internal -> Public API

Module Build, die Funktion erklären, wegen vorzeitige Objekt erstellung ohne Wired Abhängigkeiten von anderen

---

