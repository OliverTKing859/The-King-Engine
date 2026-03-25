# Create your Adventure

## For now

-
-
-

## Later

- KingsEngine Master Docs öffentlich und Dev Version
- Rendering Prompt Header erstellen

- HotReload einprogrammieren

- AssetLoader muss noch mal verbessert werden

- Singleton upgraden to Systems: Alle Manager zu Systemen umwandeln - raus aus Singleton+
-	- Systems erstellen
	- DI (Dependency Injection) verwenden und Singletons entfernen.
    - Optional: Mini Service Locator
	- Als Beispiel (
    
 class KingsEngine
{
    public TextureSystem Textures { get; }
    public RenderSystem Renderer { get; }

    public KingsEngine()
    {
        Textures = new TextureSystem();
        Renderer = new RenderSystem(Textures); // DI!
    }
}

- Renderstate und RenderType als Rendering und nicht als Block Enum

struct RenderState
{
    bool DepthWrite;
    bool DepthTest;
    bool Blending;
    bool AlphaTest;
    float AlphaCutoff;
}

- ITextureAtlas braucht den HasRegion Method
- Die Debug Texture von texture/texdebug/debug_block
- anscheinend ein neues Layout der Vertexes

- Bug, Meshes zwischen den Blocks haben seltsame Linien. (AKA TEXTURE BLEEDING)
- Missing Block so anpassen damit es auch Klappt, wenn wirklich eine Texture Buggy ist