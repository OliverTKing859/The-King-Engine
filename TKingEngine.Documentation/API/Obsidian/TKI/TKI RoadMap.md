
Ja. Das ist aus meiner Sicht sogar die **sauberere Weiterentwicklung** unseres bisherigen Agency-Plans.

Der entscheidende Unterschied wäre:

> **TKI ist kein autonomer Entwickler, sondern ein gepflegter Harness um mehrere LLMs, die innerhalb klarer Regeln am TKE arbeiten.**

Damit bleibt **die Architekturhoheit bei dir**, während die Modelle als spezialisierte Werkzeuge arbeiten.

### Die Struktur würde ich jetzt so festziehen

```text
                         ┌─────────────────────┐
                         │       TKI           │
                         │   Agency / Harness  │
                         └──────────┬──────────┘
                                    │
                         ┌──────────▼──────────┐
                         │      OpenCode       │
                         │   Agent Runtime     │
                         └──────────┬──────────┘
                                    │
                              OpenRouter
                                    │
              ┌─────────────────────┼─────────────────────┐
              │                     │                     │
        ┌─────▼─────┐         ┌─────▼─────┐         ┌─────▼─────┐
        │ Architect │         │   Coder   │         │  Analyst  │
        │    GPT    │         │  Claude   │         │  Gemini   │
        └───────────┘         └───────────┘         └───────────┘
              │                     │                     │
              └─────────────────────┼─────────────────────┘
                                    │
                             Ticket System
                                    │
                              ┌─────▼─────┐
                              │    TKE    │
                              │ Repository│
                              └───────────┘
```

Und **nicht**:

```text
LLM → "Mach Engine fertig" → autonomes Chaos
```

Sondern:

```text
Oliver
   ↓
Ticket
   ↓
TKI
   ↓
Analyse / Planung
   ↓
spezialisiertes LLM
   ↓
kleine Änderung
   ↓
Build / Tests
   ↓
Review
   ↓
Fixed Ticket
```

### Die Reihenfolge ist ebenfalls wichtig

Bevor wir überhaupt anfangen, Modelle gegen TKE laufen zu lassen, sollten wir die **Grundverfassung von TKI** erstellen.

Ich würde dafür zunächst diese Dokumente definieren:

1. **TKI – Agency Rules**
    
    - Was darf ein Agent?
        
    - Was darf er niemals eigenständig entscheiden?
        
    - Wann muss er nachfragen?
        
    - Welche Dateien darf er verändern?
        
    - Wie geht er mit Unsicherheit um?
        
    - Build-/Testpflichten
        
    - Git-Regeln
        
    - Keine Architekturänderungen ohne Freigabe
        
2. **TKI – Agent Roles**
    
    - Architect
        
    - Coder
        
    - Documentation
        
    - Reviewer / Analyst
        
    - eventuell später weitere Rollen
        
3. **TKI – TKE Context**
    
    - Was ist TKingEngine?
        
    - Architektur
        
    - Module
        
    - Abhängigkeiten
        
    - Designprinzipien
        
    - Coding Conventions
        
    - technische Philosophie
        
4. **TKI – Harness / OpenCode**
    
    - Wie OpenCode eingebunden wird
        
    - OpenRouter als Model-Routing
        
    - Modellzuweisung
        
    - Kontextbereitstellung
        
    - Toolzugriff
        
    - Testausführung
        
    - Git/Branching
        
    - Logging
        
5. **TKI – Testing Strategy**
    
    - Was muss ein Agent testen?
        
    - Welche Tests darf er selbst ausführen?
        
    - Was gilt als erfolgreich?
        
    - Wie werden Fehler zurückgemeldet?
        

---

### Und dann kommt genau das, was Claude vorgeschlagen hat: **klein anfangen**

Nicht sofort:

> „Implementiere Vulkan Backend.“

Sondern beispielsweise:

> **Ticket #001:**  
> Analysiere `TKE.Graphics` und identifiziere alle direkten Vulkan-Abhängigkeiten außerhalb des Vulkan-Backends.  
> **Keine Dateien verändern.**  
> Erstelle lediglich einen Bericht.

Dann:

> **Ticket #002:**  
> Füge eine kleine XML-Dokumentation zu Klasse X hinzu.  
> Keine funktionalen Änderungen.

Dann:

> **Ticket #003:**  
> Implementiere diese klar definierte kleine Änderung.  
> Build ausführen.  
> Tests ausführen.  
> Diff überprüfen.

Damit testen wir zunächst **den Harness selbst**.

Denn eigentlich haben wir zwei Systeme, die wir validieren müssen:

**TKI**  
→ Funktioniert die Agency?

**TKE**  
→ Funktioniert die Engine?

Und TKI darf beim Testen von TKI nicht gleichzeitig anfangen, TKE umzubauen.

Das ist ein ziemlich wichtiger Grundsatz.

---

Ich würde deshalb auch ausdrücklich eine **Human-in-the-Loop-Regel** aufnehmen:

> **TKI besitzt keine eigene Autorität über die Architektur von TKE. TKI unterstützt den Entwickler bei Analyse, Planung, Implementierung, Dokumentation und Verifikation. Architekturentscheidungen bleiben beim Projektverantwortlichen.**

Das passt auch sehr gut zu deiner ursprünglichen Idee mit festen Rollen.

**GPT** könnte beispielsweise als Architekt/Planer eingesetzt werden, **Claude** als Implementierer und **Gemini** für Dokumentation/Analyse – aber das sollte in TKI als **Rollenmodell** definiert werden, nicht als ewige Bindung an bestimmte Anbieter. Die Modelle können später ausgetauscht werden.

Und genau deshalb würde ich jetzt **noch nicht über die konkrete OpenCode-Konfiguration sprechen**.

Wir sollten zuerst die **Regeln und das Konzept von TKI vollständig festlegen**. Danach bauen wir den Harness darum herum.

Wenn du möchtest, können wir als Nächstes direkt **„TKI – General Definition“** als erstes offizielles Dokument formulieren.