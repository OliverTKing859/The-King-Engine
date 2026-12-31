---
Datum: 26.07.2026
Aktualisiert: 14.12.2026
Siehe auch:
  - "[[Engine Architektur]]"
  - "[[Engine Emoji Vokabular]]"
  - "[[Engine Lifecycle]]"
  - "[[Engine Module Lifecycle]]"
  - "[[Engine Schichtensystem]]"
  - "[[Engine Threading]]"
  - "[[XML Formatierung]]"
  - "[[XML Referenz]]"
tags:
  - Documentation
  - Engine
  - TKE
  - Module
  - Threading
Architektur: "6.0"
---

# 🧵 Engine Threading

Die **TKingEngine** verteilt ihre Arbeit auf **vier Ausführungskontexte**. Seit Architektur 6.0 sind neben dem Plattform-Kontext drei weitere Kontexte etabliert: **Game**, **Render** und **Worker**. Jeder Kontext besitzt eine klare Verantwortung, einen Eigentümer und definierte Übergabepunkte.

Dieses Dokument beschreibt zwei Dinge:

1. 🧠 **Das Threading-Modell der Engine** – Kontexte, Zuständigkeiten, Übergaben, Worker-Pool.
2. 📜 **Der Threading-Dokumentationsstandard** – wie Thread-Eigenschaften in Code- und Markdown-Dokumentation gekennzeichnet werden.

---

# 🧠 1. Threading-Modell

## 🎯 Grundprinzip

> **Engine-Arbeit läuft dort, wo ihre Ressourcen leben.**

Die Engine führt nicht alle Arbeit auf einem Thread aus. Native Plattformkontakte, Simulation, Darstellung und Hintergrundarbeit sind getrennt. Arbeit wird an den zuständigen Kontext **übergeben**, nicht von jedem Kontext ausgeführt.

Damit bleibt der native Fensterbetrieb unabhängig von der Dauer der Engine-Arbeit, und die Darstellung unabhängig von der Simulation.

---

## 🧭 Die vier Kontexte

| Kontext | Rolle | Eigentum | Verantwortung |
|---|---|---|---|
| 🪟 **Platform** | `Platform` | exklusiv | Native Fensterbetrieb, Fenster- und Resize-Ereignisse, Eingabeabholung, Plattformkommandos, Start und Abbau der Engine. |
| 🎮 **Game** | `Game` | exklusiv | Zeitfortschritt, Eingabeauswertung, Simulation, deterministische Schritte, Vorbereitung des darzustellenden Zustands. |
| 🖥️ **Render** | `Render` | exklusiv | GPU-Ressourcen, Kommandoaufbau, Swapchain-Betrieb, Präsentation, Freigabe von GPU-Ressourcen. |
| ⚙️ **Worker** | `Worker` | **nicht exklusiv** | Hintergrundarbeit, die Laufzeit nicht blockieren darf. Mehrere Threads derselben Rolle. |

```mermaid
flowchart LR
    Platform["🪟 Platform-Kontext<br/>nativer Fensterbetrieb"]
    Game["🎮 Game-Kontext<br/>Simulation & Zeit"]
    Render["🖥️ Render-Kontext<br/>Darstellung & GPU"]
    Worker["⚙️ Worker-Kontext<br/>Hintergrundarbeit"]

    Platform -->|"Eingabe · Fensterzustand · Aufträge"| Game
    Game -->|"vorbereiteter Frame-Zustand"| Render
    Platform -->|"Darstellungsänderungen"| Render
    Worker -->|"Ergebnisse"| Game
    Game -->|"Aufträge"| Worker
```

---

## 🪟 2. Platform-Kontext

Der Plattform-Kontext ist **kein zusätzlicher Thread**. Er ist der Thread, der die Engine startet, und wird beim Eintritt in den Runtime-Betrieb als Plattform-Kontext registriert.

**Er führt keine Simulation und kein Rendering aus.** Seine Aufgaben:

* 🪟 nativen Fensterbetrieb betreiben
* 🎆 Fenster-, Resize- und Close-Ereignisse entgegennehmen
* ⚙️ Plattformkommandos abarbeiten
* 🎮 Eingabegeräte abholen und an den Game-Kontext übergeben
* 📐 Änderungen des Darstellungskontextes an den Render-Kontext übergeben
* 🚀 Start und Abbau der Engine koordinieren

