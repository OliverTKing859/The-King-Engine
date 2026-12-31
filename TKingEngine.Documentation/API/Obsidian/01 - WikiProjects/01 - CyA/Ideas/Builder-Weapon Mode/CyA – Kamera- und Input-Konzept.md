> **Status:** Designidee  
> **Systembereich:** Gameplay / Camera / Input  
> **Ziel:** Vertraute Gaming-Konventionen nutzen, um eine intuitive Steuerung für Builder Mode und Weapon Mode zu schaffen.

---

## 1. Grundidee

CreateYourAdventure (CyA) kombiniert zwei unterschiedliche Gameplay-Philosophien: den kreativen Builder Mode und den kampforientierten Weapon Mode.

Anstatt ein vollständig neues Kamera- und Input-System zu erfinden, orientiert sich CyA an etablierten Steuerungskonventionen aus Minecraft, Shootern und MMORPGs.

Die Spieler sollen auf bereits erlernte und tief verankerte Gaming-Gewohnheiten zurückgreifen können.

**Die grundlegende Designentscheidung lautet:**

- **Builder Mode:** Minecraft-ähnliche Kamera- und Input-Regeln.
    
- **Weapon Mode:** MMO-ähnliche Kamera- und Input-Regeln.
    

Die Steuerung soll sich abhängig vom Gameplay-Modus natürlich und vertraut anfühlen.

---

## 2. Builder Mode – Minecraft-Konventionen

Der Builder Mode orientiert sich an der bekannten Steuerung von Minecraft.

### Kamera

- First-Person ist die Standardperspektive.
    
- Third-Person ist optional verfügbar.
    
- Die Kamera bleibt präzise und kontrolliert.
    
- Das Crosshair dient als primärer Orientierungspunkt für Blockauswahl, Platzierung und Interaktion.
    

### Input

- Mouse Wheel: Hotbar wechseln.
    
- Crosshair: Zielerfassung für Blockauswahl und Platzierung.
    
- Keine zusätzliche QuickCam-Taste erforderlich.
    

### Designziel

Der Builder Mode soll ein vertrautes, präzises und direktes Baugefühl vermitteln.

Der Spieler soll sich auf Konstruktion, Interaktion und die Gestaltung der Spielwelt konzentrieren können.

---

## 3. Weapon Mode – MMO-Konventionen

Der Weapon Mode orientiert sich an etablierten MMORPG-Steuerungskonventionen, beispielsweise aus Guild Wars 2.

### Kamera

- Third-Person ist die bevorzugte Perspektive.
    
- Die Kamera bietet eine freiere Navigation.
    
- Ein größerer Kameraabstand ist möglich.
    
- Ein Cursor-Modus ermöglicht die freie Kameranavigation und gezielte Interaktion mit der Umgebung.
    
- Das Crosshair beziehungsweise der Zielpunkt kann abhängig vom Kameramodus leicht dynamisch positioniert werden.
    

### Input

- Die Steuerung orientiert sich an typischen MMO-Kameraregeln.
    
- Der Cursor-Modus ermöglicht die freie Kamerabewegung.
    
- Die Hotbar- und Weapon-Selection-Steuerung wird entsprechend dem Kampfsystem ausgelegt.
    

### Designziel

Der Weapon Mode soll eine bessere Übersicht über Kampfgeschehen, Gegner und die Umgebung ermöglichen.

Insbesondere bei Bosskämpfen sollen folgende Mechaniken besser wahrnehmbar sein:

- AoE-Angriffe
    
- Shockwaves
    
- Bodenwellen
    
- Flächenangriffe
    
- Boss-Telegraphen
    
- Positionsmechaniken
    
- Raid-Encounter-Mechaniken
    

Die Kamera soll dem Spieler ermöglichen, schnell auf Gefahren und Veränderungen der Arena zu reagieren.

---

## 4. Perspektivenabhängiges Kameraverhalten

Die Kameraregeln sollen nicht ausschließlich an den Gameplay-Modus gebunden sein.

