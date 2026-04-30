# Chunk System (Setup)

## Optimierungen

### 🔴 Sofort / Kritisch
#### 1. Neighbor-Chunk-Unterstützung einbauen
 
csharp
// BuildFace Signatur erweitern:
private void BuildFace(Chunk chunk, Chunk[] neighbors, int axis, int direction)

// Neighbor-Array: [+X, -X, +Y, -Y, +Z, -Z]
// Bei Out-of-Bounds: Neighbor-Chunk abfragen statt Air annehmen

Das ist der wichtigste Fix für korrekte Sichtbarkeitsberechnung.

#### 2. Builder thread-safe machen oder als One-Shot behandeln

Entweder lokale Buffer in Build() nutzen:

csharp
public IMesh Build(Chunk chunk, string meshName)
{
    var verts = new List<float>();
    var indices = new List<uint>();
    uint baseIndex = 0;
    // ... weiter übergeben
}

Oder: Builder darf nur einmal gleichzeitig genutzt werden – dann explizit dokumentieren und per Lock absichern.

#### 3. Bounds-Check in GetBlock/SetBlock (Chunk.cs)

csharp
public ushort GetBlock(int x, int y, int z)
{
#if DEBUG
    if (!IsInBounds(x, y, z))
        throw new ArgumentOutOfRangeException($"Block out of bounds: ({x},{y},{z})");
#endif
    return blocks[x, y, z];
}

Der #if DEBUG-Guard kostet nichts im Release-Build.

### 🟡 Mittelfristig / Performance

#### 4. List → Array/Span für verts und indices

List<float> und List<uint> haben Overhead durch dynamisches Resizing. 
Da die maximale Größe bekannt ist (max. 16×16×6 Faces × 4 Verts × 9 Floats), kann man vorab allokieren:

csharp
// Obere Schranke: 16*16*6 Quads * 4 Verts * 9 Floats
private readonly float[] vertsBuffer = new float[16 * 16 * 6 * 4 * 9];
private int vertCount = 0;

Das eliminiert GC-Druck komplett bei häufigem Re-Meshing.

#### 5. merged[,] Reuse optimieren

Statt Array.Clear pro Slice: Das merged-Array einmalig pro Build()-Call anlegen (nicht als Feld), 
oder mit einem generation-Counter arbeiten statt boolean, um Clears zu vermeiden.

#### 6. Frühes Abbrechen für leere Chunks

csharp
public IMesh Build(Chunk chunk, string meshName)
{
    if (chunk.IsEmpty()) // neue Methode
        return MeshManager.Instance.CreateMesh(meshName); // leer
    // ...
}

Das spart den kompletten Durchlauf für Air-Chunks.

### 🟢 Cleanliness / Wartbarkeit

#### 7. bool _ Parameter entfernen

csharp
// Vorher:
private void BuildFace(Chunk chunk, int axis, int direction, bool _)

// Nachher:
private void BuildFace(Chunk chunk, int axis, int direction)

#### 8. Magic Numbers dokumentieren oder extrahieren

csharp
// Im Build()-Aufruf ist die Bedeutung von 1/-1 nicht sofort klar
BuildFace(chunk, 1,  1, false); // Was bedeutet 1, 1?

// Besser mit benannten Konstanten:
private const int AxisX = 0, AxisY = 1, AxisZ = 2;
private const int Positive = 1, Negative = -1;
BuildFace(chunk, AxisY, Positive);

#### 9. AxisToFace und GetUVAxes als readonly static Dictionary / LUT
Aktuell als switch-Expression – das ist bereits sehr effizient. 
Kein Handlungsbedarf, aber gut zu wissen dass die Performance hier optimal ist.

---

## TODO / Geplante Features

Feature								Bewertung					Anmerkung
Neighbor-Chunk-Queries				✅ Realistisch, nötig		Ohne das sind Chunk-Grenzen falsch
Dirty-Flag / Re-Mesh-Trigger		✅ Realistisch, nötig		Fehlt noch komplett
String-zu-ID Palette System			✅ Realistisch				IBlockPalette ist schon vorhanden – guter Ansatz
Mod-Kompatibilität (ushort IDs)		✅ Realistisch				Fundament ist gelegt
Thread-Safe Meshing					✅ Realistisch				Wichtig für Background-Threading
Level-of-Detail (LOD)				⚠️ Aufwändig				Nicht vorbereitet, separate Architektur nötig
Run-Length-Encoding (RLE)			⚠️ Optional					Spart RAM bei homogenen Chunks, aber Komplexität steigt

---

## Checkliste

🔴 Sofort angehen

- [ ] Neighbor-Chunk-Unterstützung in BuildFace – Seam-Bug beheben
- [ ] Thread-Safety klären – entweder lokale Buffer oder explizites Lock
- [ ] bool _ Parameter aus BuildFace entfernen
- [ ] Debug-Bounds-Check in Chunk.GetBlock / SetBlock hinzufügen

🟡 Nächste Iteration

- [ ] IsEmpty()-Methode in Chunk für Early-Exit beim Meshing
- [ ] Dirty-Flag oder Event in Chunk.SetBlock für Re-Mesh-Trigger
- [ ] Pre-allozierte Buffer statt List<float> für weniger GC-Druck
- [ ] Magic Numbers (0, 1, -1, 2) durch Konstanten ersetzen

🟢 Später / Nice-to-have

- [ ] RLE-Kompression für Chunk-Speicherung (Speicher sparen)
- [ ] LOD-System vorbereiten (separate Architektur)
- [ ] Chunk-Serialisierung / -Deserialisierung

---