Der Plattform-Kontext ist der **einzige Koordinator des Lifecycles**. Aktivierung, Runtime-Registrierung und der gesamte Abbau laufen in diesem Kontext.

> ⛔ **Nur Platform-Kontext.** Komposition, Aktivierung, Runtime-Registrierung und Modulabbau sind ausschließlich hier gültig.

---

## 🎮 3. Game-Kontext

Der Game-Kontext ist ein eigener, vom Plattform-Kontext erzeugter Thread. Er ist der **Herzschlag der Simulation**.

**Verantwortungen:**

* ⏱️ Zeitfortschritt und Zeitzustand – die Zeit gehört diesem Kontext und darf nur hier gelesen und fortgeschrieben werden
* 🎮 Eingabeauswertung und Eingabezustand
* 🔄 Simulationsphasen: vorbereitende Phase, variable Simulation, deterministische Schritte, Nachbearbeitung
* 🧩 Ausführungsaufträge, die das Spiel oder ein Modul in den Simulationstakt legen
* 🛠️ Übernahme von Konfigurations- und Fenster-Einstellungsänderungen
* 📦 Entgegennahme von Worker-Ergebnissen
* 🎨 Vorbereitung des darzustellenden Zustands am Ende des Simulationstakts

Der Game-Kontext läuft in einem **eigenen Takt**, abgeleitet aus der festen Simulationsschrittweite. Die Darstellungsgeschwindigkeit beeinflusst diesen Takt nicht.

**Deterministische Schritte** sind von der variablen Simulation getrennt: Systeme mit festem Zeitschritt laufen in fester Schrittweite und in begrenzter Anzahl pro Simulationstakt.

> ⛔ **Nur Game-Kontext.** Simulationsphasen, Zeitzugriff und die Frame-Vorbereitung sind ausschließlich hier gültig.

---

## 🖥️ 4. Render-Kontext

Der Render-Kontext ist ein eigener, vom Plattform-Kontext erzeugter Thread. Er ist der **Herzschlag der Darstellung** und der einzige Kontext, in dem GPU-Ressourcen existieren.

**Verantwortungen:**

* 🟢 Initialisierung darstellungsgebundener Systeme und GPU-Ressourcen
* 🖥️ Darstellung des zuletzt vorbereiteten Frame-Zustands
* 🧱 Aufbau von Darstellungs-Kommandos und Pipeline-Nutzung
* 🖌️ Präsentation und Swapchain-Betrieb
* 🎆 Anpassung des Darstellungskontextes bei Größenänderung
* 🧹 Freigabe von GPU-Ressourcen

Der Render-Kontext läuft in einem **eigenen Takt**, bestimmt durch die Darstellungsrate. Ist der abgeholte Frame-Zustand nicht neuer als der zuletzt dargestellte, wird die Darstellung übersprungen statt erneut ausgeführt.

**Besitz und Kontext sind getrennt:** Ein Modul kann ein GPU-Ressourcen-System besitzen, die Ressourcen leben aber im Render-Kontext und werden dort freigegeben. Der Plattform-Kontext koordiniert nur die Reihenfolge des Abbaus.

> ⛔ **Nur Render-Kontext.** Darstellung, GPU-Ressourcen und deren Freigabe sind ausschließlich hier gültig.

---

## ⚙️ 5. Worker-Kontext und Worker-Pool

Der Worker-Kontext ist der einzige Kontext, der **nicht exklusiv** ist. Der Worker-Pool betreibt mehrere Threads derselben Rolle.

### 📋 Pool-Verhalten

| Eigenschaft | Verhalten |
|---|---|
| **Anzahl** | bestimmt aus der Prozessorzahl des Hosts, mindestens ein Worker |
| **Auftragsquelle** | Aufträge werden ausschließlich aus dem Game-Kontext übergeben |
| **Ergebnisabholung** | Ergebnisse werden im Game-Kontext entgegengenommen, nicht im Worker |
| **Abbruch** | laufende Aufträge werden beim Shutdown abgebrochen |
| **Fehlerbehandlung** | ein fehlgeschlagener Auftrag wird als Ergebnis gemeldet; der Runtime-Betrieb stirbt nicht |

### 🧩 Zweck

Der Pool dient Arbeit, die den Simulations- oder Darstellungstakt nicht blockieren darf:

* 🧩 Shader-Kompilierung und Shader-Reflexion
* 🛠️ Konfigurationsdatei-Zugriff und Änderungsdienst
* 📦 weitere Hintergrundarbeit, die ein Modul über den Pool anstößt

