---
Datum: 26.07.2026
Aktualisiert: 24.08.2026
Siehe auch:
  - "[[XML Architektur]]"
  - "[[XML KI Regeln]]"
  - "[[XML Referenz]]"
  - "[[Engine Emoji Vokabular]]"
  - "[[Engine Threading]]"
tags:
  - Formatting
  - XML
---

# 🗂️ XML Formatierung

Die **XML-Dokumentation** soll nicht nur in der erzeugten Dokumentation gut lesbar sein,

sondern auch direkt im Quellcode.

Aus diesem Grund folgt die **TKingEngine** einer einheitlichen Formatierung,

damit XML-Kommentare unabhängig von ihrer Größe konsistent aufgebaut sind.

Grundsätzlich werden zwei Arten von **XML-Dokumentation** unterschieden:

* [[XML Formatierung#📄 Single-Line XMLs|Single-Line]]
    
* [[XML Formatierung#📚 Long-Line XMLs|Long-Line]]
    

Welche Variante verwendet wird,

hängt von der Verantwortung und

Komplexität des jeweiligen Programmelements ab.

---

## 📜 Regeln

* XML-Kommentare **MÜSSEN** konsistent formatiert werden.
    
* Die Lesbarkeit des Quellcodes **HAT VORRANG** vor einer möglichst geringen Zeilenanzahl.
    
* XML-Kommentare **SOLLTEN** denselben visuellen Stil im gesamten Projekt verwenden.
    
* Bei längeren Beschreibungen **MUSS** die Einrückung an den umgebenden Code angepasst werden.
    
* Logisch zusammengehörige Inhalte **SOLLTEN** gemeinsam gruppiert werden.
    
* XML-Dokumentationen **dürfen** Textformatierungen verwenden, wenn diese die Lesbarkeit verbessern.
    

---

## ✨ Textformatierung innerhalb von XML

### `<b>` Fett

Verwendung:

* wichtige Aktionen
    
* zentrale Konzepte
    
* besondere Begriffe
    

### `<i>` Kursiv

Verwendung:

* private Felder
    
* XML-Tag `<list>` die `<description>`, nicht `<term>` und `<param>`
    
* Variable Definitionen
    

---

## 🎯 Begründung

**XML-Dokumentation** wird wesentlich häufiger im Quellcode gelesen als in einer erzeugten **API-Dokumentation**.

Eine konsistente Formatierung erleichtert das schnelle Erfassen von Informationen und

verbessert sowohl die Lesbarkeit für Entwickler als auch die Verarbeitung durch KI-Systeme.

Dadurch bleibt die Dokumentation unabhängig von ihrer Länge übersichtlich und einheitlich.

---

## 📄 Single-Line XMLs

Single-Line XMLs werden für kurze und eindeutig verständliche Programmelemente verwendet.

Sie beschreiben ausschließlich die Aufgabe oder

Bedeutung eines Programmelements und bestehen vollständig aus einer einzigen XML-Zeile.

Dadurch bleibt der Quellcode kompakt, ohne auf Dokumentation verzichten zu müssen.

### Geeignete Programmelemente

Single-Line XMLs eignen sich insbesondere für:

* einfache `Fields`
    
* einfache `Properties`
    
* selbsterklärende `Methods`
    
* kurze `Constructors`
    

Sobald eine ausführlichere Erklärung erforderlich wird,

**SOLLTE** stattdessen eine [[XML Formatierung#📚 Long-Line XMLs|Long-Line]] verwendet werden.

### 📜 Regeln

* Eine Single-Line XML **MUSS** vollständig in einer Zeile stehen.
    
* Eine Single-Line XML **SOLLTE** mit einem passenden Emoji beginnen, wenn eine eindeutige Kategorie existiert. (Siehe [[Engine Emoji Vokabular|Emoji Vokabular]])
    
* Eine Single-Line XML **MUSS** die Aufgabe oder Bedeutung des Programmelements beschreiben.
    
* Eine Single-Line XML **DARF NICHT** zusätzliche XML-Tags wie `<remarks>` oder `<example>` verwenden.
    
* Eine Single-Line XML **SOLLTE** nur verwendet werden, wenn keine weitere Erklärung notwendig ist.
    

### 🧩 Referenz

```csharp
// ════════════════════════════════════════════════════════════════════════════════
// FIELDS
// ════════════════════════════════════════════════════════════════════════════════
/// <summary>🖨️ <i>Console Logger.</i></summary>
private readonly        ILogger     logger;
/// <summary>📦 <i>Logging Category.</i></summary>
private static readonly LogCategory LogCategory = LogCategory.Core;
/// <summary>🧭 <i>Logging Context.</i></summary>
private static readonly string      LogContext  = "Orchestrator";

/// <summary>🧩 <i>Shared module resolution context.</i></summary>
private readonly IModuleContext  moduleContext;
/// <summary>📚 <i>Registry holding module instances and lifetime ownership.</i></summary>
private readonly IModuleRegistry moduleRegistry;

// ════════════════════════════════════════════════════════════════════════════════
// PROPERTIES
// ════════════════════════════════════════════════════════════════════════════════
/// <summary>🧩 Shared module context for dependency resolution.</summary>
public IModuleContext Context => moduleContext;
```

### 🎯 Begründung

Viele Programmelemente besitzen lediglich eine eindeutige Verantwortung.

Eine mehrzeilige **XML-Dokumentation** würde in diesen Fällen keinen zusätzlichen Informationsgewinn bieten und

den Quellcode unnötig verlängern.

Single-Line XMLs sorgen daher für eine kompakte und dennoch vollständige Dokumentation.

Entwickler und KI-Systeme erkennen die Bedeutung eines Programmelements unmittelbar,

ohne zwischen mehreren Zeilen wechseln zu müssen.

---

## 📚 Long-Line XMLs

Long-Line XMLs werden verwendet,

wenn ein Programmelement über seine reine Definition hinaus erläutert werden muss.

Im Gegensatz zu einer Single-Line XML beschreiben sie nicht nur **was** ein Programmelement ist,

sondern können zusätzlich dessen Verantwortung, Verhalten, Besonderheiten sowie die Verwendung innerhalb der Engine dokumentieren.

Hierfür stehen die verschiedenen XML-Tags zur Verfügung,

die je nach Anwendungsfall kombiniert werden können.

### Geeignete Programmelemente

Long-Line XMLs eignen sich insbesondere für:

* Klassen
    
* Interfaces
    
* Structs
    
* öffentliche APIs
    
* komplexe Konstruktoren
    
* umfangreiche Methoden
    
* Programmelemente mit besonderen Einschränkungen oder Nebenwirkungen
    

### 📜 Regeln

* Long-Line XMLs **MÜSSEN** innerhalb der XML-Tags konsistent eingerückt werden.
    
* Längere Beschreibungen **SOLLTEN** auf mehrere Zeilen verteilt werden.
    
* Logische Themen **SOLLTEN** mit `<para>` voneinander getrennt werden.
    
* XML-Tags **SOLLTEN** nur verwendet werden, wenn sie einen tatsächlichen Informationsgewinn bieten.
    
* Die `<summary>` **sollte** bewusst kurz gehalten werden.
    
* Ausführliche Erklärungen **SOLLTEN** innerhalb von `<remarks>` dokumentiert werden.
    
* Zusätzliche Informationen **gehören** in geeignete XML-Tags wie `<remarks>`, `<param>` oder `<returns>`.
    

### 📑 Empfohlene XML-Tags

Je nach Programmelement können unter anderem folgende XML-Tags verwendet werden:

* `<remarks>`
* `<para>`
* `<param>`
* `<typeparam>`
* `<typeparamref>`
* `<paramref>`
* `<returns>`
* `<value>`
* `<exception>`
* `<example>`
* `<code>`
* `<list>`
* `<see>`
* `<seealso>`
* `<inheritdoc/>`

Nicht jeder XML-Tag ist für jedes Programmelement sinnvoll.

Es sollten ausschließlich diejenigen Tags verwendet werden,

die die Dokumentation tatsächlich verbessern.

---

## 📑 `<remarks>` Struktur

Der `<remarks>`-Abschnitt erweitert die `<summary>` und

beschreibt **zusätzliche Informationen** eines **Programmelements**.

Damit **XML-Dokumentationen** innerhalb der **TKingEngine** konsistent bleiben,

sollte die **Reihenfolge** der Informationen eingehalten werden.

**Wenn** es in der Klasse selbst, logische Quellcodes von Methoden als Gruppe ergibt,

werden diese in der Klassen-XML als `<list>` mit `<term>` und `<description>` erwähnt.

### 🧩 Beispiel

1. `IInitializable` ->
    
2. `IPreTickable` ->
    
3. `ITickable` ->
    
4. `IPostTickable` ->
    
5. `IDisposable`
    

---

## 📑 Empfohlene Reihenfolge

1. 📄 **Allgemeine Beschreibung**
    
    Beschreibt Zweck, Bedeutung und Rolle des Programmelements.
    
2. ⚙️ **Verhalten oder Ablauf**
    
    Beschreibt Verantwortlichkeiten und erwartetes Verhalten.
    
3. 🧩 **Beispiele (optional)**
    
    Wird hauptsächlich für öffentliche APIs verwendet, wenn die Nutzung nicht eindeutig ist.
    
4. ⚠️ **Besondere Einschränkungen (optional)**
    
    Dieser Abschnitt wird nur verwendet, wenn besondere Voraussetzungen bestehen.
    
    Die Threading-Regeln befinden sich in [[Engine Threading|Engine Threading]].
    
    Mögliche weitere Informationen sind:
    
    * Plattformabhängigkeiten
        
    * Besondere Lebenszyklusregeln
        
1. 🧱 **Beziehungen**
    
    Verweist auf verwandte Klassen, Interfaces oder Systeme mit `<see>` und `<seealso>`.
    

Nicht jeder Abschnitt ist erforderlich.

Nur relevante Informationen **SOLLTEN** dokumentiert werden.

---

## 🎯 Begründung

Komplexe Programmelemente lassen sich häufig nicht durch eine einzelne Zusammenfassung vollständig beschreiben.

Durch die Trennung zwischen `<summary>` und `<remarks>` bleibt die wichtigste Information sofort sichtbar,

während zusätzliche Details bei Bedarf nachgelesen werden können.

Die verschiedenen XML-Tags ermöglichen es außerdem,

Beziehungen zwischen Programmelementen, Einschränkungen,

Beispiele oder Rückgabewerte strukturiert zu dokumentieren.

Dadurch entsteht eine Dokumentation,

die sowohl für Entwickler als auch für KI-Systeme leicht verständlich und langfristig wartbar bleibt.
