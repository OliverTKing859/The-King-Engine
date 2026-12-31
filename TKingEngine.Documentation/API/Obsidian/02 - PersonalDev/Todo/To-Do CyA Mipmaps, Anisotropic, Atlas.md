# TKE / CyA -- Texture Filtering, Mipmaps & LOD Roadmap

> **Ziel:** Eine belastbare To-do-Liste für Mipmaps, hochwertiges  
> Texture Filtering, Texture Atlas und eine spätere, skalierbare  
> LOD-Strategie in TKingEngine (TKE) und CreateYourAdventure (CyA).
> 
> **Arbeitsmodus:** Schrittweise umsetzen. Vor jeder Implementierung den  
> betroffenen Bereich analysieren, bestehende Infrastruktur  
> wiederverwenden und Änderungen eng begrenzen. TKE bleibt generisch;  
> spiel- und content-spezifische Entscheidungen gehören nach CyA.
> 
> **Statuslegende:** `[x]` umgesetzt bzw. im aktuellen Projektstand  
> vorhanden · `[ ]` offen · `[~]` teilweise umgesetzt oder noch  
> technisch zu verifizieren.

---

## 1. Ausgangslage

Die Analyse vom 14.12.2026 und die anschließenden Implementierungs- und  
Konfigurationsarbeiten ergaben:

### Bereits vorhanden

- [x] `GraphicsImageDescriptor` unterstützt mehrere Mip-Level und kann  
    die maximale Mip-Kettenlänge bestimmen.
- [x] Der Vulkan-Image-Pfad kann Images mit mehreren Mip-Leveln  
    erstellen.
- [x] `VulkanTransferBatch.GenerateMipmaps` generiert Mipmaps über  
    lineare GPU-Blits.
- [x] Erforderliche Image-Layout-Übergänge und  
    Synchronisations-Barriers sind im untersuchten Upload-Pfad  
    vorhanden.
- [x] Die benötigte Formatunterstützung für Mipmap-Blits wird geprüft.
- [x] Vulkan-Gerätefeatures und Limits für anisotropes Filtering  
    werden abgefragt.
- [x] `GraphicsSamplerDescriptor` besitzt intern bereits  
    `MaxAnisotropy`.
- [x] `TextureFilter` bietet `Nearest` und `Linear`.
- [x] CyA besitzt eine Graphics-Konfiguration für Mipmap-Stärke,  
    Mipmap-Filter, Magnification-Filter, Minification-Filter und  
    Anisotropie.
- [x] Die Mipmap-Stärke ist über `mipmap_strength` konfigurierbar.
- [x] Magnification-, Minification- und Mipmap-Filter sind unabhängig  
    voneinander konfigurierbar.
- [x] Anisotropie ist über die Graphics-Konfiguration anforderbar.
- [x] Die Konfiguration unterstützt die Kombination von Minification-  
    und Mipmap-Filter zu bilinearer bzw. trilinearer Filterung.
- [x] Die aktuelle Konfiguration wurde praktisch ausprobiert; Mipmaps  
    funktionieren sichtbar.

### Derzeitige Einschränkungen / noch zu verifizieren

- \(\~\) Der vollständige reguläre `TextureLoader`-Pfad muss  
    abschließend geprüft werden: Die ursprüngliche Analyse fand dort  
    `mipLevels = 1`; die neue Konfiguration muss nachweislich bis zur  
    Image-Erzeugung und Mipmap-Generierung durchgereicht werden.
- [ ] Verhalten bei nicht unterstützten Formaten eindeutig definieren  
    und testen: verständlicher Fehler oder kontrollierter Fallback auf  
    ein Mip-Level.
- [ ] Sicherstellen, dass Image View und Sampler die tatsächlich  
    vorhandene Mip-Kette korrekt nutzen.
- [ ] Prüfen, ob synchroner Upload bei vielen Texturen zu Lade-Spitzen  
    führt; noch keine asynchrone Upload-Architektur vorwegnehmen.
- [ ] Anisotropie-Limits und Fallbacks auf Geräten ohne entsprechende  
    Unterstützung praktisch verifizieren.
- [ ] Prüfen, ob Sampler-Konfiguration und Materialzuordnung mehrere  
    Sampler für dieselbe Textur ermöglichen.
- [ ] Eine automatische Texture-Atlas-Pipeline ist noch nicht  
    vorhanden.
- [ ] Atlas-Padding, Edge-Dilation und eine Strategie für mip-sichere  
    Atlas-Regionen fehlen.
- [ ] Der untersuchte Vulkan-Image-Pfad belegt derzeit keine  
    vollständige Texture-Array-Infrastruktur.

**Grundsatz:** Kein grundlegender Neubau der Textur-Infrastruktur ist  
erforderlich. Die vorhandenen Fähigkeiten sollen gezielt erweitert und  
über den normalen Asset-/Materialpfad nutzbar gemacht werden.

