---
Datum: 26.07.2026
Siehe auch:
  - "[[EngineBootstrapper]]"
tags:
  - Core
  - Documentation
  - Engine
  - Event
  - TKE
---

# 🎆 Event-Bus System

Das `EngineEventBus`-System stellt einen synchronen, entkoppelten Publish/Subscribe-Nachrichtenmechanismus innerhalb der TKingEngine bereit, der Werttypen (`struct`) als Event-Payloads verwendet, um Speicherallokationen auf dem Heap und GC-Druck zu minimieren.

## 🏗️ Architektur

### ❓ Wo befindet sich diese Klasse?

- **Engine Layer**: `Abstractions` / `Core`
    

- **Namespace**: `TKingEngine.Abstractions.Core.Event` (`IEventBus`) / `TKingEngine.Core.Events` (`EngineEventBus`)
    

### ❓ Warum existiert diese Klasse?

Die Klasse existiert als leichtgewichtiger Pub/Sub-Event-Bus, um eine entkoppelte Kommunikation zwischen unabhängigen Engine-Modulen zu ermöglichen, ohne direkte physikalische Abhängigkeiten herzustellen. Die Verwendung von Werttypen reduziert Allokationen für Event-Payloads. Die interne Dispatch-Struktur kann jedoch weiterhin verwaltete Speicheroperationen ausführen.

### ❓ Welche Beziehungen hat die Klasse zu anderen Klassen?

- **Verträge / Schnittstellen**:
    
    - `IEventBus` – *Schnittstelle für den Pub/Sub-Nachrichtenmechanismus.*
        


- **Klasseneigenschaften**:
    
    - `sealed` (Kann nicht vererbt werden).
        

### ❓ Warum wurde diese Architektur entschieden?

Die Architektur wurde gewählt, um eine lose Kopplung zwischen Systemen zu gewährleisten und den Speicherverbrauch zu optimieren.

**Gründe für das Design:**

- **Entkopplung:** Module kommunizieren über Event-Typen statt über direkte Modulreferenzen.
- **Performance & GC-Optimierung:** Einschränkung der Events auf `struct`, um Unnecessary-Heap-Allokationen in hochfrequenten Aufrufloops zu vermeiden.
- **Iterationssicherheit:** Beim Invoken von Handlern wird ein lokales Array-Snapshot erstellt (`list.ToArray()`), damit Modifikationen an den Abonnements während der Event-Abarbeitung nicht zu Laufzeitfehlern führen.

### ❓ Fehlerverhalten?

Im bereitgestellten Quellcode ist keine explizite Fehlerbehandlung (z. B. `try-catch`) enthalten. Weder Exceptions innerhalb von Handler-Delegates noch Fehler bei Aufrufen werden abgefangen; sie werden direkt an den Aufrufer weitergegeben.

---

## ⚙️ Funktionsmechanismus

### ❓ Wie funktioniert die Klasse?

Der `EventBus` verwaltet eine interne Zuordnungstabelle (`Dictionary<Type, object> handlers`), in der Event-Typen (`Type`) auf typentsprechende Listen von Handlern (`List<Action<T>>`) abgebildet werden.

### ❓ Welche Prozesse führt sie aus?

1. **Subscribe:** Prüft, ob für den Typ `T` bereits eine Liste existiert; falls nicht, wird eine neue `List<Action<T>>` angelegt. Fügt den übergebenen `handler` hinzu, sofern dieser nicht bereits enthalten ist.
    
2. **Publish:** Liest die Handler-Liste für den Typ `T` aus. Falls vorhanden, wird ein Array-Snapshot (`list.ToArray()`) erstellt und anschließend sequentiell über alle Handler iteriert und das `eventData`-Struct übergeben.
    
3. **Unsubscribe:** Entfernt den übergebenen `handler` aus der Liste für den Typ `T`. Sinkt die Anzahl der Handler auf `0`, wird der Eintrag für diesen Typ aus dem Dictionary gelöscht.
    
