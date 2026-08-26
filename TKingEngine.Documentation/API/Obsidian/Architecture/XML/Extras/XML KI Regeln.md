---
Datum: 24.08.2026
Siehe auch:
  - "[[XML Architektur]]"
  - "[[XML Formatierung]]"
  - "[[XML Referenz]]"
  - "[[Engine Emoji Vokabular]]"
  - "[[Engine Threading]]"
tags:
  - XML
  - AI
  - Rules
---

# 🤖 XML AI Regeln

Die **XML-Dokumentation** wird innerhalb der **TKingEngine** nicht ausschließlich für menschliche Entwickler erstellt,

sondern dient gleichzeitig als strukturierte Wissensgrundlage für **KI-Systeme (LLMs)**.

Damit KI-Systeme die Dokumentation nicht mit eigenen Annahmen erweitern,

müssen für die Erstellung, Änderung und Interpretation von XML-Dokumentation feste Regeln eingehalten werden.

---

## 📜 Allgemeine Regeln

* Aussagen **MÜSSEN** aus dem vorhandenen Quellcode oder der vorhandenen Dokumentation ableitbar sein.
    
* Informationen **DÜRFEN NICHT** erfunden werden.
    
* Die Dokumentation **DARF NICHT** Eigenschaften oder Verhalten eines Programmelements behaupten, die aus dem Quellcode nicht hervorgehen.
    
* Implementierungsdetails **DÜRFEN NICHT** als Architektur- oder Verantwortungsinformationen dargestellt werden.
    
* Die XML-Dokumentation **MUSS** die tatsächliche Verantwortung eines Programmelements beschreiben.
    
* Die Dokumentation **DARF NICHT** ausschließlich anhand von Namen oder vermuteten Konventionen erweitert werden.
    
* Beziehungen zwischen Programmelementen **DÜRFEN NUR** dokumentiert werden, wenn diese tatsächlich im Quellcode oder in vorhandener Dokumentation bestehen.
    
* Nicht eindeutig bestimmbare Informationen **MÜSSEN** als unbekannt oder nicht eindeutig erkennbar behandelt werden.
    

---

## 🧠 Quellcode als Grundlage

Die XML-Dokumentation beschreibt den vorhandenen Quellcode.

Die KI **MUSS** daher zuerst das tatsächliche Programmelement und dessen Kontext berücksichtigen.

Dabei gilt:

* Die Signatur des Programmelements bildet die Grundlage.
    
* Implementierungen dürfen zur Bestimmung der tatsächlichen Verantwortung analysiert werden.
    
* Bestehende XML-Dokumentation darf zur Ermittlung bereits definierter Bedeutung verwendet werden.
    
* Vorhandene Architektur-Dokumentation darf berücksichtigt werden.
    
* Vermutungen über zukünftige Funktionen **DÜRFEN NICHT** als bestehendes Verhalten dokumentiert werden.
    

---

## 🏗️ Verantwortung

Die XML-Dokumentation beschreibt die **Verantwortung** eines Programmelements.

Sie beschreibt nicht automatisch:

* die komplette Implementierung
    
* jeden einzelnen internen Verarbeitungsschritt
    
* interne Variablen
    
* hypothetische zukünftige Funktionen
    
* nicht vorhandene Abhängigkeiten
    

Die `<summary>` **MUSS** die Identität und Hauptverantwortung des Programmelements verständlich darstellen.

Zusätzliche Informationen gehören in geeignete XML-Tags wie `<remarks>`, `<param>`, `<returns>` oder `<exception>`.

---

## 🔗 Beziehungen

Beziehungen zwischen Klassen, Interfaces, Structs oder anderen Programmelementen dürfen nur dokumentiert werden,

wenn sie tatsächlich existieren.

Insbesondere bei:

* `<see>`
    
* `<seealso>`
    
* Interfaces
    
* Basisklassen
    
* Abhängigkeiten
    
* Implementierungen
    

dürfen keine Beziehungen erfunden werden.

Eine Klasse darf beispielsweise nicht als Implementierung eines Interfaces beschrieben werden,

wenn diese Beziehung nicht tatsächlich im Quellcode vorhanden ist.

---

## 📑 XML-Tags

XML-Tags **MÜSSEN** entsprechend ihrer tatsächlichen Bedeutung verwendet werden.

* `<summary>` beschreibt Identität und Hauptverantwortung.
    
* `<remarks>` beschreibt zusätzliche Informationen.
    
* `<param>` beschreibt Parameter.
    
* `<typeparam>` beschreibt generische Typparameter.
    
* `<returns>` beschreibt Rückgabewerte.
    
* `<exception>` beschreibt tatsächlich relevante Ausnahmen.
    