---

## 2. Architekturziele

### Zuständigkeiten

---

Bereich Verantwortung

---

TKE.Graphics Generische Image- und  
Sampler-Fähigkeiten,  
GPU-Ressourcen, Vulkan-Validierung

TKE.Assets / Texture-System Textur-Ladeoptionen, Mipmap-Policy,  
Upload und Asset-Lebenszyklus

TKE.API Öffentliche, backend-neutrale  
Konfiguration und Verträge

CyA Konkrete Filterprofile,  
Content-Regeln, Atlas- und  
LOD-Strategie

## Mods / Resource Packs Nur ausdrücklich erlaubte visuelle  
Overrides

### Wichtige Trennungen

- [x] Gameplay-Solidität ist nicht dasselbe wie visuelle Opazität.
- [x] Opazität ist nicht dasselbe wie Face Occlusion.
- [x] Texture Filtering ist nicht dasselbe wie Mipmap-Generierung.
- [x] Texture Mipmaps reduzieren Textur-Aliasing; geometrische LODs  
    reduzieren die geometrische Komplexität.
- [x] LOD-Auswahl und -Übergänge sind zunächst eine  
    CyA-/World-Rendering-Entscheidung. TKE stellt nur die dafür  
    benötigten generischen Rendering-Fähigkeiten bereit.
- [x] TKE bleibt generisch; CyA-spezifische Content-Regeln und Profile  
    gehören nach CyA.

---

## 3. Phase A -- Mipmap-Unterstützung im regulären Asset-Pfad

**Priorität: Hoch**

### Aufgaben

- \(\~\) Bestehenden `TextureLoader`- und `TextureManager`-Pfad  
    vollständig nachvollziehen.
- \(\~\) Eine Mipmap-Policy definieren. Die aktuelle Konfiguration  
    verwendet `mipmap_strength` mit einer Begrenzung der nutzbaren  
    Mipmap-Stufen; explizite Policies wie `None`, `Generate` und  
    gegebenenfalls `Provided` sind noch zu prüfen.
- \(\~\) Den Asset-Ladepfad so erweitern bzw. verifizieren, dass die  
    konfigurierte Mipmap-Stärke die passende Mip-Level-Anzahl anfordert.
- [x] Vorhandene `GraphicsImageDescriptor.GetMaximumMipLevels`-Logik  
    wiederverwenden.
- [x] Vorhandene Vulkan-GPU-Blit-Generierung wiederverwenden, statt  
    einen zweiten Mipmap-Generator einzuführen.
- [ ] Verhalten bei nicht unterstützten Formaten eindeutig definieren:  
    verständlicher Fehler oder kontrollierter Fallback auf ein  
    Mip-Level.
- [ ] Sicherstellen, dass Image View und Sampler die tatsächlich  
    vorhandene Mip-Kette korrekt nutzen.
- [ ] Prüfen, ob synchroner Upload bei vielen Texturen zu Lade-Spitzen  
    führt; noch keine asynchrone Upload-Architektur vorwegnehmen.
- [ ] Tests für 1×1-, kleine, nicht quadratische und typische  
    Blocktexturen ergänzen.

### Akzeptanzkriterien

- \(\~\) Eine normale CyA-Textur kann über den regulären Asset-Pfad  
    mit Mipmaps geladen werden; die vollständige Durchgängigkeit der  
    konfigurierten Policy muss noch verifiziert werden.
- [x] Die Mipmap-Generierung wird über den vorhandenen GPU-Blit-Pfad  
    ausgeführt.
- [ ] Texturen ohne Mipmaps funktionieren weiterhin und sind getestet.
- [ ] Nicht unterstützte Formate führen zu einem kontrollierten,  
    dokumentierten Verhalten.

---

## 4. Phase B -- Sampler-Konfiguration erweitern

**Priorität: Hoch**

### Aufgaben

- [x] Die bestehende Sampler-Abstraktion als Grundlage verwenden,  
    statt parallel eine neue aufzubauen.
- [x] Minification- und Magnification-Filter getrennt konfigurierbar  
    machen.
- [x] Mipmap-Filtermodus unabhängig vom normalen Texture Filter  
    modellieren.
- [ ] Address Modes generisch konfigurierbar machen (z. B. Repeat,  
    Clamp-to-Edge).
- [x] Anisotropie über die Graphics-Konfiguration anforderbar machen.
- \(\~\) Gerätefeature und `maxSamplerAnisotropy` validieren; die  
    Geräteabfrage und interne Begrenzung sind vorhanden, der  
    vollständige Weg von der Konfiguration bis zum effektiven  
    Sampler-Wert muss noch verifiziert werden.
- [ ] Definiertes Fallback für Geräte ohne Anisotropie-Unterstützung  
    praktisch testen und dokumentieren.
