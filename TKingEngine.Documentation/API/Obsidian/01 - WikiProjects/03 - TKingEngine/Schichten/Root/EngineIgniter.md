---
Datum: 18.12.2026
Aktualisiert: 18.12.2026
Siehe auch:
  - "[[Engine Composition Builder]]"
  - "[[Engine Lifecycle]]"
  - "[[Engine Schichtensystem]]"
  - "[[Engine Keeper]]"
Tags:
  - Documentation
  - Engine
  - TKE
  - Root
Architektur: "7.0"
---

# 🚀 EngineIgniter

## 🧱 1.0 Architektur

| Merkmal | Zuordnung |
|---|---|
| Projekt / Assembly | `TKingEngine.Root` |
| Namespace | `TKingEngine.Root` |
| Datei | `TKingEngine.Root/EngineIgniter.cs` |
| Verträge | `TKingEngine.API.Core.Engine.IEngineStartup`, `IGame`, `GameConfig` |

`EngineIgniter` ist der öffentliche Spieleinstieg der Engine. Er implementiert `IEngineStartup` und bietet `Ignite(IGame, GameConfig?)` als statische Host-API. Er ist kein Engine-Runtime-Container und kein Modul-Registrar.

Der interne `EngineBootstrap` bleibt als schmale Root-Startgrenze bestehen: Er übergibt Spiel und Konfiguration an Composition und führt den zurückgegebenen Runtime-Delegate synchron aus. Er registriert selbst weder Module noch Services.

Root besitzt keine direkten Projektverweise auf `TKingEngine.Modules`, `TKingEngine.Graphics` oder `TKingEngine.Core`. Der Zusammenschluss der konkreten Module und der Core-Runtime beginnt in `TKingEngine.Composition.EngineCompositionBuilder`.

## ⚙️ 2.0 Funktionsmechanismus

`Ignite` validiert die Spiel- und Konfigurationsargumente, normalisiert eine fehlende `GameConfig`, ruft optional `IGameConfigurable.Configure(gameConfig)` auf, erzeugt den Development-Logger und übergibt Spiel und Konfiguration an Composition. Der zurückgegebene Delegate wird synchron ausgeführt; der Aufruf bleibt bis zum Ende des Plattform-Runtime-Loops blockiert.

| Verantwortlich | Nicht verantwortlich |
|---|---|
| `EngineIgniter`: öffentlicher Startvertrag, Spielkonfiguration und Logger-Auswahl | Modulinstanziierung und Modulservice-Registrierung |
| `EngineBootstrap`: Composition-Startdelegate synchron ausführen | konkrete Modul- und Runtime-Komposition |
| Spielseitige Vorabkonfiguration über `IGameConfigurable` | Konfigurationsdateien, Provider-Fallbacks oder Config-Merges |
| Default-Logger-Auswahl | Core-Loop-, Thread- oder Lifecycle-Implementierung |
| Composition-Aufruf und Startdelegate ausführen | Engine-/Game-Instance-Verwaltung und Zustands-Wrapper |

## 🧪 3.0 Verhalten

Der Einstieg ist synchron. Null-Spiel oder Null-Konfiguration beim Instanzvertrag führen zu `ArgumentNullException`; die statische `Ignite`-Methode stellt für `gameConfig` eine Standardkonfiguration bereit. Fehler aus Game-Preconfiguration, Composition oder Runtime werden unverändert an den Host zurückgegeben.

Root hält keine eigenen Modul- oder Runtime-Ressourcen. Shutdown und Ressourcenfreigabe werden von Core-Orchestrator, EngineLoop und den jeweiligen Modulen koordiniert.

## 🔄 4.0 Cycle

```text
Host Main
  → EngineIgniter.Ignite(game, config?)
  → IGameConfigurable.Configure(config), falls implementiert
  → EngineBootstrap.Run(game, config)
  → EngineCompositionBuilder.Build(game, config)
  → loop.Run()
  → Rückkehr nach Window-/Runtime-Shutdown
```

## 🔁 5.0 Pipeline

```mermaid
sequenceDiagram
    participant Host as Game Host
    participant Igniter as EngineIgniter
    participant Bootstrap as EngineBootstrap
    participant Game as IGame
    participant Comp as EngineCompositionBuilder
    participant Runtime as Core EngineLoop

    Host->>Igniter: Ignite(game, config?)
    opt IGameConfigurable
        Igniter->>Game: Configure(gameConfig)
    end
    Igniter->>Bootstrap: Run(game, gameConfig)
    Bootstrap->>Comp: Build(game, gameConfig)
    Comp-->>Bootstrap: run delegate
    Bootstrap->>Runtime: Run()
    Runtime-->>Host: Return after shutdown
```

## 🔗 6.0 Verweise

| Typ | Rolle |
|---|---|
| `IEngineStartup` | öffentlicher Startvertrag in API |
| `EngineLoggingFactory` | Development-Logger-Baseline |
| `EngineBootstrap` | schlanker Root-Handoff in die Composition und Runtime |
| `EngineCompositionBuilder` | Modul- und Runtime-Composition in Composition |
| `IGameConfigurable` | optionale Spielkonfiguration vor Composition |
| `IGameContext` | öffentlicher Spielkontext, implementiert in Core |

