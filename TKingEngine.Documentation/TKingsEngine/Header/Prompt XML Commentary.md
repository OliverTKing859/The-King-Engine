# XML / Commentary Header / Logger

Füge zu den gegebenen Klassen Kommentare, Logger, Summary's.

## Project 
DAS große Voxel-Game in C# 14 / .NET 10 mit Silk.NET.
ZIEL: Eines der besten, stabilsten und performantesten Voxel-Games of all Time.

## Architektur
- Manuelles DI System
- Vier Engine Layer (TKingEngine.Abstraction, TKingEngine.Core, TKingEngine.Infrastructure, TKingEngine.Module)

### Logger Format
```Csharp
Logger.Info("[SYSTEM] [PREFIX + SUBSYSTEM + PHASE] Nachricht");
Logger.Warn("[SYSTEM] [PREFIX + SUBSYSTEM + PHASE] Warnung");
Logger.Error("[SYSTEM] [PREFIX + SUBSYSTEM + PHASE] Fehler");
```
// System immer in Caps: CHUNK, CAMERA, RENDER, TEXTURE

- Falls es wichtige Engine interne Punkte gibt die Wichtig sind 
  für Debugging und austesten ob die Systeme alle untereinander 
  zusammen auch wirklich aufgerufen werden, schreibe Logger.
	- Wenn die Klasse keine Logger im Konstruktor hat
	  Schreibe wie folgt auf:

```Csharp
{
    private readonly ILogger logger;

    public Constructor(ILogger logger)
    {
        this.logger = logger;
    }
}
```

- Wenn ILogger hinzugefügt wird, stelle sicher, dass alle Aufrufe in der Klasse das Feld this.logger nutzen.
- Nutze im Logger immer den passenden System-Tag in CAPS [ENGINE], [LIFECYCLE], [VULKAN], [SYSTEM]
- Kein Spam: Logger-Einträge nur an kritischen Lifecycle-Punkten (Init, Dispose, Error-Handling)
    - Nicht in jedem Frame innerhalb des Render-Loops

## Kommentar Stil
```Csharp
// ══════════════════════════════════════════════════
// ABSCHNITTS-HEADER
// ══════════════════════════════════════════════════
```

```Csharp
// ═══ Einzeiliger Inline-Kommentar
```

## Summary's

- Nutze alle Features die in dieser Methode, Klasse,
  Interfaces, Structs, etc. rein passen

- Nutze `summary's`, `params`, `remark`, `returns`
- Schreibe die Dokumentationen Professionel auf passend dazu was in der Klasse gegeben ist.
- Schreibe die Logger, Kommentare, XML Englisch auf

- Verwende <see craf="..."/> in den Summaries, um Layer-Abhängigkeiten zu verdeutlichen.

