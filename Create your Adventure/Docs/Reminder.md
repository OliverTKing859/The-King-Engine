# Create your Adventure

## For now

-
-
-

## Later

- Float Shift ist noch nicht zu 100% implementiert
   - "❗ Was noch fehlt (wichtig!)

Far Lands bestehen aus 2 Problemen:

1. Welt-Logik (✔️ GELÖST)
ints / chunk coords → stabil
2. Rendering Precision (⚠️ NOCH AKTIV)

Wenn du sehr weit weg fliegst ohne Origin Shift:

👉 passiert das:

Vertex jitter
Texture wobble
Kamera ungenau"

- Texturen haben keine Texture Filtering und wahrscheinlich auch Mipmaps.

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

---

Chunk Manager später unterteilen:

- ChunkManager → Daten
- ChunkMeshSystem → Meshing
- ChunkRenderSystem → Rendering

---

⚠️ 2. Mesh wird jedes Mal komplett neu gebaut
MeshManager.Instance.RemoveMesh(meshKey);
meshBuilder.Build(...)

👉 Das ist aktuell okay, aber später:

kein partial rebuild
kein async meshing
kein job system

👉 Merke dir nur:
Das ist der spätere Performance-Hotspot.

---

Submeshes für Greedy

- Stairs
- Slab
- Verticel Slab

---
3. Datenkompression (Chunk effizient speichern)
👉 Das ist wahrscheinlich das, was du noch nicht vollständig hast
Typische Methoden:
🧱 Palette System (du hast es schon!)
C#
ushort blockId
→ blockPalette → echtes Block-Objekt
💥 Vorteil:
Statt 32 Bit → 16 Bit oder weniger
🧱 Run-Length Encoding (RLE)
👉 Beispiel:

Air Air Air Air Stone Stone
↓
(4x Air), (2x Stone)
💥 Vorteil:
Weniger RAM
Schneller Save/Load

4. Chunk Batching / Render Sorting (SEHR WICHTIG für dich jetzt)
Das ist der Punkt, wo du gerade stehst:
C#
List<Chunk> opaqueChunks;
List<Chunk> transparentChunks;
List<Chunk> cutoutChunks;
👉 Warum Chunks und nicht Blöcke?
Weil:
❌ Falsch:
Jeder Block einzeln rendern → TOD 💀
✅ Richtig:
Ein Chunk = EIN Mesh = EIN Draw Call
💥 Ergebnis:
1000x schneller
🔥 Warum Render nach Chunk und nicht Block?
Stell dir vor:
❌ Block-Level Rendering:
1 Chunk = 4096 Blöcke
→ 4096 Draw Calls 😵
✅ Chunk-Level:
1 Chunk = 1 Mesh
→ 1 Draw Call 🚀

🍔 Die „Burger-Analogie“ (was das Video wirklich meint)
Stell dir vor:
CPU = Kunde
GPU = Küche
Draw Calls = Bestellungen
❌ Schlechtes System:
Du gehst 1000× zur Theke:
„1 Burger bitte“
„noch 1 Burger“
„noch 1 Burger“
👉 Ergebnis:
Viel Hin- und Her (CPU ↔ GPU)
Stuttering / Lag-Spikes
✅ Gutes System:
Du gehst EINMAL:
„Ich nehme 1000 Burger auf einmal“
👉 Ergebnis:
Weniger Kommunikation
GPU arbeitet effizient
Smooth FPS
🔥 Was das technisch bedeutet
1. Draw Calls reduzieren
Das Video meint:
❗ Weniger Draw Calls = mehr Performance
In deinem System:
❌ schlecht:
C#
foreach (block in chunk)
    RenderBlock(block);
👉 4000 Draw Calls pro Chunk 💀
✅ gut:
C#
RenderChunkMesh(chunkMesh);
👉 1 Draw Call pro Chunk 😎
🧱 Warum dein Greedy Mesh so wichtig ist
Dein System macht genau das:
👉 viele kleine Faces → wenige große Quads
Das heißt:
weniger Vertices
weniger Draw Calls
weniger GPU Stress
👉 Du hast das Problem schon halb gelöst 🔥

🧠 Die zwei Optimierungen aus dem Video in DEINER Engine
✅ 1. Batchen (Draw Calls reduzieren)
Greedy Mesh ✔
Chunk Mesh ✔
später: Instancing möglich
✅ 2. Upload minimieren (Stutter fix)
Dirty Flag ✔ (kommt als nächstes bei dir)
Mesh nur neu bauen wenn nötig
🚨 Warum das Stuttering verhindert
Stuttering kommt oft von:
❌ zu viele Draw Calls
❌ zu viele GPU Uploads
❌ CPU ↔ GPU Sync
Das Video zeigt:
👉 „Nicht FPS sind das Problem — sondern Frame-Time-Spikes“
🎯 Was das für dich bedeutet
Du bist exakt an diesem Punkt:
👉 Jetzt musst du:
Dirty Flags einbauen
Chunk Mesh nur rebuilden wenn nötig
Render-Pipeline sauber trenne

🧠 Die 3 Methoden (vereinfacht)
❌ 1. Naiv (brutal langsam)
Für jeden Block:
prüfe alle Nachbarn
propagier Licht immer wieder neu
👉 Problem:
extrem viele Berechnungen
schlecht skalierbar
💀 Performance-Killer
⚠️ 2. Flood Fill (klassisch, Minecraft-like)
Licht startet von Quellen (z. B. Himmel oben)
breitet sich wie Wasser aus
👉 schon viel besser:
wird wirklich verwendet (auch in Minecraft)
Aber:
kann trotzdem teuer werden bei Updates
🔥 3. Die „70x faster“ Methode
Das ist der interessante Teil:
👉 Er vermeidet unnötige Neuberechnungen komplett
Typisch:
arbeitet mit Heightmaps oder
cached Lichtinformationen clever
propagiert nur lokale Änderungen
💡 Der Trick dahinter
Statt:
„Berechne alles neu“
Macht er:
👉 „Berechne nur das, was sich geändert hat“
🧱 Auf deine Engine übertragen
Du hast aktuell:
Chunks ✔
Blocksystem ✔
Greedy Mesh ✔
👉 Perfekt für Lighting
🔥 Wie Sonnenlicht in DEINEM System aussehen würde
1. Heightmap pro Chunk
C#
int[,] heightMap; // X,Z → höchste feste Blockhöhe
👉 Damit weißt du sofort:
Wo Licht runterfällt
Wo Schatten beginnt
2. Sunlight Pass
Von oben nach unten:
C#
for (y = top → bottom)
{
    if (block == Air)
        light = 15;
    else
        break;
}
👉 super billig
3. Seitliche Ausbreitung (optional)
Flood Fill nur wenn nötig:
Höhlen
Öffnungen
🚀 Der 70x Trick (wichtig)
Wenn Block geändert wird:
👉 NICHT:
ganzes Chunk neu berechnen
👉 SONDERN:
nur betroffene Spalte / Region
⚠️ Warum das so krass ist
Weil:
System
Kosten
Naiv
💀💀💀
Flood Fill
😐
Heightmap + Local Update
🚀
🧠 Verbindung zu deinem aktuellen Fortschritt
Du bist gerade bei:
Mesh ✔
Chunk System ✔
👉 Lighting ist der nächste große Schritt, ABER:
⚠️ Noch nicht sofort.