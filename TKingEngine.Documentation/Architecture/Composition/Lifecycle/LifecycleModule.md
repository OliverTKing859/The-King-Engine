# 📜 Definition des Engine Composition Modul-Lebenszyklus

Der Lifecycle beschreibt die **exakte Reihenfolge**, in der Module erstellt, verbunden, validiert und ausgeführt werden.

Jede Phase hat eine klare Verantwortung und darf keine Aufgaben aus anderen Phasen übernehmen.

---

## 🧱 Build

Erstellt alle Module und initialisiert ihre grundlegenden internen Strukturen.

* Keine Abhängigkeiten werden verwendet
* Keine externen Verbindungen werden hergestellt
* Reine Objekt- und Struktur-Erstellung

> 🧠 Ziel: „Module existieren, aber sind noch isoliert“

---

## ⚙️ Config

Liest und wendet modul-spezifische Konfigurationen an.

* Einstellungen aus Config-Dateien oder Defaults werden geladen
* Startparameter werden gesetzt (z. B. Fenstergröße, Flags, Modi)
* Zustand wird vorbereitet, aber noch nicht verbunden

> 🎯 Ziel: „Module wissen, wie sie sich verhalten sollen“

---

## 🔌 Wire

Verbindet alle Module miteinander über den `ModuleContext`.

* Abhängigkeiten werden aufgelöst
* Referenzen werden gesetzt
* Keine Logik wird ausgeführt

> 🧩 Ziel: „Module kennen sich jetzt gegenseitig“

---

## 🔍 Validate

Überprüft die vollständige Konsistenz des Systems nach dem Wiring.

* Prüft fehlende Abhängigkeiten
* Validiert initialisierte Referenzen
* Stellt sicher, dass das System startbereit ist

> 🛡️ Ziel: „Alles ist korrekt verdrahtet und stabil“

---

## 🚀 Activate

Initialisiert systemnahe oder hardwareabhängige Ressourcen.

* GPU wird initialisiert
* Fenster / Device Handles werden erstellt
* Native Ressourcen werden reserviert

> ⚡ Ziel: „Das System wird technisch startbereit gemacht“

---

## 🎮 Runtime

Der aktive Laufzeitmodus der Engine.

* Update-, Render- und Event-Callbacks werden registriert
* Module nehmen am Engine-Loop teil
* Gameplay- und Systemlogik läuft aktiv

> 🔥 Ziel: „Die Engine lebt und simuliert“

---

## 🧹 Dispose

Zerstört alle Module und gibt Ressourcen frei.

* Reihenfolge: umgekehrt zur Initialisierung
* Native Ressourcen werden freigegeben
* Managed Ressourcen werden sauber entsorgt

> 💀 Ziel: „Sauberer Shutdown ohne Speicherlecks“