4. **Clear:** Leert das gesamte Dictionary und entfernt alle registrierten Abonnements.

- **Was darf sie nicht tätigen?**: Nicht im Quellcode definiert.
    

- **Macht sie für eine andere Klasse Aufgaben oder für sich?**: Sie stellt eine zentrale Infrastruktur-Dienstleistung zur Nachrichtenweiterleitung für das Gesamtsystem bereit.
    

### ❓ Welche Verantwortungen besitzt die Klasse?

- **Verantwortlich für**:
    
    - Verwalten von Event-Abonnements basierend auf `struct`-Typen.
        
    - Synchrones Zustellen von Events an registrierte Empfänger.
        
    - Bereinigen leerer Typ-Einträge im Dictionary beim Abmelden des letzten Handlers.
        
    - Bereitstellen einer Methode (`Clear`) zum Entfernen aller Handler.
        

- **Ausdrücklich nicht verantwortlich für**:
    
    - Asynchrone oder thread-sichere Nachrichtenverarbeitung.
        
    - Behandlung von Exceptions innerhalb der aufgerufenen Handler-Delegates.
        

### ❓ Welche IO-Daten (Input & Output) fließen durch?

- **Input**:
    
    - `Action<T> handler` in `Subscribe<T>()` und `Unsubscribe<T>()`.
        
    - `T eventData` in `Publish<T>()`.
        


- **Output**:
    
    - Keine direkten Rückgabewerte (`void`).
        


- **Datenfluss**: Event-Payloads (`T eventData`) fließen beim Aufruf von `Publish<T>()` in den EventBus hinein und werden an die registrierten Callback-Delegates (`Action<T>`) weitergeleitet.
    

---

## ⚠️ Verhalten

### ❓ Welches Thread-Verhalten besteht?

* **Not Thread-Safe**. Nicht explizit im Quellcode dokumentiert.
    

### ❓ Hat es besondere Performance Regeln?

- `Publish` erzeugt bei jedem Aufruf ein lokales Array-Snapshot (`list.ToArray()`), um Iterationssicherheit während der Ausführung zu garantieren.
    
- Durch die Restriktion auf `struct` als Event-Payloads werden Heap-Allokationen beim Übergeben der Event-Daten vermieden.
    

### ❓ Gibt es bestimmte Vorraussetzungen?

- Event-Payloads müssen Werttypen sein (`where T : struct`).
    

### ❓ Welche Garantien bzw. Invarianten gelten?

- **Garantie**: Keine Mehrfachregistrierung desselben Handler-Delegates für denselben Event-Typ (`if (!list.Contains(handler))`).
    
- **Garantie**: Sichere Iteration bei `Publish`, selbst wenn während des Durchlaufs Abonnements geändert werden (durch Erstellung eines Snapshots).
    

---

## 🩷 Cycle

Der `EventBus` besitzt keinen eigenen Lebenszyklus, wird jedoch innerhalb laufender Engine-Phasen verwendet.

- Typischer Ablauf:
    
    1. Ein Subsystem erzeugt ein Event.
        
    2. Der `EventBus` verteilt dieses synchron.
        
    3. Registrierte Systeme reagieren sofort.
        
    4. Die Engine setzt ihren aktuellen Lifecycle fort.
        

---

## 🐍 Pipeline

Nicht relevant.

---

## 📂 Verweise

### ❓ Wie sieht die Verbindung der Klasse zu anderen Daten/Komponenten aus?

```mermaid
graph TD

ModuleA[Window System]
ModuleB[Renderer]
ModuleC[Input System]

Bus[EngineEventBus]

Interface[IEngineEventBus]

Registry[Dictionary<Type, object>]

ModuleA -->|Publish Event| Bus
Bus --> Registry

Registry --> Subscribers[List<Action<T>>]

Subscribers --> ModuleB
Subscribers --> ModuleC

Interface -.-> Bus

```

- **Interfaces**:
    
    - `IEventBus`
        

- **Klassen**:
    
    - `EngineEventBus`
        