- [ ] Prüfen, ob Sampler zur Texturressource oder zur  
    Material-/Texturbindung gehören sollen.
- [ ] Mehrfachverwendung derselben Textur mit unterschiedlichen  
    Samplern berücksichtigen.
- [ ] Bestehende Fence-basierte Sampler-Ersetzung und verzögerte  
    Ressourcenfreigabe im neuen Konfigurationspfad verifizieren.
- [ ] API-Namen und Defaults so wählen, dass sie backend-neutral  
    bleiben und keine Vulkan-Begriffe nach außen leaken.

### Aktuelle Konfiguration

Die folgenden Einstellungen sind in CyA bereits vorhanden:

```
[graphics]
mipmap_strength = 4
mipmap_filter = "Linear"
anisotropy = 4
magnification_filter = "Nearest"
minification_filter = "Linear"
```

Die Werte sind ein aktuelles Testprofil, keine zwingenden globalen  
Defaults für alle Texturen.

### Filterkombinationen

---

Minification Mipmap Ergebnis

---

Linear Nearest Bilinear Filtering

Linear Linear Trilinear Filtering

Nearest Nearest Nearest Sampling  
innerhalb einer  
ausgewählten  
Mipmap-Stufe

## Nearest Linear Nearest Sampling  
innerhalb der Stufe,  
lineare Überblendung  
zwischen Mipmap-Stufen

- [x] Die getrennten Einstellungen ermöglichen unterschiedliche  
    Filterkombinationen.
- [x] Bilinear und Trilinear sind als resultierende Kombinationen  
    dokumentiert.
- [x] Magnification bleibt unabhängig von der  
    Minification-/Mipmap-Kombination.

### Akzeptanzkriterien

- [x] Nearest und Linear bleiben verfügbar.
- [x] Trilineare Filterung ist über die Kombination aus linearer  
    Minification und linearem Mipmap-Modus konfigurierbar, sofern eine  
    Mipmap-Kette vorhanden ist.
- \(\~\) Anisotropie kann über die reguläre Konfiguration angefordert  
    werden; die vollständige API-/Materialdurchreichung ist noch zu  
    verifizieren.
- \(\~\) Geräte-Limits und fehlende Features werden im vorhandenen  
    Vulkan-Pfad berücksichtigt; Fallback-Verhalten noch praktisch  
    testen.
- [ ] Bestehende Inhalte behalten ohne explizite Konfiguration ihr  
    definiertes Verhalten; Regressionstest ergänzen.

---

## 5. Phase C -- Material- und CyA-Filterprofile

**Priorität: Hoch**

### Aufgaben

- [ ] Entscheiden, ob Sampler-Profile pro Material, pro Textur-Slot  
    oder pro Texturbindung gelten.
- [ ] Generische Referenz auf eine Sampler-Konfiguration im  
    Material-/Binding-System ermöglichen.
- [ ] Konkrete Profile in CyA definieren, nicht in TKE fest  
    verdrahten.
- [ ] Filterprofile deklarativ aus Content laden können, sofern das  
    bestehende Content-System dafür geeignet ist.
- [ ] Erlaubte Texture-Pack-Overrides klar festlegen.
- [ ] Gameplay-Eigenschaften wie `solid`, `collision`, `hardness` und  
    Gameplay-Occlusion vor Texture-Pack-Overrides schützen.
- [ ] Defaults und Fallbacks dokumentieren.

### Mögliche Profil-Beispiele

Die folgenden Werte sind Zielbeispiele, keine bereits implementierte  
API:

Profil Min/Mag Mipmap Anisotropie

---

PixelArt Nearest Nearest oder aus 1×  
WorldTexture Linear Linear bis 16×, geräteabhängig  
UI abhängig von UI-Art meist aus 1×  
Vegetation Linear Linear geräteabhängig

### Akzeptanzkriterien

- [ ] CyA kann für unterschiedliche Materialgruppen verschiedene  
    Filterprofile verwenden.
- [ ] Eine Textur kann bei Bedarf von mehreren Materialien mit  
    unterschiedlichen Samplern genutzt werden.
- [ ] Texture Packs können nur ausdrücklich freigegebene visuelle  
    Einstellungen verändern.
- [ ] TKE enthält keine CyA-spezifischen Profilnamen oder  
    Gameplay-Regeln.

---

## 6. Phase D -- Visuelle und technische Verifikation

**Priorität: Hoch**

### Testszene

- [ ] Eine große, texturierte Bodenfläche mit flachem Blickwinkel.
- [ ] Blockflächen in Nah-, Mittel- und Fernbereich.
- [ ] Wiederholte Texturmuster mit klar erkennbaren Details.
- [ ] Texturen mit transparenten bzw. Cutout-Bereichen.
- [ ] Eine Szene mit mehreren Materialgruppen.

### Vergleiche

