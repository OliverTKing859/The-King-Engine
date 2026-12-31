---
Datum: 24.07.2026
Aktualisiert: 25.07.2026
Siehe auch:
  - "[[Changelog Referenz]]"
tags:
  - Architecture
  - Changelog
---

# 📋 Changelog Architektur

Die **Changelog-Dokumentation** gehört zu den **wichtigsten Dokumentationen** der **TKingEngine**.

Sie dokumentiert nicht nur die technische Entwicklung der Engine, sondern auch ihre fortlaufende Entstehungsgeschichte.
Jeder Changelog-Beitrag beschreibt einen konkreten Entwicklungsschritt und bildet zusammen mit allen vorherigen Einträgen die vollständige Historie des Projekts.

Dadurch entsteht über Jahre hinweg ein nachvollziehbares Entwicklungsprotokoll, das zeigt, **wann**, **warum** und **wie** sich die Architektur verändert hat.

Die Dokumentation dient dabei gleichzeitig als Referenz für **Entwickler** und als Kontext für **LLMs**,
damit zukünftige Changelog-Einträge denselben Aufbau, dieselbe Sprache und denselben Stil beibehalten.

Die Changelog-Dokumentation richtet sich dabei an mehrere Zielgruppen:

- zukünftige Entwickler der Engine,
    
- Mitwirkende und Modder,
    
- interessierte Spieler,
    
- sowie den Entwickler selbst als langfristige Projekthistorie.
    

Jeder Beitrag soll nicht nur Änderungen aufzählen, sondern nachvollziehbar erklären, weshalb bestimmte Entscheidungen getroffen wurden.

## 📑 Changelog Struktur

Jeder **Changelog-Eintrag** folgt einer festen Struktur.

Eine einheitliche Struktur sorgt dafür,
dass auch hunderte Beiträge später noch schnell gelesen und verstanden werden können.

Ein Beitrag besteht grundsätzlich aus folgenden Bereichen:

1. **Versionsnummer**
    
2. **Entwicklungsstand**
    
3. **Titel des Beitrages**
    
4. **Erstellungsdatum**
    
5. Kurzbeschreibung des **Meilensteins**
    
6. optionale Informationen über die nächsten **Entwicklungsschritte**
    
7. Layer-Auflistung der eigentlichen Änderungen
    

Diese Reihenfolge bleibt grundsätzlich immer identisch.

Dadurch erkennt jeder Leser sofort,
auf welchem Entwicklungsstand sich die Engine befand und welche Änderungen tatsächlich vorgenommen wurden.
### 🎀 Die Versionierung

Die Versionierung der **TKingEngine** orientiert sich nicht ausschließlich an veröffentlichten Versionen.

Sie dient vielmehr als technischer **Entwicklungsindikator** und beschreibt den Fortschritt der Engine unabhängig davon,
ob diese bereits veröffentlicht wurde.

Jede **Versionsnummer** besitzt deshalb eine konkrete Bedeutung.

Die **Versionsnummer** verfolgt zwei Ziele:

- *Einordnung des Entwicklungsfortschrittes*
    
- *Gruppierung zusammengehöriger Entwicklungsphasen*
    

Dadurch können ältere Entwicklungen auch Jahre später problemlos nachvollzogen werden.

#### 🎈 Der Entwicklungsstand

Der **Entwicklungsstand** ist im Grunde ein **Indikator** wie weit schon das Projekt ist bis zum Full Release.

Es gibt folgende **Indikatoren**:

- **`EarlyDev`** (Early Development) - *Start des Projektes.*
    
- **`LateDev`** (Late Development) - *Projekt ist weit fortgeschritten und nähert sich einem lauffähigen Stand.*
    
- **`Alpha`** - *Projekt ist lauffähig, aber enthält noch viele offene Entscheidungen, Bugs und unvollständige Inhalte.*
    
- **`Beta`** - *Die grundlegendsten Features sind implementiert.*
    
- **`Gamma`** - *Fast alle geplanten Features sind implementiert und funktional.*
    
- **`Full Version`** - *Die Version 1.0.0.0 des Projektes ist vollständig umgesetzt.*
    
    - **`Snapshot`** - *Start eines neuen Content-Updates mit neuen Features, Überarbeitungen und technischen Verbesserungen*
        
    - **`Pre-Release`** - *Grundlegende Features und erste Optimierungen des Content-Updates sind vorhanden.*
        
    - **`Candidate-Release`** - *Letzte Optimierungen vor der Veröffentlichung.*
        
    - **`Release`** - *Das Content-Update ist vollständig abgeschlossen.*
        

