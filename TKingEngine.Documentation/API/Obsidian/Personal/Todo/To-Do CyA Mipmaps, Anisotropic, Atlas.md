import pypandoc, os, textwrap

content = r"""# TKE / CyA – Texture Filtering, Mipmaps & LOD Roadmap

> **Ziel:** Eine belastbare To-do-Liste für die Einführung von Mipmaps, hochwertigem Texture Filtering und einer späteren, skalierbaren LOD-Strategie in TKingEngine (TKE) und CreateYourAdventure (CyA).
>
> **Arbeitsmodus:** Schrittweise umsetzen. Vor jeder Implementierung den betroffenen Bereich analysieren, bestehende Infrastruktur wiederverwenden und Änderungen eng begrenzen. TKE bleibt generisch; spiel- und content-spezifische Entscheidungen gehören nach CyA.

---

## 1. Ausgangslage

Die Analyse vom 14.12.2026 ergab:

### Bereits vorhanden

- `GraphicsImageDescriptor` unterstützt mehrere Mip-Level und kann die maximale Mip-Kettenlänge bestimmen.
- Der Vulkan-Image-Pfad kann Images mit mehreren Mip-Leveln erstellen.
- `VulkanTransferBatch.GenerateMipmaps` generiert Mipmaps über lineare GPU-Blits.
- Erforderliche Image-Layout-Übergänge und Synchronisations-Barriers sind im untersuchten Upload-Pfad vorhanden.
- Die benötigte Formatunterstützung für Mipmap-Blits wird geprüft.
- Vulkan-Gerätefeatures und Limits für anisotropes Filtering werden abgefragt.
- `GraphicsSamplerDescriptor` besitzt intern bereits `MaxAnisotropy`.
- `TextureFilter` bietet aktuell `Nearest` und `Linear`.

### Derzeitige Einschränkungen

- `TextureLoader.Load` fordert im regulären Asset-Pfad nur `mipLevels = 1` an.
- CyA verwendet aktuell ausdrücklich `TextureFilter.Nearest`.
- `Linear` ist nicht automatisch trilinear: Dafür muss zusätzlich eine Mipmap-Kette vorhanden sein.
- Anisotropie ist im internen Sampler-Pfad vorbereitet, aber nicht regulär über die öffentliche API bzw. CyA konfigurierbar.
- Sampler-Konfiguration und Materialzuordnung sind noch eingeschränkt.
- Eine automatische Texture-Atlas-Pipeline ist noch nicht vorhanden.
- Atlas-Padding, Edge-Dilation und eine Strategie für mip-sichere Atlas-Regionen fehlen.
- Der untersuchte Vulkan-Image-Pfad belegt derzeit keine vollständige Texture-Array-Infrastruktur.

**Grundsatz:** Kein grundlegender Neubau der Textur-Infrastruktur ist erforderlich. Die vorhandenen Fähigkeiten sollen gezielt erweitert und über den normalen Asset-/Materialpfad nutzbar gemacht werden.

---

## 2. Architekturziele

### Zuständigkeiten

| Bereich | Verantwortung |
|---|---|
| TKE.Graphics | Generische Image- und Sampler-Fähigkeiten, GPU-Ressourcen, Vulkan-Validierung |
| TKE.Assets / Texture-System | Textur-Ladeoptionen, Mipmap-Policy, Upload und Asset-Lebenszyklus |
| TKE.API | Öffentliche, backend-neutrale Konfiguration und Verträge |
| CyA | Konkrete Filterprofile, Content-Regeln, Atlas- und LOD-Strategie |
| Mods / Resource Packs | Nur ausdrücklich erlaubte visuelle Overrides |

### Wichtige Trennungen

- Gameplay-Solidität ist nicht dasselbe wie visuelle Opazität.
- Opazität ist nicht dasselbe wie Face Occlusion.
- Texture Filtering ist nicht dasselbe wie Mipmap-Generierung.
- Texture Mipmaps reduzieren Textur-Aliasing; geometrische LODs reduzieren die geometrische Komplexität.
- LOD-Auswahl und -Übergänge sind zunächst eine CyA-/World-Rendering-Entscheidung. TKE stellt nur die dafür benötigten generischen Rendering-Fähigkeiten bereit.

---

## 3. Phase A – Mipmap-Unterstützung im regulären Asset-Pfad

**Priorität: Hoch**

### Aufgaben

- [ ] Bestehenden `TextureLoader`- und `TextureManager`-Pfad vollständig nachvollziehen.
- [ ] Eine explizite Mipmap-Policy definieren, z. B. `None`, `Generate` und – falls später benötigt – `Provided`.
- [ ] Den Asset-Ladepfad so erweitern, dass bei `Generate` die passende Mip-Level-Anzahl angefordert wird.
- [ ] Vorhandene `GraphicsImageDescriptor.GetMaximumMipLevels`-Logik wiederverwenden.
- [ ] Vorhandene Vulkan-GPU-Blit-Generierung wiederverwenden, statt einen zweiten Mipmap-Generator einzuführen.
- [ ] Verhalten bei nicht unterstützten Formaten eindeutig definieren: verständlicher Fehler oder kontrollierter Fallback auf ein Mip-Level.
- [ ] Sicherstellen, dass Image View und Sampler die tatsächlich vorhandene Mip-Kette korrekt nutzen.
- [ ] Prüfen, ob synchroner Upload bei vielen Texturen zu Lade-Spitzen führt; noch keine asynchrone Upload-Architektur vorwegnehmen.
- [ ] Tests für 1×1-, kleine, nicht quadratische und typische Blocktexturen ergänzen.

### Akzeptanzkriterien

- Eine normale CyA-Textur kann über den regulären Asset-Pfad mit vollständiger Mipmap-Kette geladen werden.
- Die Mipmap-Generierung wird tatsächlich ausgeführt und nicht nur durch einen Sampler-Modus vorgetäuscht.
- Texturen ohne Mipmaps funktionieren weiterhin.
- Nicht unterstützte Formate führen zu einem kontrollierten, dokumentierten Verhalten.

---

## 4. Phase B – Sampler-Konfiguration erweitern

**Priorität: Hoch**

### Aufgaben

- [ ] Die bestehende Sampler-Abstraktion erweitern, nicht parallel neu aufbauen.
- [ ] Minification- und Magnification-Filter getrennt konfigurierbar machen.
- [ ] Mipmap-Filtermodus unabhängig vom normalen Texture Filter modellieren.
- [ ] Address Modes generisch konfigurierbar machen (z. B. Repeat, Clamp-to-Edge).
- [ ] Anisotropie als optionalen Wert bzw. als Profil-Einstellung öffentlich verfügbar machen.
- [ ] Gerätefeature und `maxSamplerAnisotropy` weiterhin validieren.
- [ ] Definiertes Fallback für Geräte ohne Anisotropie-Unterstützung vorsehen.
- [ ] Prüfen, ob Sampler zur Texturressource oder zur Material-/Texturbindung gehören sollen.
- [ ] Mehrfachverwendung derselben Textur mit unterschiedlichen Samplern berücksichtigen.
- [ ] Bestehende Fence-basierte Sampler-Ersetzung und verzögerte Ressourcenfreigabe berücksichtigen.
- [ ] API-Namen und Defaults so wählen, dass sie backend-neutral bleiben und keine Vulkan-Begriffe nach außen leaken.

### Mögliche Profil-Beispiele

Die folgenden Werte sind Zielbeispiele, keine bereits implementierte API:

| Profil | Min/Mag | Mipmap | Anisotropie |
|---|---|---|---:|
| PixelArt | Nearest | Nearest oder aus | 1× |
| WorldTexture | Linear | Linear | bis 16×, geräteabhängig |
| UI | abhängig von UI-Art | meist aus | 1× |
| Vegetation | Linear | Linear | geräteabhängig |

### Akzeptanzkriterien

- Nearest und Linear bleiben verfügbar.
- Trilineare Filterung ist mit vorhandener Mipmap-Kette tatsächlich nutzbar.
- Anisotropie kann über den regulären API-/Materialpfad angefordert werden.
- Geräte-Limits und fehlende Features werden sauber behandelt.
- Bestehende Inhalte behalten ohne explizite Konfiguration ihr definiertes Verhalten.

---

## 5. Phase C – Material- und CyA-Filterprofile

**Priorität: Hoch**

### Aufgaben

- [ ] Entscheiden, ob Sampler-Profile pro Material, pro Textur-Slot oder pro Texturbindung gelten.
- [ ] Generische Referenz auf eine Sampler-Konfiguration im Material-/Binding-System ermöglichen.
- [ ] Konkrete Profile in CyA definieren, nicht in TKE fest verdrahten.
- [ ] Filterprofile deklarativ aus Content laden können, sofern das bestehende Content-System dafür geeignet ist.
- [ ] Erlaubte Texture-Pack-Overrides klar festlegen.
- [ ] Gameplay-Eigenschaften wie `solid`, `collision`, `hardness` und Gameplay-Occlusion vor Texture-Pack-Overrides schützen.
- [ ] Defaults und Fallbacks dokumentieren.

### Akzeptanzkriterien

- CyA kann für unterschiedliche Materialgruppen verschiedene Filterprofile verwenden.
- Eine Textur kann bei Bedarf von mehreren Materialien mit unterschiedlichen Samplern genutzt werden.
- Texture Packs können nur ausdrücklich freigegebene visuelle Einstellungen verändern.
- TKE enthält keine CyA-spezifischen Profilnamen oder Gameplay-Regeln.

---

## 6. Phase D – Visuelle und technische Verifikation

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

**Ergebnis:** Eine reproduzierbare Testszene und dokumentierte Entscheidung für CyAs Standardprofile.

---

## 7. Phase E – Texture Atlas / Texture Arrays

**Priorität: Mittel – erst nach funktionierendem Einzeltextur-Pfad**

### Vorarbeit

- [ ] Reale Content-Gruppen und Materialgruppen aus CyA erfassen.
- [ ] Festlegen, welche Texturen gemeinsam gebatcht werden können.
- [ ] Prüfen, welche Texturen unterschiedliche Größen, Formate, Alpha-Modi oder Filterprofile benötigen.
- [ ] Atlas-Seiten, Texture Arrays und einzelne Texturen anhand dieser Gruppen vergleichen.

### Atlas-Generator

- [ ] Deterministische Textur-Erkennung und Sortierung definieren.
- [ ] Texture-Atlas-Packalgorithmus auswählen.
- [ ] UV-Rechtecke pro Atlas-Region erzeugen und als Metadaten bereitstellen.
- [ ] Padding/Gutters zwischen Regionen einplanen.
- [ ] Edge-Dilation für Randpixel und transparente Texturen untersuchen und implementieren.
- [ ] Mipmap-Erzeugung so gestalten, dass benachbarte Regionen nicht ineinander bluten.
- [ ] Nutzbare Mipmap-Tiefe je Atlas-Layout untersuchen.
- [ ] Verhalten bei sehr kleinen Regionen und tiefen Mipmap-Stufen testen.
- [ ] Mehrere Atlas-Seiten bei Kapazitätsgrenzen unterstützen.
- [ ] Nicht geeignete Texturen als eigenständige Ressourcen oder in separaten Gruppen belassen.

### Texture Arrays evaluieren

- [ ] Prüfen, welche Image-/View-/Descriptor-/Shader-Erweiterungen in TKE nötig wären.
- [ ] Anforderungen an identische Layer-Abmessungen und Formate berücksichtigen.
- [ ] Speicherverbrauch durch vereinheitlichte Layer-Größen bewerten.
- [ ] Batching-Vorteile gegenüber Atlas-Seiten messen.
- [ ] Entscheiden, ob Arrays für bestimmte Materialgruppen besser geeignet sind.

### Akzeptanzkriterien

- Keine sichtbaren Farb- oder Alpha-Leaks zwischen Atlas-Regionen in relevanten Mipmap-Stufen.
- UV-Metadaten bleiben nach einem reproduzierbaren Build stabil.
- Atlas-Seiten und Einzeltexturen können gemeinsam genutzt werden.
- Die Entscheidung Atlas vs. Array basiert auf Messungen und Content-Anforderungen, nicht auf einer pauschalen Regel.

---

## 8. Phase F – Hot Reload für Texturen und visuelle Ressourcen

**Priorität: Mittel**

### Aufgaben

- [ ] Asset-Änderungen im Entwicklungsmodus erkennen.
- [ ] Einen expliziten Reload-Pfad für Texturen vorsehen.
- [ ] Mipmap-Kette und Atlas-Metadaten bei Änderungen neu erzeugen.
- [ ] GPU-Ressourcen kontrolliert auf dem zuständigen Render-/GPU-Pfad austauschen.
- [ ] Abhängigkeiten nachverfolgen: Textur → Material → Modell/Block-Renderdaten → betroffene Chunk-Meshes, falls erforderlich.
- [ ] Bei fehlgeschlagenem Reload die letzte gültige Ressource behalten oder einen definierten Debug-Fallback verwenden.
- [ ] Ressourcenlebensdauer und Fence-/Queue-Synchronisation berücksichtigen.
- [ ] Einen Entwicklungsbefehl zum erneuten Laden anbieten.

### Akzeptanzkriterium

Eine Textur kann während laufendem CyA geändert und neu geladen werden, ohne das Spiel neu zu starten oder ungültige GPU-Ressourcen zu verwenden.

---

## 9. Phase G – Geometrische LOD-Skalierung

**Priorität: Mittel bis langfristig – separates Vorhaben**

Mipmaps und geometrische LODs lösen unterschiedliche Probleme. Mipmaps reduzieren die Texturdetails abhängig von der Bildschirmgröße; geometrische LODs reduzieren die Anzahl bzw. Komplexität der dargestellten Geometrie.

Die vorhandene Mipmap-Arbeit ist eine gute Grundlage für die visuelle Qualität, implementiert aber noch kein geometrisches LOD-System.

### Zielbild

CyA soll später mehrere Detailstufen für geeignete Weltobjekte und Geometrie verwenden können. Die Auswahl soll abhängig von Entfernung, Bildschirmgröße und Sichtbarkeit erfolgen, nicht allein über starre Welt-Distanzwerte.

### Aufgaben – Grundlagen

- [ ] LOD-Anwendungsfälle festlegen: Chunk-Meshes, Vegetation, große Objekte und ggf. entfernte Weltbereiche.
- [ ] Zwischen geometrischem LOD, Texture Mipmapping und Chunk-/World-Streaming unterscheiden.
- [ ] Ein generisches, messbares LOD-Kriterium auswählen, z. B. Screen-Space Error oder projizierte Größe.
- [ ] Hysterese bzw. stabile Übergänge vorsehen, damit LOD-Stufen nicht flackern.
- [ ] Übergänge zwischen LOD-Stufen untersuchen: abrupter Wechsel, Dithering, Cross-Fade oder Geometrie-Übergänge.
- [ ] Sichtbarkeit und Frustum Culling in die LOD-Auswahl einbeziehen.
- [ ] LOD-Budgets und Zielwerte anhand einer repräsentativen Szene messen.

### Chunk-LOD – gesondert untersuchen

- [ ] Anforderungen an benachbarte Chunks mit unterschiedlichen LOD-Stufen analysieren.
- [ ] Risse und T-Junctions an Chunk-Grenzen verhindern.
- [ ] Übergangsgeometrie oder kompatible Randauflösungen untersuchen.
- [ ] Streaming und Verfügbarkeit entfernter Chunk-Daten berücksichtigen.
- [ ] Zusammenspiel mit späterem Greedy Meshing prüfen.

### Vegetations-LOD

- [ ] Dichte Vegetation in mehreren Detailstufen darstellen.
- [ ] Nahbereich: vollständige Geometrie und ggf. Windanimation.
- [ ] Mittelbereich: vereinfachte Cluster/Impostor-Ansätze evaluieren.
- [ ] Fernbereich: stark reduzierte Darstellung oder geeignete Impostors prüfen.
- [ ] Windanimation und Variationen bei vereinfachten Stufen konsistent halten.
- [ ] Übergänge und Pop-in in Bewegung testen.

### Akzeptanzkriterien für einen späteren LOD-Meilenstein

- LOD-Auswahl basiert auf einem nachvollziehbaren visuellen Kriterium.
- Keine auffälligen Wechsel oder Risse an Übergängen.
- CPU-/GPU-Kosten und Dreiecks-/Instanzzahlen werden vor und nach LOD verglichen.
- LOD verbessert die Leistung in einer definierten Testszene messbar.
- TKE stellt nur generische Rendering-Bausteine bereit; CyA entscheidet über Welt- und Content-Regeln.

---

## 10. Empfohlene Reihenfolge

1. **Mipmap-Policy im Asset-Pfad** aktivieren und testen.
2. **Sampler-Konfiguration** erweitern: getrennte Filter, Mipmap-Modus, Address Modes, Anisotropie.
3. **Material-/CyA-Profile** integrieren und Defaults festlegen.
4. **Visuelle Testszene** aufbauen und Qualität/Performance vergleichen.
5. **Atlas-Strategie** anhand realer Content-Gruppen auswählen und mip-sicher implementieren.
6. **Texture Hot Reload** für den Entwicklungsworkflow ergänzen.
7. **Geometrische LODs** als eigenes Design- und Implementierungsvorhaben starten.

---

## 11. Nicht-Ziele für den ersten Meilenstein

Folgende Punkte sollen nicht unkontrolliert in die erste Implementierung hineinrutschen:

- Kein kompletter Umbau des Texture- oder Asset-Systems.
- Kein Compute-Shader-Mipmap-Generator, solange GPU-Blits den Bedarf erfüllen.
- Kein universeller Mega-Atlas für alle Texturen.
- Keine Texture Arrays ohne belegten Bedarf und vorherige Architekturprüfung.
- Kein geometrisches LOD-System im Mipmap-Meilenstein.
- Kein global erzwungenes Filtering für sämtliche Texturen.
- Keine CyA-Gameplay-Regeln in TKE.
- Keine unnötige Änderung bestehender Inhalte oder Defaults.

---

## 12. Definition of Done – erster Texture-Filtering-Meilenstein

Der erste Meilenstein gilt als abgeschlossen, wenn:

- [ ] Der reguläre TextureLoader kann Mipmaps anfordern.
- [ ] Mipmaps werden über den bestehenden GPU-Blit-Pfad korrekt generiert.
- [ ] Trilineares Filtering ist über die reguläre Konfiguration nutzbar.
- [ ] Anisotropie kann angefordert und geräteabhängig begrenzt bzw. deaktiviert werden.
- [ ] CyA kann unterschiedliche Filterprofile für passende Materialgruppen verwenden.
- [ ] Bestehende Nearest-/Pixel-Art-Texturen bleiben kontrollierbar.
- [ ] Tests decken Mipmap-Kette, Sampler-Konfiguration und Fallbacks ab.
- [ ] Eine visuelle Testszene bestätigt die Bildqualität.
- [ ] Keine unnötigen Architektur- oder Content-Refactorings wurden eingeschleust.

---

## 13. Arbeitsregeln für die spätere Umsetzung

1. Vor jeder Kategorie zuerst den Ist-Zustand der betroffenen Dateien prüfen.
2. Kleine, klar abgegrenzte Implementierungsschritte bevorzugen.
3. Bestehende APIs und GPU-Pfade erweitern, sofern sie geeignet sind.
4. TKE generisch halten und CyA-spezifische Profile in CyA definieren.
5. Tests und Build nach jedem abgeschlossenen Schritt ausführen.
6. Keine nicht angeforderten Refactorings oder Dateilöschungen.
7. Geänderte Dateien, neue APIs, Tests und bekannte Einschränkungen am Ende dokumentieren.
8. Bei Architekturentscheidungen Alternativen und deren konkrete Vor-/Nachteile nennen, bevor eine größere Struktur eingeführt wird.

**Leitgedanke:** Erst die vorhandene Textur-Infrastruktur vollständig nutzbar machen, dann Atlas und Hot Reload darauf aufbauen. Geometrische LODs folgen als eigenes Vorhaben auf einer messbaren visuellen und technischen Grundlage.
"""

out = "/mnt/data/TKE_CyA_Texture_Filtering_Mipmaps_LOD_TODO.md"
pypandoc.convert_text(content, "md", format="md", outputfile=out, extra_args=["--standalone"])
print(f"Erstellt: {out}\nDateigröße: {os.path.getsize(out):,} Bytes")
