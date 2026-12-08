# TKE.API

- IMesh
    - Verantwortungen zerteilen
    - MeshVertexElement Location auf Backend-Neutralität prüfen

# TKE.Infrastructure

- Brauchen wir wirklich `BackendContext`?
- Brauchen wir `BackendServices`?
- Brauchen wir `Factory`, wenn es bereits `IBackend` gibt?
- Ist `Resolver` wirklich notwendig?
- Ist `API` der richtige Begriff?
- Gibt es ein allgemeineres Muster, das für Graphics, Audio, Input usw. funktioniert?
- Wo sollte die konkrete Implementierung liegen?
- Wer erzeugt eigentlich die Implementierung?
- Wer besitzt deren Lifetime?
- Wer darf welches Wissen kennen?

## Notizen

- Configuration ist ein Fragwürdige Verantwortung, da es Source Code ist und man den in der Theorie auch unter TKE.Modules setzen kann, es nimmt kein Wrapper Code an.

- Logger gehört in der Theorie auch zu Source Code unter TKE.Modulen. Logger soll ein Module werden mit Facade und LoggerModule.

- Text Namespace umändern auf etwas präziseres
    - Unter Text ist Configuration Code was unter TKE.Modules gehört. Toml, Yaml, Json5, diese daten um diese zu lesen und schreiben zu können, gehört unter Infrastructure
      als unabhängiges Ding unter der Engine, sodass Configs oder andere Szenarien sie lesen und bearbeiten können, wie das Game,
      wenn es eigene Modell Codes hat um diese zu lesen oder zu erstellen.

    - AKA: Minecraft-Like mit den
    - BlockStates/Models oder Language Dateien
        - Public API ???

- SerializationModule anstatt Text, dass es ein eigenes Module wird, den zum Beispiel ConfigModule zur nutze machen kann.
    - Serialization (Text, Toml) trennen von Config und beide Unabhängig machen


# TKE.Roots

## Notizen

- Der ModuleRegistration und generell Module, müssten so Programmiert sein, dass man mit leichtigkeit neue Module Skelette erstellen kann. Das man mit einem IDE per Autovervollständigung,
  THemaModule, ThemaFacade, IThema, ThemaManager erstellen kann. Und es soll für andere Fremdnutzer erweiterbar sein,
  wenn sie sozusagen neue Plugins oder so ähnlich für TKE hinzufügen wollen bzw programmieren wollen

- Die reinen Module wie RendererModule und Co. diese gehören im normalfall unter den Modulen selbst. Also TKE.Modules.Renderer.RendererModule anstatt TKE.Root.Modules.RendererModule


# Instanzhaltung

- Tests einbauen, wo es relevant ist
- Logger einbauen, wo es nötig ist
- Code Struktur Konsistent anpassen
- Code nach Performance schwächen prüfen
- XML Dokumentation
- Markdown Dokumentation

# Nebenbei

- TKE.API Core: Fragen was wirkich zur Public API dazu gehört.

- Config(Window Title in Engine, nicht vorhaben)

- Alle Module sollen eine neue explizite Lifecycle Funktion bekommen, zwischen Runtime() und Disposed(), Shutdown().

- RenderThread wird nicht mit Vulkan richtig disposed.
