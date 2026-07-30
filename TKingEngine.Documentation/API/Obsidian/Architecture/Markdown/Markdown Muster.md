---
Datum: 24.07.2026
Siehe auch:
  - "[[Markdown Architektur]]"
tags:
  - Muster
  - Markdown
---


### 📔 Muster

```md
# Klassenname

'Erklärt die Klasse in wenigen Sätzen und fasst ihre Hauptaufgabe innerhalb der Engine kurz zusammen.'

## 🏗️ Architektur

### ❓ Wo befindet sich diese gewählte Klasse, für die Dokumentation?

Engine Layer: 'Layer'
Namespace: 'Namespace'

### ❓ Welche Beziehungen hat die Klasse zu anderen Klassen?

'Hier werden alle relevanten Beziehungen der Klasse zu anderen Klassen, Interfaces, Abstraktionen oder Komponenten als Stichpunkte dokumentiert.

ILogger zählt dabei nicht als Architekturbeziehung.'

### ❓ Warum wurde diese Architektur entschieden?
 
'Hier wird erklärt, warum genau diese Architektur gewählt wurde.

Falls während der Entwicklung alternative Ansätze existierten,
können diese ebenfalls beschrieben und
begründet werden, warum sie verworfen oder nicht umgesetzt wurden.'

---

## ⚙️ Funktionsmechanismus

### ❓ Wie funktioniert die Klasse

'Hier wird erklärt, welche Aufgabe die Klasse besitzt,
wie sie arbeitet und welche Rolle sie innerhalb des Gesamtsystems übernimmt.'

### ❓ Welche Prozesse führt sie aus?

'Hier wird beschrieben, welche konkreten Abläufe die Klasse übernimmt,
welche Verantwortungen sie besitzt und welche Aufgaben ausdrücklich
nicht zu ihrem Zuständigkeitsbereich gehören.'

### ❓ Welche `IO`(`Input & Output`) Daten fließen durch?

'Hier wird beschrieben, welche Daten die Klasse verarbeitet,
welche Eingaben sie erhält und welche Ausgaben oder Ergebnisse daraus entstehen.'

---

## ⚠️ Verhalten

### ❓ Ist es Multi-Thread Safe oder Main-Thread ONLY?

'Hier wird angegeben, ob die Klasse Thread-Sicherheit besitzt,
ausschließlich auf dem Main-Thread ausgeführt werden darf oder
andere Einschränkungen bezüglich Parallelität bestehen.'

### ❓ Hat es besondere Performance Regeln?

'Hier werden besondere Anforderungen oder Eigenschaften hinsichtlich Performance,
Speicherverbrauch oder Laufzeit beschrieben, sofern diese für die Klasse relevant sind.'

### ❓ Gibt es bestimmte Vorraussetzungen?

'Hier wird beschrieben, welche Bedingungen erfüllt sein müssen,
damit die Klasse korrekt arbeiten kann.
Beispielsweise erforderliche Services,Initialisierungen oder Abhängigkeiten.'

---

## 🩷 Cycle

### ❓ Was ist ihr Cycle?

'Hier wird beschrieben, ob die Klasse Bestandteil eines bestimmten Lifecycles ist und welche Phasen sie innerhalb dieses Cycles durchläuft oder beeinflusst.'
 
### ❓ Welche Aufgabe hat die Klasse in diesem Cycle?

'Hier wird erklärt, welche konkrete Verantwortung die Klasse innerhalb des beschriebenen Cycles übernimmt.'

### ❓ Was passiert wenn die Klasse diesen Cycle nicht abarbeitet?

'Hier wird beschrieben, welche Auswirkungen es hätte, wenn dieser Cycle nicht oder nur teilweise ausgeführt würde.'

---

## 🐍 Pipeline

### ❓ Wie ist von der Klasse ihre Verbindung zu anderen Daten in Form eines Diagramms?

'Hier wird ein Diagramm erstellt, welches den Datenfluss,
die Verarbeitungsschritte oder die Beziehungen
der Klasse zu anderen Komponenten der Engine visualisiert.'

---

## 📂 Verweise

'Hier werden weiterführende Klassen, Systeme oder Dokumentationen aufgeführt,
die thematisch zu dieser Klasse gehören oder zum besseren Verständnis beitragen.'

```