Die **Versionsnummern** sind eine Orientierung dafür,
wie weit das Projekt bereits existiert und auf welchem Stand es sich aktuell befindet.

Die Nummer dient außerdem zur **Gruppierung** früherer Beiträge.

Wenn sich aus mehreren **Minor Updates** ein größerer Zusammenhang ergibt,
entsteht daraus ein neues **Major Update**.

Wenn sich aus mehreren **Major Updates** ein noch größerer Entwicklungsabschnitt ergibt,
entsteht daraus ein **Generations Update**.

Das ist vor allem dann der Fall, wenn ein zusammenhängendes Thema so weit gewachsen ist,
dass es sauber auf die nächste Stufe gesetzt werden kann.

Nur bei **Hot-Fix Updates** ist das anders. Diese werden ausschließlich dann verwendet,
wenn ein entsprechender Notfall oder ein klarer [[Changelog Architektur#🥉 Die Hot-Fix Nummer|Fall]] vorliegt.

#### 🏅 Die Generationsnummer

Die **Generationsnummer** ist die am seltensten veränderte Zahl in dieser Versionsskala.

Sie verändert sich, wenn die Engine einen neuen Maßstab an
**Innovation**, **Optimierung**, **Reife** und **Tauglichkeit** erreicht hat.

#### 🥇 Die Major Nummer

Die **Major Nummer** steht für größeren Content.

Sie verändert sich, wenn im Laufe der Zeit große
**Neuerungen**, **Änderungen** oder **Optimierungen** entwickelt wurden.

#### 🥈 Die Minor Nummer

Die **Minor Nummer** steht für kleineren Content.

Sie verändert sich, wenn im Laufe der Zeit kleinere
**Neuerungen**, **Änderungen** oder **Optimierungen** hinzugekommen sind.

#### 🥉 Die Hot-Fix Nummer

Die **Hot-Fix Nummer** steht für **Crashes**, **schwere offensichtliche Bugs** oder **vergessene Änderungen**.

Sie ist **nicht** für neue Inhalte oder reguläre Content-Updates gedacht,
sondern nur für schnelle Korrekturen oder das Entfernen von fehlerhaftem Content.
### 📰 Changelog Text Struktur

Die **Changelog-Dokumentation** ist nach Textstruktur und **Kategorien** geordnet.

Jeder Beitrag enthält eine kurze Zusammenfassung der wichtigsten Änderungen.

Wenn ein Beitrag **nächste Schritte** enthält, handelt es sich dabei um einen optionalen Hinweis des Entwicklers.

Wenn ein **Projekt** oder **Layer** noch Zeit benötigt, kann dies zusätzlich durch folgende Emojis markiert werden:

- ✅ - *Das Feature wurde vollständig programmiert*
    
- 🔄️ - *Das Feature braucht noch Zeit*
    
- ⚠️ - *Das Feature ist aktuell unvollständig und enthält Bugs oder sogar Crashes*
    

Diese Markierungen dienen nur als Übersicht.

Es kann immer vorkommen, dass vor dem eigentlichen Ziel noch andere Systeme implementiert werden müssen.

Wenn eine **Projektmappe** mehrere Projekte als Layer enthält, wird jeder Layer einzeln dokumentiert.

Jeder Layer enthält folgende Kategorien:

- `Added`
    
- `Changed`
    
- `Fixed`
    
- `Removed`
    

Wenn eine Kategorie in diesem Layer nicht vorkommt, wird sie nicht beschrieben.

### 📜 Regeln

Jeder **Changelog-Eintrag** muss einige Grundregeln erfüllen.

Diese **Regeln** sorgen dafür, dass sämtliche Beiträge über
viele Jahre hinweg denselben **Qualitätsstandard** besitzen.

- **Ergebnis statt Arbeitsprozess** - *Ein Changelog beschreibt das Ergebnis, nicht den Aufwand.*
    
- **Änderungen müssen nachvollziehbar sein** - *Jeder Punkt soll klar machen, was geändert wurde; bei Bedarf auch warum.*
    
- **Keine unnötigen Details** - *Interne Algorithmen, Implementierungsdetails und Quellcode gehören nicht in den Changelog.*
    
- **Änderungen nach Layer gruppieren** - *Alle Änderungen werden immer innerhalb des passenden Layers dokumentiert.*
    
- **Nur tatsächliche Änderungen dokumentieren** - *Ein Layer wird nur dann aufgeführt, wenn sich dort tatsächlich etwas geändert hat.*
    
- **Eine Änderung gehört nur in eine Kategorie** - *Jede Änderung wird genau einer Kategorie zugeordnet.*
    
- **Aussagekräftige Beschreibungen** - *Beschreibungen sollen kurz, präzise und verständlich sein.*
    
- **Zukunftspläne sind optional** - *Der Abschnitt **Für die nächsten Schritte** ist nur eine Orientierung und keine feste Roadmap.*
    
#### 💡 Empfehlungen

Folgende **Empfehlungen** erhöhen zusätzlich die Lesbarkeit.

- Verwende **möglichst** aktive Formulierungen.
    
- Nutze eine einheitliche **Wortwahl**.
    
- Verwende für **Klassen**, **Interfaces** oder **Methoden** immer Code-Markierung (`Code`).
    
- Schreibe **vollständige** Sätze.
    
- Beschreibe zuerst die **wichtigste** Änderung eines Layers.
    
- Halte Aufzählungen **möglichst** kurz und präzise.
    

### 🧩 Referenz

```md
# 0.14.2.0 #EarlyDev  🔄 | Documentation Overhaul & Knowledge Base System - 24.07.2026

Start eines umfassenden, engine-weiten Dokumentations-Overhauls zur Etablierung relevanter Wissensstandards.

Innerhalb des neuen Dokumentations-Fundaments (TKE.Docu) wurden strikte Richtlinien für Inline-Code-Dokumentation (XML) sowie tiefgehende Architektur-Dokumente (Markdown) definiert. Das Markdown-System ist so strukturiert, dass das Repository direkt als lokales Obsidian-Wiki genutzt werden kann.

Als erste praktische Anwendung des neuen Standards wurden die zentralen Kernklassen `EngineOrchestrator` und `EngineLifecycle` im Core-Layer vollständig mit den neuen XML-Strukturen und Emoji-Vokabularen neu dokumentiert.

>**Für die nächsten Schritte**
> - Erstellung der ausführlichen Markdown-Architekturdateien (.md) für `EngineOrchestrator` und `EngineLifecycle` als Referenz-Prototypen für LLMs und Entwickler
> - Schrittweise Ausrollung des neuen XML-Standards auf alle verbleibenden Klassen und Module der Engine
> - Vollständige Dokumentation der gesamten ENGINE-Systeme auf XML- und Markdown-Ebene

## TKingEngine.Documentation

### Added

- **XML Architektur** — *Richtlinie für den strukturellen Aufbau und die Gültigkeitsbereiche von XML-Kommentaren im Quellcode*
- **XML Emoji Vokabular** — *Definierter Symbol-Katalog zur visuellen Kategorisierung und Ästhetik von Code-Elementen*
- **XML Muster** — *Standardisierte Templates für Klassen, Konstruktoren, Felder, Eigenschaften, Funktionen und Helper-Funktionen*

- **Markdown Architektur** — *Konzept zur Auslagerung von Architektur-Entscheidungen, Entwurfsmustern und Kontext Fragen über den XML-Rahmen hinaus*
- **Markdown Muster** — *Template für Obsidian-kompatible Markdown-Dateien zur Bereitstellung eines lokalen Projekt-Wikis*

## TKingEngine.Core

### Changed

- **`EngineOrchestrator`** — *XML-Dokumentation vollständig gemäß neuem Standard überarbeitet (Existenz-, Kontext- und Symbolbeschreibung)*
- **`EngineLifecycle`** — *XML-Dokumentation vollständig nach dem neuen XML-Muster neu verfasst*
  
---

```

### 🎯 Begründung

Die **Changelog-Dokumentation** besitzt in der **TKingEngine** eine wesentlich größere Bedeutung als ein gewöhnliches Änderungsprotokoll.

Sie dient gleichzeitig als **Entwicklungsjournal**,
technische Historie und **Entscheidungsdokumentation**.

Auch Jahre später soll nachvollziehbar bleiben,

- *weshalb eine Architektur eingeführt wurde,*
    
- *wann bestimmte Systeme ersetzt wurden,*
    
- *welche Probleme dadurch gelöst wurden,*
    
- *und wie sich die Engine Schritt für Schritt entwickelt hat.*
    

Gerade bei langfristigen **Projekten** entstehen tausende Änderungen.

Ohne eine konsequente Dokumentation gehen wichtige Entscheidungen
verloren und müssen später erneut analysiert werden.

Ein strukturierter **Changelog** verhindert genau dieses Problem.

Er ermöglicht es, die Geschichte der Engine chronologisch nachzuvollziehen, frühere Entscheidungen
zu verstehen und die Entwicklung dauerhaft transparent zu dokumentieren.

Der **Changelog** ist daher nicht lediglich eine Liste von Änderungen,
sondern das fortlaufende Gedächtnis der gesamten **TKingEngine**.

---