- [ ] Nearest ohne Mipmaps.
- [ ] Linear ohne Mipmaps.
- [ ] Linear mit Mipmaps und linearem Mipmap-Modus (trilinear).
- [ ] Trilinear mit Anisotropie.
- [ ] Unterschiedliche Anisotropie-Werte auf unterstützten Geräten.

### Prüfen

- [ ] Flimmern in der Ferne.
- [ ] Sichtbare Übergänge zwischen Mipmap-Stufen.
- [ ] Schärfe bei schrägen Oberflächen.
- [ ] Transparenz-/Alpha-Artefakte.
- [ ] GPU-Speicherbedarf und Ladezeit.
- [ ] Verhalten bei fehlender Anisotropie-Unterstützung.

**Ergebnis:** Eine reproduzierbare Testszene und dokumentierte  
Entscheidung für CyAs Standardprofile.

---

## 7. Phase E -- Texture Atlas / Texture Arrays

**Priorität: Mittel -- nach einem stabilen Einzeltextur-Pfad**

### Vorarbeit

- [ ] Reale Content-Gruppen und Materialgruppen aus CyA erfassen.
- [ ] Festlegen, welche Texturen gemeinsam gebatcht werden können.
- [ ] Prüfen, welche Texturen unterschiedliche Größen, Formate,  
    Alpha-Modi oder Filterprofile benötigen.
- [ ] Atlas-Seiten, Texture Arrays und einzelne Texturen anhand dieser  
    Gruppen vergleichen.

### Atlas-Generator

- [ ] Deterministische Textur-Erkennung und Sortierung definieren.
- [ ] Texture-Atlas-Packalgorithmus auswählen.
- [ ] UV-Rechtecke pro Atlas-Region erzeugen und als Metadaten  
    bereitstellen.
- [ ] Padding/Gutters zwischen Regionen einplanen.
- [ ] Edge-Dilation für Randpixel und transparente Texturen  
    untersuchen und implementieren.
- [ ] Mipmap-Erzeugung so gestalten, dass benachbarte Regionen nicht  
    ineinander bluten.
- [ ] Nutzbare Mipmap-Tiefe je Atlas-Layout untersuchen.
- [ ] Verhalten bei sehr kleinen Regionen und tiefen Mipmap-Stufen  
    testen.
- [ ] Mehrere Atlas-Seiten bei Kapazitätsgrenzen unterstützen.
- [ ] Nicht geeignete Texturen als eigenständige Ressourcen oder in  
    separaten Gruppen belassen.

### Bereits festgelegte Anforderungen

- [x] Block Atlas ist als erste Atlas-Kategorie vorgesehen.
- [x] Weitere Kategorien wie `item`, `entity` und `gui` sind als  
    spätere Erweiterungen vorgesehen.
- [x] Padding und Edge Dilation sind als Maßnahmen gegen Texture  
    Bleeding identifiziert.
- [x] Die Mipmap-Erzeugung muss Atlas-Grenzen berücksichtigen;  
    globales Downsampling ohne Schutz der Regionen ist nicht  
    ausreichend.

### Texture Arrays evaluieren

- [ ] Prüfen, welche Image-/View-/Descriptor-/Shader-Erweiterungen in  
    TKE nötig wären.
- [ ] Anforderungen an identische Layer-Abmessungen und Formate  
    berücksichtigen.
- [ ] Speicherverbrauch durch vereinheitlichte Layer-Größen bewerten.
- [ ] Batching-Vorteile gegenüber Atlas-Seiten messen.
- [ ] Entscheiden, ob Arrays für bestimmte Materialgruppen besser  
    geeignet sind.

### Akzeptanzkriterien

- [ ] Keine sichtbaren Farb- oder Alpha-Leaks zwischen Atlas-Regionen  
    in relevanten Mipmap-Stufen.
- [ ] UV-Metadaten bleiben nach einem reproduzierbaren Build stabil.
- [ ] Atlas-Seiten und Einzeltexturen können gemeinsam genutzt werden.
- [ ] Die Entscheidung Atlas vs. Array basiert auf Messungen und  
    Content-Anforderungen, nicht auf einer pauschalen Regel.

---

## 8. Phase F -- Hot Reload für Texturen und visuelle Ressourcen

**Priorität: Mittel**

### Aufgaben

- [x] Grundprinzip des sicheren Ressourcenwechsels festgelegt: neue  
    Ressourcen vorbereiten und erst nach erfolgreicher Fertigstellung  
    aktivieren.
- [x] Alte Ressourcen bis zum sicheren GPU-Austausch behalten.
- [x] Bei Fehlern die bisherige gültige Ressource aktiv lassen.
- [ ] Asset-Änderungen im Entwicklungsmodus erkennen.
- [ ] Einen expliziten Reload-Pfad für Texturen vorsehen.
- [ ] Mipmap-Kette und Atlas-Metadaten bei Änderungen neu erzeugen.
- [ ] GPU-Ressourcen kontrolliert auf dem zuständigen Render-/GPU-Pfad  
    austauschen.
