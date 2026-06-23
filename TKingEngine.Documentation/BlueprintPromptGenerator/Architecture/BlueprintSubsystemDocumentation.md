# 📘 `'Subsystem Name' Dokumentation — Stil- & Strukturvorgabe`

## 🤖 AI-Anweisungen

Füge Dokumentation nur hinzu, wenn sie Wartbarkeit, Lesbarkeit oder das Architekturverständnis verbessert.

Die Dokumentation muss grundsätzlich auf Deutsch verfasst werden.

### Sprachregeln

Die Erklärungstexte, Beschreibungen und Architekturhinweise werden auf Deutsch geschrieben.

Technische Bezeichner bleiben unverändert in ihrer Originalschreibweise:

* Klassen (`EngineFrameLifecycle`)
* Interfaces (`IFrameLifecycle`)
* Enums (`FrameState`)
* Structs (`FrameContext`)
* Namespaces (`TKingEngine.Core.Frame`)
* Systemnamen (`RenderSystem`, `InputSystem`)
* Subsystemnamen (`Frame Lifecycle Subsystem`)
* Methoden (`BeginFrame()`, `EndFrame()`)
* Properties (`FrameId`, `DeltaTime`)
* Technische APIs und Bibliotheken (`Silk.NET`, `OpenGL`, `Vulkan`)

#### Beispiel

Gut:

> Das `EngineFrameLifecycle` verwaltet den Frame-Zähler und erzeugt pro Frame einen `FrameContext`.

Nicht erwünscht:

> Das EngineFrameLebenszyklus verwaltet den Rahmen-Zähler.

Verwende prägnante technische Erklärungen anstelle langer beschreibender Texte.

---

## 🎨 ✨ Regeln für Visualisierung & Lesbarkeit (WICHTIG)

Diese Regeln definieren das **Erscheinungsbild der Dokumentation**.

Sie sind für alle generierten Subsystem-Dokumentationen verpflichtend.

### 🧠 Regeln für strukturelle Klarheit

* Verwende kurze Absätze (max. 3–5 Zeilen pro Block)
* Bevorzuge Aufzählungen gegenüber langen Textblöcken
* Nutze konsistente Abschnittsabstände (`---`)
* Vermeide Textwände
* Ein Gedanke pro Absatz

---

### 🎭 Emoji-System (semantisch, nicht dekorativ)

Verwende Emojis funktional, nicht zufällig:

| Typ                        | Emoji | Verwendung                       |
| -------------------------- | ----- | -------------------------------- |
| Kernkonzept                | 🧠    | Logik, Architektur, Begründung   |
| System                     | ⚙️    | Engine-Systeme, Runtime          |
| Daten                      | 📦    | Ein- und Ausgaben                |
| Ablauf                     | 🔄    | Pipelines, Ausführung            |
| Verantwortung              | 🎯    | Zuständigkeiten                  |
| Nicht-Zuständigkeit        | 🚫    | Ausgeschlossene Bereiche         |
| Performance                | 🚀    | Optimierungen                    |
| Rendering / Visualisierung | 🎨    | Grafik, Rendering                |
| Zeit                       | ⏱️    | Timing, Simulation               |
| Warnung / Einschränkung    | ⚠️    | Limitationen                     |
| Abhängigkeit               | 🔗    | Interne / externe Abhängigkeiten |

👉 Regel:

Keine Emoji-Flut. Ein Emoji pro Abschnitt oder Konzept genügt.

---

### 🧩 Regeln für Abschnittstitel

Titel sollen immer aussagekräftig sein.

Bevorzugt:

* `## 🧠 Zusammenfassung`
* `## 🎯 Verantwortlichkeiten`
* `## 🔄 Pipeline`

Vermeiden:

* „Übersicht“
* „Sonstiges“
* „Info“

---

## 🧩 Klassenübersicht des Subsystems

Welche Klassen zu diesem Subsystem gehören.

#### Beispiel

* Class 1
* Class 2
* Interface 1
* Enum 1

---

## 🧠 Zusammenfassung

Gib einen kurzen technischen Überblick über das Subsystem.

Erkläre:

* den Hauptzweck
* warum es existiert
* welches Engine-Problem es löst

👉 Kurz und gut lesbar halten.

---

## 🎯 Verantwortlichkeiten

Beschreibe die exakten Aufgaben des Subsystems.

#### Beispiele

* Zustandsverwaltung
* Event-Routing
* Lifecycle-Orchestrierung
* Eingabeverarbeitung
* Rendering-Koordination

---

### 🚫 Nicht-Verantwortlichkeiten

Beschreibe explizit, was das Subsystem nicht übernimmt.

Dies ist wichtig für klare Architekturgrenzen.

#### Beispiele

* besitzt keine Rendering-Ressourcen
* führt keine Physiksimulation aus
* verwaltet keine Speicherlebenszyklen
* enthält keine Gameplay-Logik

---

## 📦 Ein- / Ausgaben

### 📥 Eingaben

Beschreibe alle eingehenden Daten, Events oder Abhängigkeiten.

#### Beispiele

* Benutzereingaben
* Engine-Events
* DeltaTime
* Window-Callbacks
* Gerätezustände

---

### 📤 Ausgaben

Beschreibe, was das Subsystem erzeugt.

#### Beispiele

* verarbeitete Input-Aktionen
* Lifecycle-Events
* Render-Kommandos
* aktualisierte Zustands-Snapshots

---

## 🔄 Pipeline

Nur für mehrstufige Ausführungssysteme verwenden.

Beschreibe die Ausführungsreihenfolge Schritt für Schritt.

#### Beispiel

* Geräte abfragen
* Zustandsübergänge analysieren
* Action Maps verarbeiten
* Events verteilen

##### Optional

* Fehlerbehandlung
* Lifecycle-Reihenfolge
* Threading-Hinweise

---

## 🔗 Abhängigkeiten

Liste interne und externe Abhängigkeiten auf.

#### Beispiele

* Silk.NET
* OpenGL
* EventBus
* InputRegistry
* EngineLifecycle

---

## 🧠 Hinweise

Optionaler Bereich für Architekturdetails:

* Performance-Aspekte 🚀
* Threading-Annahmen 🧵
* Besitzverhältnisse 📦
* Dispose-Verhalten 🧨
* Sonderfälle ⚠️

👉 Nur verwenden, wenn es echten Mehrwert bietet.

---

## 💡 Designphilosophie (SEHR WICHTIG)

Jede Subsystem-Dokumentation sollte diesem Grundsatz folgen:

> „Erkläre, was es tut, was es nicht tut und wie es in das Gehirn der Engine passt.“

Nicht dokumentieren:

* Implementierungsdetails
* Code-Duplikate
* unnötige Theorie

---

## 🔥 Zielwirkung

Wenn diese Regeln korrekt angewendet werden, wird die Dokumentation:

* leichter scanbar 👀
* schneller verständlich ⚡
* visuell klar strukturiert 🧩
* mental weniger anstrengend 🧠
* eher ein „Engine-Bibel“-Nachschlagewerk als eine trockene Spezifikation