Die gewählte Perspektive kann ebenfalls bestimmen, welche Steuerungskonvention verwendet wird.

|Gameplay-Modus|Perspektive|Kamerakonvention|
|---|---|---|
|Builder Mode|First-Person|Minecraft / Shooter|
|Builder Mode|Third-Person|Minecraft|
|Weapon Mode|First-Person|Shooter|
|Weapon Mode|Third-Person|MMO|
|Raid Encounter|Third-Person|MMO, optional automatisch aktiviert|

Dadurch bleibt CyA flexibel.

Ein Spieler kann beispielsweise im Weapon Mode weiterhin First-Person verwenden, ohne auf eine grundsätzlich vertraute Shooter-Steuerung verzichten zu müssen.

---

## 5. Raid-Encounter-Kamera

Für Raid-Encounter kann eine optionale automatische Aktivierung des MMO-Kameraverhaltens vorgesehen werden.

### Idee

Beim Eintritt in einen Raid-Encounter wird die Kamera automatisch auf ein MMO-orientiertes Verhalten umgestellt, sofern der Spieler diese Funktion aktiviert hat.

Dies kann insbesondere bei komplexen Bossmechaniken Vorteile bieten:

- Größere Sichtweite des Kampfgeschehens.
    
- Bessere Übersicht über die Arena.
    
- Frühzeitige Wahrnehmung von Flächenangriffen.
    
- Verbesserte räumliche Orientierung.
    
- Schnellere Reaktion auf Positionsmechaniken.
    

Die automatische Aktivierung ist optional und soll die individuelle Kontrolle des Spielers nicht unnötig einschränken.

---

## 6. Verzicht auf QuickCam als Pflichtsystem

Ein separates QuickCam-System, beispielsweise über `ALT + Mouse Wheel`, ist nach aktuellem Designstand nicht erforderlich.

Die grundlegende Kamerasteuerung ergibt sich aus dem jeweiligen Gameplay-Modus und der gewählten Perspektive.

Dadurch werden zusätzliche Sonderkombinationen reduziert.

Ein optionales QuickCam-System kann zu einem späteren Zeitpunkt erneut betrachtet werden, sofern ein konkreter Gameplay-Bedarf besteht.

---

## 7. Designprinzipien

Das Kamera- und Input-Konzept folgt diesen Prinzipien:

1. **Vertrautheit vor Neuerfindung**  
    CyA nutzt etablierte Steuerungskonventionen aus bekannten Genres.
    
2. **Modusabhängige Interaktionsphilosophie**  
    Builder Mode und Weapon Mode besitzen unterschiedliche Kameraschwerpunkte.
    
3. **Minimierung unnötiger Sondertasten**  
    Die Steuerung soll ohne zusätzliche Pflichtkombinationen verständlich bleiben.
    
4. **Perspektivenfreiheit**  
    First-Person und Third-Person sollen grundsätzlich möglich bleiben.
    
5. **Kampfmechaniken müssen lesbar sein**  
    Die Kamera unterstützt die Wahrnehmung und Reaktion auf Bossmechaniken.
    
6. **Spielerische Gewohnheiten respektieren**  
    Spieler sollen auf ihre Erfahrungen aus Minecraft, Shootern und MMORPGs zurückgreifen können.
    

---

## 8. Zusammenfassung

CyA verbindet die präzise, blockorientierte Kamerasteuerung des Builder Modes mit der übersichtsorientierten Kameranavigation des Weapon Modes.

Die Steuerung soll nicht künstlich neu erfunden werden. Stattdessen nutzt CyA bestehende Gaming-Konventionen, um eine intuitive und zugängliche Spielerfahrung zu ermöglichen.

**Builder Mode = Präzision und Konstruktion.**

**Weapon Mode = Übersicht, Positionierung und Kampf.**

Diese Designentscheidung bildet eine wichtige Grundlage für das zukünftige Kamera-, Input- und Boss-Encounter-System von CreateYourAdventure.