- [ ] Abhängigkeiten nachverfolgen: Textur → Material →  
    Modell/Block-Renderdaten → betroffene Chunk-Meshes, falls  
    erforderlich.
- [ ] Ressourcenlebensdauer und Fence-/Queue-Synchronisation  
    berücksichtigen.
- [ ] Einen Entwicklungsbefehl zum erneuten Laden anbieten.

### Akzeptanzkriterium

- [ ] Eine Textur kann während laufendem CyA geändert und neu geladen  
    werden, ohne das Spiel neu zu starten oder ungültige GPU-Ressourcen  
    zu verwenden.

---

## 9. Phase G -- Geometrische LOD-Skalierung

**Priorität: Mittel bis langfristig -- separates Vorhaben**

Mipmaps und geometrische LODs lösen unterschiedliche Probleme. Mipmaps  
reduzieren die Texturdetails abhängig von der Bildschirmgröße;  
geometrische LODs reduzieren die Anzahl bzw. Komplexität der  
dargestellten Geometrie.

Die vorhandene Mipmap-Arbeit ist eine gute Grundlage für die visuelle  
Qualität, implementiert aber noch kein geometrisches LOD-System.

### Zielbild

CyA soll später mehrere Detailstufen für geeignete Weltobjekte und  
Geometrie verwenden können. Die Auswahl soll abhängig von Entfernung,  
Bildschirmgröße und Sichtbarkeit erfolgen, nicht allein über starre  
Welt-Distanzwerte.

### Aufgaben -- Grundlagen

- [ ] LOD-Anwendungsfälle festlegen: Chunk-Meshes, Vegetation, große  
    Objekte und ggf. entfernte Weltbereiche.
- [x] Zwischen geometrischem LOD, Texture Mipmapping und  
    Chunk-/World-Streaming unterscheiden.
- [ ] Ein generisches, messbares LOD-Kriterium auswählen, z. B.  
    Screen-Space Error oder projizierte Größe.
- [ ] Hysterese bzw. stabile Übergänge vorsehen, damit LOD-Stufen  
    nicht flackern.
- [ ] Übergänge zwischen LOD-Stufen untersuchen: abrupter Wechsel,  
    Dithering, Cross-Fade oder Geometrie-Übergänge.
- [ ] Sichtbarkeit und Frustum Culling in die LOD-Auswahl einbeziehen.
- [ ] LOD-Budgets und Zielwerte anhand einer repräsentativen Szene  
    messen.

### Chunk-LOD -- gesondert untersuchen

- [ ] Anforderungen an benachbarte Chunks mit unterschiedlichen  
    LOD-Stufen analysieren.
- [ ] Risse und T-Junctions an Chunk-Grenzen verhindern.
- [ ] Übergangsgeometrie oder kompatible Randauflösungen untersuchen.
- [ ] Streaming und Verfügbarkeit entfernter Chunk-Daten  
    berücksichtigen.
- [ ] Zusammenspiel mit späterem Greedy Meshing prüfen.

### Vegetations-LOD

- [ ] Dichte Vegetation in mehreren Detailstufen darstellen.
- [ ] Nahbereich: vollständige Geometrie und ggf. Windanimation.
- [ ] Mittelbereich: vereinfachte Cluster/Impostor-Ansätze evaluieren.
- [ ] Fernbereich: stark reduzierte Darstellung oder geeignete  
    Impostors prüfen.
- [ ] Windanimation und Variationen bei vereinfachten Stufen  
    konsistent halten.
- [ ] Übergänge und Pop-in in Bewegung testen.

### Akzeptanzkriterien für einen späteren LOD-Meilenstein

- [ ] LOD-Auswahl basiert auf einem nachvollziehbaren visuellen  
    Kriterium.
- [ ] Keine auffälligen Wechsel oder Risse an Übergängen.
- [ ] CPU-/GPU-Kosten und Dreiecks-/Instanzzahlen werden vor und nach  
    LOD verglichen.
- [ ] LOD verbessert die Leistung in einer definierten Testszene  
    messbar.
- [ ] TKE stellt nur generische Rendering-Bausteine bereit; CyA  
    entscheidet über Welt- und Content-Regeln.

---

## 10. Neue Roadmap-Erweiterung -- Resource Discovery & Definition Generation

**Priorität: Hoch -- vor bzw. zusammen mit dem Ausbau des  
Modding-/Content-Systems**

### Ziel

CyA soll neue native oder gemoddete Ressourcen selbstständig erkennen  
und fehlende Standarddefinitionen deterministisch erzeugen. Eine KI soll  
nicht für jeden neuen Block JSON-Dateien schreiben müssen.