### 🧠 Architektonische Grenze

> **Worker erzeugen keine Engine-Arbeit.**

Ein Worker produziert Ergebnisse, keine Zustandsänderungen. Die Annahme von Ergebnissen und damit jede Zustandsänderung geschieht im Game-Kontext. Ein Worker darf keine Modulzustände, keine Zeit und keine GPU-Ressourcen anfassen.

---

## 🔗 6. Übergaben zwischen den Kontexten

Arbeit wechselt zwischen Kontexten durch definierte Übergaben, nicht durch direkten Zugriff.

| Übergabe | Von → Nach | Inhalt |
|---|---|---|
| 🎮 **Eingabe** | Platform → Game | native Eingabeereignisse |
| 📐 **Fensterzustand** | Platform → Game | aktuelle Größe und Änderungszähler |
| 🧩 **Aufträge** | beliebig → Game | Ausführungsaufträge für den Simulationstakt |
| 🛠️ **Einstellungen** | Platform → Game | Fenster- und Konfigurationsänderungen |
| 🎨 **Frame-Zustand** | Game → Render | der zuletzt vorbereitete darzustellende Zustand |
| 🖌️ **Darstellungsänderungen** | Platform → Render | neue Darstellungsgröße und Minimierungszustand |
| 📦 **Worker-Ergebnisse** | Worker → Game | abgeschlossene, abgebrochene oder fehlgeschlagene Aufträge |

### 🧭 Frame-Zustand als Kopplungspunkt

Die Simulation **produziert** Zustände, die Darstellung **verbraucht** Zustände. Die Kopplung ist ein aktueller Zustand, kein gepufferter Austausch: der Render-Kontext holt den jeweils neuesten Stand. Damit ist die Darstellung nicht von der Simulationsgeschwindigkeit abhängig, kann aber Zustände überspringen oder wiederholen.

### 🧊 Darstellungsänderungen laufen nicht durch die Simulation

Änderungen des Darstellungskontextes gehen vom Plattform-Kontext direkt in den Render-Kontext. Die Simulation ist an der Anpassung des Darstellungskontextes nicht beteiligt.

---

## 🧱 7. Kontextgebundenheit der Phasen

Jede Lifecycle-Phase ist an ihren Kontext gebunden. Die Engine prüft die Kontextzugehörigkeit, bevor sie Arbeit ausführt.

| Phase | Kontext |
|---|---|
| 🏗️ Komposition und Initialisierung | 🪟 Platform |
| 🟢 Initialisierung plattformgebundener Systeme | 🪟 Platform |
| 🟢 Initialisierung darstellungsgebundener Systeme | 🖥️ Render |
| 🔄 Simulationsphasen | 🎮 Game |
| 🎨 Frame-Vorbereitung | 🎮 Game |
| 🖥️ Darstellung | 🖥️ Render |
| 🧊 Shutdown und Modulabbau | 🪟 Platform |
| 🧹 Freigabe von GPU-Ressourcen | 🖥️ Render |

Ein Verstoß gegen die Kontextgebundenheit wird als **Architekturverstoß erkannt**, nicht still toleriert. Die Engine behandelt ihn als Fehler, damit falsche Thread-Nutzung nicht zu undefinierten Zuständen führt.

---

## 🧊 8. Threading beim Abbau

Der Abbau wird vom Plattform-Kontext koordiniert und trennt Ruhigstellung, Betriebsende und Freigabe.

```mermaid
flowchart TD
    P["🪟 Platform: Abbau eingeleitet"]
    Q["🧊 Ruhigstellung der Modulaktivität"]
    G["🎮 Game-Kontext beenden"]
    R["🖥️ Render-Kontext beenden"]
    W["⚙️ Worker-Pool beenden"]
    D["🧹 Freigabe der Besitztümer"]

    P --> Q --> G --> R --> W --> D
```

Die Reihenfolge ist wesentlich:

* **Game vor Render** – die Simulation darf Ressourcen freigeben, während die Darstellung noch einen Frame referenziert.
* **Render beenden, bevor GPU-Besitz freigegeben wird** – GPU-Ressourcen werden im Render-Kontext freigegeben, nicht im Plattform-Kontext.
* **Worker zuletzt** – laufende Aufträge werden abgebrochen, Ergebnisse nicht mehr angenommen.
* **Freigabe nur nach bestätigtem Betriebsende** – ein nicht bestätigter Abbau verhindert die Freigabe-Phase, statt sie zu riskieren.

