# 📡 EventBus Dokumentation

## 🧩 Subsystem-Klassenübersicht

* ⚡ `EventBus` — konkrete, synchrone Publish/Subscribe-Implementierung
* 📜 `IEventBus` — Abstraktion des EventBus-Vertrags

---

## 🧠 Zusammenfassung

Der **EventBus** ist ein leichtgewichtiges, **single-threaded Kommunikationssystem** für die Engine.

Er ermöglicht die Kommunikation zwischen unabhängigen Systemen, ohne direkte Abhängigkeiten aufzubauen.

---

### 🎯 Hauptzweck

* 🔌 Entkopplung von Engine-Systemen
* 📡 Weiterleitung von typisierten Events ohne direkte Referenzen
* 🧠 Ermöglicht lose gekoppelte Architektur zwischen Modulen

---

### 💥 Welches Problem wird gelöst?

Ohne EventBus entstehen:

* ❌ direkte Abhängigkeiten zwischen Systemen (Input → Renderer → Game)
* ❌ schwer wartbare Kopplung
* ❌ unkontrollierte Datenflüsse
* ❌ nicht testbare Systemverbindungen

👉 Der EventBus ersetzt direkte Calls durch **strukturierte Ereignisse**

---

## 🧭 Verantwortlichkeiten

### ✅ Der EventBus ist verantwortlich für:

* 📚 Verwaltung eines typbasierten Handler-Registers
* 📡 Synchrone Ausführung aller Subscriber eines Events
* 🚫 Verhindern von doppelten Registrierungen
* 🧹 Entfernen leerer Handler-Listen nach Unsubscribe
* ⚡ deterministische Event-Weiterleitung

---

### ❌ Nicht verantwortlich für:

* 🧱 Definition von Event-Typen
* ⏳ Event-Pufferung über Frames hinweg
* 🔄 Async / Deferred Execution
* 👤 Lebenszyklus von Subscriber-Systemen
* 🧵 Thread-Synchronisation oder Parallelität

---

## 📥 Eingaben / 📤 Ausgaben

### 📥 Inputs

* 🧩 generische Event-Daten (`T : struct`)
* 🎯 Handler-Delegates (`Action<T>`) registriert durch Systeme

---

### 📤 Outputs

* 📡 synchrone Ausführung aller registrierten Handler
* ⚡ Fire-and-Forget-Verarbeitung (kein Rückgabewert)
* 🧠 deterministische Event-Reihenfolge pro Dispatch

---

## 🔁 Pipeline

```text id="h3k9q1"
1. 📌 Subscribe
   → Handler wird in typbasierter Registry gespeichert

2. 📡 Publish
   → Handlerliste für Typ T wird geladen
   → Snapshot via ToArray() erstellt

3. ⚡ Dispatch
   → Alle Handler werden synchron ausgeführt

4. 🧹 Unsubscribe
   → Handler wird entfernt
   → Leere Listen werden gelöscht
```

---

### 📌 Wichtige Design-Details

* 📸 Snapshot vor Dispatch verhindert Mutation während Ausführung
* ⚠️ Exceptions in Handlern werden nicht abgefangen → sie propagieren nach oben
* 🧠 System bleibt bewusst minimalistisch und deterministisch

---

## 🔗 Abhängigkeiten

| Abhängigkeit                    | Rolle                                     |
| ------------------------------- | ----------------------------------------- |
| 📜 `IEventBus`                  | Abstraktionsvertrag                       |
| 📦 `System.Collections.Generic` | Dictionary + List für Handler-Speicherung |

👉 Keine externen Libraries erforderlich

---

## 🧾 Design Hinweise

* 🧵 EventBus läuft ausschließlich auf dem **Main Thread**
* 🚫 Kein Thread-Safety-Modell implementiert
* ⚡ `Publish<T>` erzeugt pro Aufruf ein `ToArray()` → kurzlebige Heap-Allokation
* 📊 Akzeptabel außerhalb des Hotpaths (z. B. Input, UI, Gameplay Events)
* 🧠 Bei extrem hoher Frequenz (z. B. pro Entity pro Frame) sollte optimiert werden

---

## 🧠 Ownership & Lifecycle

* 🚀 Instanz wird durch `GameStartup.cs` erstellt
* 🔌 via Constructor Injection als `IEventBus` verteilt
* 🧹 beim Engine Shutdown muss `Clear()` aufgerufen werden
  → verhindert Memory-Leaks durch verbleibende Handler-Referenzen

---

## 🧠 Architekturprinzip

> 📡 EventBus = „Kommunikation ohne Wissen“

Systeme wissen nicht:

* wer sendet
* wer empfängt
* wie viele Empfänger existieren

Sie wissen nur:

* 👉 „Dieses Event ist passiert“

---

## 🏛️ Kernidee

> Der EventBus ist kein System-Controller, sondern ein **Nachrichtenverteiler der Engine**
