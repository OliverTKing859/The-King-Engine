# Block System (Setup)

## Optimierungen

Sofort beheben:
Texture Pack Override-Bug in BlockVisualRegistry — Interface-Versprechen erfüllen:

csharp
public void Register(IBlockVisual visual)
{
    if (byLocation.ContainsKey(visual.BlockId))
        Logger.Info($"[VISUAL] Replacing visual for '{visual.BlockId}'"); // kein Warn, das ist gewollt
    
    byLocation[visual.BlockId] = visual; // immer überschreiben
}

Felder in BlockVisual auf readonly ändern:

csharp
private readonly string frontTexture;
// etc.

Oder besser, mit init-only Properties statt private fields — dann kann GetTexture() als Property-Switch bleiben, 
aber die Felder sind strukturell immutable.

Air-Duplikat-Schutz in BlockRegistry:

csharp
ushort numericId = block.IsAir ? (ushort)0 : nextId++;

// Prüfen ob ID 0 schon belegt
if (block.IsAir && byNumericId.ContainsKey(0))
    throw new InvalidOperationException("[REGISTRY] Air (ID 0) already registered");

LocalizationKey als computed property (optional, spart einen String pro BlockDefinition):

csharp
public string LocalizationKey => $"block.{Id.Namespace}.{Id.Path}";

BlockRenderType.Invisible nutzen: Aktuell hat Air CollisionShape.None und isAir: true, aber es gibt keine direkte Verknüpfung zu BlockRenderType.Invisible. 
Der Mesh-Builder muss das selbst herausfinden (if block.IsAir → skip). 
Besser wäre eine explizite Brücke — z.B. eine Methode ShouldRender() in IBlockDefinition oder 
die Air-Definition trägt RenderType.Invisible in ihrer Visual.

---

## TODO / Geplante Features

Feature							Status							Bewertung
Save/Load für BlockPalette		TODO-Kommentar vorhanden		Realistisch, Grundlage ist solide
Custom CollisionShape			Enum-Wert vorhanden				Unklar wie Shape-Daten gespeichert werden
Texture Pack Switching			Im Interface beschrieben		Aktuell gebrochen (Skip statt Override)
Liquid-Rendering				BlockRenderType.Liquid			Kein spezielles Handling in BlockVisual
Custom-Rendering für Mods		BlockRenderType.Custom			Kein Interface/Hook vorhanden
Thread-Safety Guard				Dokumentiert als not-safe		Kein aktiver SchutzTransparentCutoutIm Enum vorhandenKein Handling in CullFace-Logik



Custom CollisionShape ist das größte offene Design-Problem: Der Enum-Wert existiert, aber es gibt keine Datenstruktur für die Shape selbst. 
Für Treppen, Slabs, Fences braucht es eine AABB[]- oder Polygon-Definition — das ist ein eigenes System.

---

## Checkliste

Sofort angehen:
- [ ] BlockVisualRegistry.Register() — Override statt Skip implementieren (Interface-Bruch)
- [ ] BlockVisual — Private Felder auf readonly setzen
- [ ] BlockRegistry — Doppelte Air-Registrierung absichern (ID-0-Guard)
- [ ] BlockRenderType.Liquid und TransparentCutout in CullFace-Logik berücksichtigen

Mittelfristig:

- [ ] Custom CollisionShape — Datenstruktur planen (AABB, ConvexHull?)
- [ ] Verbindung zwischen BlockPalette und BlockRegistry klären (wer ist Source of Truth für Air@ID0?)
- [ ] LocalizationKey als computed property refactorn (optional, cleaner)
- [ ] Initialization-Guard für Registries (verhindert Late-Registrations)

Langfristig / Low Priority:

- [ ] Save/Load-System an BlockPalette.Serialize() anschließen
- [ ] BlockRenderType.Custom — Mod-Hook-Interface definieren
- [ ] Thread-Safety für Registry-Reads im Gameplay (ReadOnlyDictionary nach Init?)

---