> ⚠️ **Architektur-Grenze:** Der Render-Kontext darf GPU-Ressourcen nicht freigeben, solange der Game-Kontext noch einen Frame verlässt, der sie referenziert.

---

# 📜 2. Threading-Dokumentationsstandard

> Standardmäßig sind alle Programmelemente der **TKingEngine** **nicht thread-sicher**.

Die Threading-Regeln sind **Engine-universell** und gelten unabhängig davon,

ob die jeweilige Eigenschaft innerhalb einer XML-Dokumentation,

Markdown-Dokumentation oder einer anderen technischen Dokumentation beschrieben wird.

---

## 📜 Regeln

* Alle Programmelemente gelten standardmäßig als **Not Thread-Safe**, sofern die Dokumentation nichts anderes angibt.
    
* **Not Thread-Safe** wird **nicht** explizit in der XML-Dokumentation erwähnt.
    
* Nur **Abweichungen vom Standard** werden dokumentiert.
    
* Thread-Eigenschaften gehören ausschließlich in `<remarks>`, wenn sie für die korrekte Verwendung relevant sind.
    
* Seit Architektur 6.0 wird die Thread-Eigenschaft als **Kontextzugehörigkeit** formuliert, nicht als „Main Thread". Ein Programmelement gehört zu einem Ausführungskontext: 🪟 Platform, 🎮 Game, 🖥️ Render oder ⚙️ Worker.
    

---

## 📋 Zu dokumentierende Ausnahmen

### ⚠️ Einschränkungen & Warnungen

**Wichtiger Warnmarker:** Signalisiert Architektur-Ausnahmen, Thread-Grenzen oder kritische Schichten-Restriktionen.

### ♻️ Thread-Sicher (Thread-Safe)

Signalisiert, dass eine Komponente oder Methode bedenkenlos von mehreren Threads gleichzeitig aufgerufen werden kann.

### ❗ Nicht-Thread-Sicher (Not-Thread-Safe)

Signalisiert, dass eine Komponente oder Methode nicht von mehreren Threads gleichzeitig aufgerufen werden sollte.

### ⛔ Nur Platform-Kontext

**Kritischer Marker:** Signalisiert, dass eine Komponente exklusiv im Plattform-Kontext aufgerufen werden muss.

Der frühere Marker „Nur Haupt-Thread" bezeichnet denselben Kontext: der Thread, der die Engine startet, ist der Plattform-Kontext.

### 🎮 Nur Game-Kontext

Signalisiert, dass eine Komponente exklusiv im Simulationskontext gültig ist.

### 🖥️ Nur Render-Kontext

Signalisiert, dass eine Komponente exklusiv im Darstellungskontext gültig ist, insbesondere GPU-Ressourcen.

### ⚙️ Worker-Kontext (nicht exklusiv)

Signalisiert, dass eine Komponente auf einem Worker-Thread läuft und keine Engine-Zustandsänderungen vornimmt.

### 🔒 Intern Synchronisiert

Kennzeichnet Komponenten, die intern über Locks oder Mutexe selbst für ihre Thread-Sicherheit sorgen.

---

## 🎯 Begründung

Die überwiegende Mehrheit der Engine besteht aus normalen Datenstrukturen und Verwaltungsobjekten, die keine interne Synchronisation besitzen.

Eine explizite Kennzeichnung jeder Klasse als **Not Thread-Safe** würde keinen zusätzlichen Informationsgewinn liefern und die Dokumentation unnötig verlängern.

Stattdessen wird **Not Thread-Safe** als allgemeiner Standard der Engine definiert.

Dokumentiert werden ausschließlich bewusste Abweichungen von diesem Standard.

Die Kontextzugehörigkeit wird dokumentiert, weil sie für die korrekte Verwendung entscheidend ist: ein Programmelement, das im falschen Kontext aufgerufen wird, ist ein Architekturverstoß und kein normaler Laufzeitfehler.

---

## 📂 Verwendung in der XML-Dokumentation

Thread-Eigenschaften werden in der XML-Dokumentation nur dann angegeben,

wenn sie für die korrekte Verwendung eines Programmelements relevant sind.

Die konkrete Platzierung innerhalb einer XML-Dokumentation wird in [[XML Formatierung|XML Formatierung]] beschrieben.

Die Muster für konkrete Programmelemente befinden in [[XML Referenz|XML Referenz]].

---