* `<example>` beschreibt tatsächliche und sinnvolle Verwendung.
    
* `<see>` und `<seealso>` verweisen auf tatsächlich vorhandene Programmelemente.
    
* `<list>` strukturiert logisch zusammengehörige Informationen.
    

Nicht jeder XML-Tag muss verwendet werden.

Ein Tag **DARF NICHT** ausschließlich deshalb eingefügt werden,

weil er theoretisch verfügbar ist.

---

## 🧩 Beispiele

Beispiele **DÜRFEN NICHT** erfunden werden.

Ein Beispiel muss:

* mit der tatsächlichen API übereinstimmen.
    
* vorhandene Methoden oder Eigenschaften verwenden.
    
* vorhandene Typen verwenden.
    
* die tatsächliche Verwendung eines Programmelements darstellen.
    

Wenn die korrekte Verwendung nicht eindeutig bekannt ist,

soll kein künstliches Beispiel erstellt werden.

---

## 🧵 Threading

Die Threading-Regeln der Engine befinden sich in [[Engine Threading| Engine Threading]].

Für KI-Systeme gilt insbesondere:

* **Not Thread-Safe** ist der allgemeine Standard der Engine.
    
* Dieser Standard **MUSS NICHT** explizit in jeder XML-Dokumentation wiederholt werden.
    
* Nur tatsächliche Abweichungen vom Standard **DÜRFEN** dokumentiert werden.
    
* Eine Thread-Affinität darf nicht allein daraus abgeleitet werden, dass ein Programmelement üblicherweise von einem bestimmten Thread aus verwendet wird.
    
* Thread-Eigenschaften dürfen nur dokumentiert werden, wenn sie für die korrekte Verwendung relevant und aus dem vorhandenen Wissen ableitbar sind.
    

---

## 😀 Emojis

Die semantische Bedeutung der Emojis befindet sich in [[Engine Emoji Vokabular|Emoji Vokabular]].

KI-Systeme:

* **MÜSSEN** die dort definierte Bedeutung berücksichtigen.
    
* **DÜRFEN NICHT** Emojis aufgrund persönlicher Interpretation auswählen.
    
* **DÜRFEN NICHT** neue Bedeutungen für bestehende Emojis erfinden.
    
* **DÜRFEN NICHT** neue Emojis in der XML-Dokumentation verwenden, wenn deren Bedeutung nicht im [[Engine Emoji Vokabular|Emoji Vokabular]] definiert wurde.
    

---

## 📐 Dokumentationsstruktur

Die vorhandene Struktur der XML-Dokumentation **MUSS** erhalten bleiben.

Eine KI **DARF NICHT** eigenständig neue Dokumentationskonzepte oder Strukturen einführen,

wenn diese nicht bereits in der Dokumentationsarchitektur definiert wurden.

Für konkrete Programmelemente sind die Muster in [[XML Referenz|XML Referenz]] maßgeblich.

Die Formatierungsregeln befinden sich in [[XML Formatierung|XML  Formatierung]].

---

## 🚫 Keine Wissensgenerierung

Die XML-Dokumentation soll vorhandenes Wissen **strukturieren** und **nicht neues Wissen erzeugen**.

Wenn Informationen fehlen,

muss die KI dies berücksichtigen, anstatt die fehlenden Informationen durch eine plausible Annahme zu ersetzen.

Insbesondere dürfen keine erfundenen:

* Verantwortlichkeiten
    
* Abhängigkeiten
    
* Implementierungen
    
* Fehlerzustände
    
* Thread-Anforderungen
    
* Lebenszyklen
    
* Beispiele
    
* Architekturentscheidungen
    
* zukünftigen Funktionen
    

dokumentiert werden.

---

## 🔍 Unsichere Informationen

Ist eine Information nicht eindeutig aus dem Quellcode oder der vorhandenen Dokumentation ableitbar,

muss die KI diese Unsicherheit erkennen.

In diesem Fall gilt:

> **Keine Annahme als Tatsache dokumentieren.**

Die XML-Dokumentation muss immer die tatsächlich bekannte Bedeutung des Programmelements widerspiegeln.

---

## 🎯 Ziel

Die KI-Regeln stellen sicher,

dass KI-Systeme die **XML-Dokumentation der TKingEngine** konsistent erweitern können,

ohne dabei Architekturentscheidungen, Verantwortlichkeiten oder technische Eigenschaften zu erfinden.

Die KI unterstützt damit bei der **Strukturierung und Pflege vorhandenen Wissens**,

während die tatsächliche Architektur und deren Bedeutung aus dem bestehenden Engine-Wissen hervorgehen.