Beispiel: Ein Modder fügt eine neue Blocktextur hinzu. CyA erkennt die  
Ressource, identifiziert ihren Typ und erzeugt auf Basis definierter  
Regeln passende Standarddefinitionen für Block, Modell, Texturzuordnung  
und Blockstates.

### Geplante Pipeline

1. Resource Discovery -- neue Ressourcen und Assets erkennen.
2. Classification -- Ressourcentyp, Namespace und vorhandene Dateien  
    bestimmen.
3. Definition Generation -- fehlende Standarddefinitionen erzeugen.
4. Validation -- generierte Definitionen gegen Schema und  
    Content-Regeln prüfen.
5. Registry Integration -- gültige Ressourcen registrieren und dem  
    Spiel verfügbar machen.

### Aufgaben

- [ ] Unterstützte Ressourcenquellen und Asset-Verzeichnisstruktur  
    festlegen.
- [ ] Native und gemoddete Ressourcen zuverlässig erkennen.
- [ ] Regeln zur Klassifizierung von Ressourcen definieren.
- [ ] Festlegen, welche Informationen aus Dateinamen, Verzeichnissen  
    und Metadaten abgeleitet werden dürfen.
- [ ] Generator für Standard-Blockdefinitionen entwerfen.
- [ ] Generator für Standard-Modelldefinitionen entwerfen.
- [ ] Generator für Texturzuordnungen und Atlas-Metadaten entwerfen.
- [ ] Generator für Standard-Blockstates entwerfen.
- [ ] Generierte Definitionen validieren, bevor sie registriert  
    werden.
- [ ] Generierte Definitionen von manuell erstellten bzw. angepassten  
    Definitionen trennen.
- [ ] Überschreibungs-, Update- und Migrationsregeln festlegen, damit  
    manuelle Anpassungen nicht verloren gehen.
- [ ] Deterministische Ergebnisse und nachvollziehbare Diagnosen  
    sicherstellen.
- [ ] Fehlerhafte oder unvollständige Ressourcen mit verständlichen  
    Meldungen behandeln.
- [ ] Mod-Konflikte, doppelte IDs und ungültige Abhängigkeiten  
    behandeln.

### Architekturregeln

- Der Generator ist ein deterministisches Spiel-/Content-System, keine  
    KI-Funktion.
- Die Registry registriert nur validierte Definitionen.
- Generierte Dateien dürfen manuelle Änderungen nicht unbemerkt  
    überschreiben.
- TKE stellt generische Asset- und Ressourcenmechanismen bereit; CyA  
    besitzt die Block-, Modell- und Blockstate-Regeln.
- Fehlende Informationen müssen durch dokumentierte Defaults oder  
    explizite Diagnosen behandelt werden. Der Generator darf keine  
    beliebigen Gameplay-Eigenschaften erraten.

### Akzeptanzkriterien

- [ ] Eine neue, gültige Blockressource kann ohne manuell geschriebene  
    JSON-Dateien erkannt und mit Standarddefinitionen versehen werden.
- [ ] Generierte Definitionen sind reproduzierbar.
- [ ] Manuelle Anpassungen bleiben bei erneuter Erkennung erhalten.
- [ ] Fehlerhafte Ressourcen werden nicht stillschweigend als gültige  
    Blöcke registriert.
- [ ] Native und gemoddete Ressourcen verwenden dieselbe  
    nachvollziehbare Pipeline.

---

## 11. Zukunft -- Block Families und automatische Varianten

**Priorität: Langfristig -- auf Basis eines stabilen Block- und  
Komponentenmodells**

### Zielbild

Ein Basisblock wie `stone` kann gemeinsame Eigenschaften an Varianten  
weitergeben. Je nach unterstützten Fähigkeiten und expliziter  
Konfiguration können daraus Varianten wie Slabs, Stairs und Walls  
entstehen.

Beispiel:

```
cya:stone
    ├── cya:stone_slab
    ├── cya:stone_stairs
    └── cya:stone_wall
```

### Aufgaben

- [ ] Konzept für Block Families entwerfen.
- [ ] Zwischen gemeinsamer Definition, Komponenten und spezialisierten  
    Varianten unterscheiden.
- [ ] Vererbung bzw. Komposition gemeinsamer Material- und  
    Blockeigenschaften festlegen.
- [ ] Definieren, welche Eigenschaften Varianten übernehmen dürfen.
- [ ] Spezialisierte Geometrie, Collision Shapes und  
    Platzierungsregeln für Slabs, Stairs und Walls vorsehen.
- [ ] Festlegen, welche Varianten automatisch erzeugt werden dürfen.
- [ ] Moddern erlauben, automatische Varianten gezielt zu deaktivieren  
    oder anzupassen.
- [ ] IDs, Rezepte, Drops und Inventarverhalten der Varianten  
    definieren.

