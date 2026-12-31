# 💡 2. Model Module – Zukunft

**Nicht Teil des aktuellen Implementierungsplans.**

Das wird ein eigenes zukünftiges Modul:

```
TKE.Modules.Model
```

Public:

```
IModel
```

Gedanke:

```
GLB / glTF / OBJ / ...
          ↓
      ModelLoader
          ↓
        Model
       /     \
    Mesh    Materials
             /    \
         Texture Shader
```

Das ist bewusst **oberhalb von Mesh** angesiedelt.

Ein Model ist also nicht:

```
Mesh = GLB
```

sondern:

```
Model
 ├── Mesh
 ├── Mesh
 ├── Material
 ├── Texture
 ├── Node
 ├── Transform
 └── ...
```

Damit können wir später beispielsweise:

```
var model = game.Model.Load("character.glb");
```

haben.

Und das Model-System kümmert sich darum, aus dem GLB die entsprechenden Engine-Ressourcen aufzubauen.

### Warum jetzt schon als Idee festhalten?

Weil es unsere heutige Architektur beeinflusst:

`Mesh`, `Material`, `Texture` und `Shader` sollten nicht so gebaut werden, dass ein zukünftiges Model-System künstlich dagegen ankämpfen muss.

**Implementieren: nein. Architektur berücksichtigen: ja.**

---

## Die Reihenfolge ist damit ziemlich klar

```
JETZT
│
├── Phase 1  Time
├── Phase 2  IGame
├── Phase 3  IGameContext
├── Phase 4  IRenderer.Submit
├── Phase 5  CyAGame umstellen
├── Phase 6  Public-API-Test
└── Phase 7  Architekturprüfung
     
SPÄTER
│
├── IGameInstance
│
└── Model Module
       └── GLB / glTF / weitere Formate
```