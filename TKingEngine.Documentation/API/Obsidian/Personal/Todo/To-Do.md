# TKE.API

- IMesh
    - Verantwortungen zerteilen
    - MeshVertexElement Location auf Backend-Neutralität prüfen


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
