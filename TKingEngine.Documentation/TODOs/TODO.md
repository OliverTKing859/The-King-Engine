# TKingEngine.2026 Teil 2

## Dokumentieren !!! Auf Deutsch

Wie ich Dokumentiere muss erneuert werden. Ein neues Pattern das Human und AI gleichzeitig nutzen können.

- Strukturiert
- Mit Emojis
- Die Funktion des Subsystems oder Class
- Pipelines im Hauptsystem(Engine ansich, Inputsystem, Vulkansystem)

### Patterns (Pattern was übergreifend ist und Patterns was spezifisch sind Lifecycle oder Componenten)

1. Standerstellung(Datum ab wann die Doku erstellt wurde)
2. Welches Engine Layer es betrifft
3. Welche Klassen es betreffen?
4. Ist es Thread-Safe, Main Thread Only oder ähnliches?
5. Ist es gerade abhängig eines anderen Systems oder Wrapper?

6. Zusammenfassung der Klassen, was machen diese überhaupt?

7. Was sind deren Funktionen?
8. Wofür ist es wichtig?
9. Kann man das verbessern oder erweitern?

10. Gibt es etwas wichtiges zu beachten?

### Was genau muss Dokumentiert sein

- Math
- Geometrie
- Backend Bridge Funktion(Resolver, Services, Context System)
- Vulkan in meiner Engine
- Input?
- Window
- Cursor
- Renderer
- Root
- Module Componentensystem
- Core alles einzelne was unter dem Core ist
- Architektur spezifisch(Code Struktur, Engine Layers, Architektur, Module, Root, Public Apis, Game Context)

## Summarys

Sie müssen alle erneuert werden

Die Summary Dokumentation muss gesplittet werden

Bessere und spezifische Funktionen der Summary nutzen, auch mehr auf Kopie aufschreiben und wenn sich was ändert,
erst dann etwas neues schreiben.

Auf Englisch

Klare Struktur

Summary

Remark

Engine Layer

## Code Strukturen achten, Konsistenz

## Evaluierung zweier neuer Layersowie 

Zwei neue Layer erstellen, für eine bessere Konsistenz der Engine und eine große Erweiterung.
Gerade bei Abstraction wird es relativ viel werden, deswegen mehr spezifische Dinge, Extra aufschreiben

 `TKingEngine.Backend` (oder `BridgeBackend`) Der TKE.Infrastructure Backend Resolver, Service, Context

 `TKingEngine.Math` (oder `Logic`) Alle Structs die in der Version 0.14.1.0 aufgeschrieben wurden

## Engine Config erweitern

Es fehlen die Configs zu Input System, Aktivierung von den Devices
Input Settings fehlen

Splitten Config und Settings in seperate Classes

## Engine Re-Features

- IShaders / ShaderModule der Engine
- IRenderer
- ITexture / Texture Module
- IMesh / MeshModule
- Vulkan erweitern, GodClass bearbeiten(Context)
	- Device zu Logical Device und Physical Device
	- Descriper
	- Shader
	- Texture
	- Mesh
	- Was es noch braucht für Chunks und Camera
- AssetsLoader erstellen im TKingEngine.Assets (Debuggen ist ok, aber Assets sollen hauptsächlich aus Games kommen)
- ICamera / CameraModule
- Chunk(Engine Logik, CyA Bedeutung) / ChunkModule
- Blöcke(genauso) BlockModule(oder VoxelModule)

## Erweiterungen

- Multithreading
- Hot Reload
- Multi-Window / Singleton System hinterfragen im Window Booting selbst

---