**Wichtig:** Varianten dürfen nicht blind aus `IBlock` kopiert werden.  
Unterschiedliche Geometrie und Gameplay-Regeln benötigen explizite  
Komponenten bzw. spezialisierte Definitionen.

---

## 12. Neue Roadmap-Erweiterung -- Inventar, HUD und Overlays

**Priorität: Früh einplanen -- vor dem großen World-/Chunk-Ausbau**

### Ziel

CyA benötigt frühzeitig grundlegende Spielnavigation und  
Debug-Werkzeuge. Diese Systeme sollen nicht erst nach dem Aufbau der  
großen Welt entstehen.

### Aufgaben

- [ ] Anforderungen und Zuständigkeiten zwischen TKE.UI und CyA  
    festlegen.
- [ ] HUD-Grundstruktur entwerfen.
- [ ] Hotbar implementieren.
- [ ] Item-Datenmodell und Item-Registrierung definieren.
- [ ] Inventar mit Item-Slots und Stapelregeln implementieren.
- [ ] Inventar-Interaktionen und Drag-and-drop entwerfen.
- [ ] Pause-Menü und grundlegende Navigation bereitstellen.
- [ ] Graphics-/Gameplay-Einstellungen über die UI zugänglich machen.
- [ ] Debug Overlay mit FPS, Frame-Time und Renderer-Informationen  
    ergänzen.
- [ ] Chunk-Koordinaten, Weltposition und Chunk-Status im Debug  
    Overlay vorsehen.
- [ ] Spätere Resource-/Mod-Verwaltung in der UI berücksichtigen.

### Architekturregeln

- TKE.UI stellt generische UI-Fähigkeiten bereit.
- CyA definiert Spiel-HUD, Inventar, Hotbar und Navigation.
- Item- und Inventardaten dürfen nicht an konkrete UI-Widgets  
    gekoppelt werden.
- Debug-Informationen sollen über definierte Diagnoseschnittstellen  
    bereitgestellt werden.

---

## 13. Neue Roadmap-Erweiterung -- World- und Chunk-System (Zieljahr 2027)

**Priorität: Sehr hoch -- eigenes großes Entwicklungsprojekt**

### Ziel

Die Grundlagen für eine skalierbare, persistente und performante  
Voxelwelt schaffen.

### Aufgabenbereiche

#### Chunk-Verwaltung und Streaming

- [ ] Chunk-Datenmodell und Lebenszyklus definieren.
- [ ] Chunk-Koordinaten und Weltkoordinaten mit `long`-Unterstützung  
    berücksichtigen.
- [ ] Chunk-Laden und -Entladen planen.
- [ ] Asynchrone Weltgenerierung und Datenbereitstellung entwerfen.
- [ ] Priorisierung nach Spielerposition und Sichtbarkeit vorsehen.
- [ ] Speicherbudgets und Backpressure definieren.

#### Meshing und Rendering

- [ ] Bestehenden Chunk-Mesh-Aufbau in die Zielarchitektur einordnen.
- [ ] Greedy Meshing evaluieren und implementieren, sofern es zum  
    Datenmodell passt.
- [ ] Materialgruppen und Atlas-Seiten im Chunk-Mesh berücksichtigen.
- [ ] Frustum Culling und Sichtbarkeitsverwaltung integrieren.
- [ ] Upload und Austausch von Chunk-Meshes GPU-sicher organisieren.
- [ ] CPU- und GPU-Kosten mit reproduzierbaren Szenen messen.

#### World Persistence

- [ ] Format für persistente Chunk-Daten entwerfen.
- [ ] Ressourcen-IDs statt flüchtiger Runtime-IDs speichern.
- [ ] Weltveränderungen und generierte Ausgangsdaten voneinander  
    trennen.
- [ ] Versionierung und Migration von Weltdaten vorsehen.
- [ ] Speichern und Laden unter Last testen.

#### Geometrische LODs

- [ ] Chunk-LOD-Anforderungen mit Streaming und Meshing abstimmen.
- [ ] Übergänge zwischen benachbarten LOD-Stufen untersuchen.
- [ ] Risse und T-Junctions verhindern.
- [ ] Vegetations-LOD separat planen.
- [ ] LOD anhand messbarer visueller Kriterien auswählen.

### Akzeptanzkriterien

- [ ] Chunks können priorisiert geladen, generiert und entladen  
    werden.
- [ ] Weltkoordinaten funktionieren über große Distanzen.
- [ ] Chunk-Meshes können ohne ungültige GPU-Ressourcennutzung  
    ausgetauscht werden.
- [ ] Weltveränderungen bleiben nach Speichern und erneutem Laden  
    erhalten.
- [ ] Performance wird anhand definierter Testwelten gemessen.

---

## 14. Empfohlene Reihenfolge

1. \(\~\) Mipmap-Policy im Asset-Pfad aktivieren und den vollständigen  
    Pfad verifizieren.
2. \(\~\) Sampler-Konfiguration erweitern und Hardware-Fallbacks  
    abschließend testen.
3. [ ] Material-/CyA-Profile integrieren und Defaults festlegen.
4. [ ] Visuelle Testszene aufbauen und Qualität/Performance  
    vergleichen.
5. [ ] Atlas-Strategie anhand realer Content-Gruppen auswählen und  
    mip-sicher implementieren.
6. [ ] Resource Discovery & Definition Generation entwerfen und  
    implementieren.
7. [ ] Inventar, HUD und Debug Overlays als frühe  
    Gameplay-Infrastruktur aufbauen.
8. [ ] Texture Hot Reload für den Entwicklungsworkflow ergänzen.
9. [ ] Block Families und automatische Varianten auf Basis eines  
    stabilen Blockmodells umsetzen.
10. [ ] World-/Chunk-System als großes Entwicklungsprojekt für 2027  
    umsetzen.
11. [ ] Geometrische LODs als eigenes Design- und  
    Implementierungsvorhaben starten.

---

## 15. Nicht-Ziele für die ersten Meilensteine

Folgende Punkte sollen nicht unkontrolliert in die ersten  
Implementierungen hineinrutschen:

- Kein kompletter Umbau des Texture- oder Asset-Systems.
- Kein Compute-Shader-Mipmap-Generator, solange GPU-Blits den Bedarf  
    erfüllen.
- Kein universeller Mega-Atlas für alle Texturen.
- Keine Texture Arrays ohne belegten Bedarf und vorherige  
    Architekturprüfung.
- Kein geometrisches LOD-System im Mipmap-Meilenstein.
- Kein global erzwungenes Filtering für sämtliche Texturen.
- Keine CyA-Gameplay-Regeln in TKE.
- Keine unnötige Änderung bestehender Inhalte oder Defaults.
- Keine KI als notwendige Instanz für die Erzeugung regulärer  
    Standard-JSON-Definitionen.
- Keine automatische Überschreibung manuell angepasster  
    Content-Definitionen.

---

## 16. Definition of Done -- erster Texture-Filtering-Meilenstein

Der erste Meilenstein gilt als abgeschlossen, wenn:

- \(\~\) Der reguläre `TextureLoader` kann Mipmaps über die  
    Konfiguration anfordern; der vollständige Durchlauf muss noch  
    verifiziert werden.
- [x] Mipmaps werden über den bestehenden GPU-Blit-Pfad generiert.
- [x] Trilineares Filtering ist über die reguläre Konfiguration  
    nutzbar, sofern eine Mipmap-Kette vorhanden ist.
- \(\~\) Anisotropie kann angefordert und geräteabhängig begrenzt bzw.  
    deaktiviert werden; Fallbacks noch testen.
- [ ] CyA kann unterschiedliche Filterprofile für passende  
    Materialgruppen verwenden.
- [x] Nearest-/Pixel-Art-Texturen bleiben über die getrennten  
    Filtereinstellungen kontrollierbar.
- [ ] Tests decken Mipmap-Kette, Sampler-Konfiguration und Fallbacks  
    ab.
- \(\~\) Die Bildqualität wurde praktisch geprüft; eine  
    reproduzierbare Testszene fehlt noch.
- [ ] Keine unnötigen Architektur- oder Content-Refactorings wurden  
    eingeschleust.

---

## 17. Arbeitsregeln für die spätere Umsetzung

1. Vor jeder Kategorie zuerst den Ist-Zustand der betroffenen Dateien  
    prüfen.
2. Kleine, klar abgegrenzte Implementierungsschritte bevorzugen.
3. Bestehende APIs und GPU-Pfade erweitern, sofern sie geeignet sind.
4. TKE generisch halten und CyA-spezifische Profile in CyA definieren.
5. Tests und Build nach jedem abgeschlossenen Schritt ausführen.
6. Keine nicht angeforderten Refactorings oder Dateilöschungen.
7. Geänderte Dateien, neue APIs, Tests und bekannte Einschränkungen am  
    Ende dokumentieren.
8. Bei Architekturentscheidungen Alternativen und deren konkrete  
    Vor-/Nachteile nennen, bevor eine größere Struktur eingeführt wird.
9. Generierte Content-Definitionen deterministisch erzeugen und  
    manuelle Anpassungen schützen.
10. UI-Datenmodelle von konkreten UI-Widgets trennen.
11. Große World-/Chunk-Änderungen in eigenständige, überprüfbare  
    Meilensteine aufteilen.

**Leitgedanke:** Die vorhandene Textur-Infrastruktur vollständig nutzbar  
machen, danach Atlas und Resource Generation auf einer stabilen  
Content-Pipeline aufbauen. Inventar und Navigation früh ergänzen. Das  
World-/Chunk-System und geometrische LODs folgen als eigenständige,  
messbare Entwicklungsprojekte.