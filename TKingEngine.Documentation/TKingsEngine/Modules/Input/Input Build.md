DEVICES (Infrastructure Layer)
Regeln:
✔ dürfen:
Silk.NET Input API verwenden
OS Inputs empfangen
Events oder Polling nutzen
Input in Engine-Enums konvertieren
Daten an IInputSink senden
❌ dürfen NICHT:
Game-Logik kennen
Actions kennen
Analyzer kennen
Registry kennen
State interpretieren
Verantwortung:

„Ich übersetze OS Input → Engine Input Events“

🔄 3. INPUT STATE (Modules Layer)
Regeln:
✔ darf:
rohe Eingaben speichern
Current / Previous State verwalten
Mouse Position / Delta speichern
Gamepad Axis speichern
❌ darf NICHT:
Entscheidungen treffen
Aktionen interpretieren
Bindings kennen
InputAnalyzer ersetzen
Verantwortung:

„Ich bin die Input-Datenbank pro Frame“

🧠 4. INPUT ANALYZER (Modules Layer)
Regeln:
✔ darf:
InputState lesen
Hold Time berechnen
Double Press erkennen
Combo Logik auswerten
Axis Deadzone anwenden
❌ darf NICHT:
Actions kennen
Maps kennen
Game Logic kennen
Verantwortung:

„Ich interpretiere rohe Input-Daten in Bedeutung“

🔗 5. INPUT BINDINGS (Modules Layer)
Regeln:
✔ dürfen:
nur Logik für eine Eingabeform enthalten
Analyzer nutzen
Input vergleichen (Pressed / Held / Released)
Axis Werte liefern
❌ dürfen NICHT:
State verändern
Actions kennen
Maps kennen
Verantwortung:

„Ich definiere wie ein Input erkannt wird“

🎯 6. INPUT ACTION (Modules Layer)
Regeln:
✔ darf:
mehrere Bindings besitzen
Events feuern (Triggered / AxisChanged)
Zustand speichern (wasActive)
Evaluate() durchführen
❌ darf NICHT:
InputState kennen
Devices kennen
OS kennen
Verantwortung:

„Ich definiere was ein Input bedeutet“

🗂️ 7. INPUT ACTION MAPS
Regeln:
✔ dürfen:
Actions gruppieren
Prioritäten besitzen (UI > Gameplay > Debug)
Enabled/Disabled sein
Aktionen registrieren
❌ dürfen NICHT:
Input selbst auswerten
OS kennen
Verantwortung:

„Ich organisiere Input nach Systemen“

📦 8. INPUT REGISTRY
Regeln:
✔ darf:
Maps verwalten
Evaluation starten (über Analyzer)
Default Engine Map registrieren
Priorität steuern
❌ darf NICHT:
Input analysieren
Input State kennen
Device Logik enthalten
Verantwortung:

„Ich bin die zentrale Input-Datenbank“

🧠 9. INPUT MANAGER (ORCHESTRATOR)
Regeln:
✔ darf:
Lifecycle implementieren (Init, Tick, Dispose)
Devices + Analyzer + Registry verbinden
Tick Reihenfolge steuern
API für Game bereitstellen
❌ darf NICHT:
Input interpretieren (das macht Analyzer)
OS Input direkt lesen
Binding Logik enthalten
Verantwortung:

„Ich bin der Dirigent — ich lasse alles zusammenarbeiten“

🧩 10. FLOW REGEL (EXTREM WICHTIG)
OS Input
  ↓
Devices (Infrastructure)
  ↓
InputState (Storage)
  ↓
InputAnalyzer (Interpretation)
  ↓
Bindings (Rules)
  ↓
InputAction (Meaning)
  ↓
InputActionMap (Grouping)
  ↓
InputRegistry (System Layer)
  ↓
InputManager (Orchestrator)
🚫 11. VERBOTENE VERKETTUNGEN

Diese dürfen NIE passieren:

❌ Device → Action
❌ Device → Registry
❌ Analyzer → Registry
❌ Action → InputState schreiben
❌ Core → Infrastructure kennen

⚡ 12. PERFORMANCE REGEL

Alles muss Frame-basiert bleiben

kein Event-Spam im Core
kein OS Polling im Modules Layer
Analyzer arbeitet nur auf Snapshot
State wird pro Frame synchronisiert
🧠 13. ARCHITEKTUR-GESETZ (MERKSATZ)

„Daten fließen nach oben, Bedeutung entsteht in der Mitte, Kontrolle sitzt oben.“

🔥 14. WAS DEIN SYSTEM JETZT EIGENTLICH IST

Du hast kein Input-System gebaut.

Du hast gebaut:

eine kleine Event → Semantic → Gameplay Pipeline Engine



```mermaid
graph TB

	OS{OS} --Silk.NET--> De[Devices]
    
    subgraph DE[Devices]
    De --Silk.NET.Input--> DK([Keyboard])       --KeyConverter     -->IS[Input State]
    De --Silk.NET.Input--> DM([Mouse])          --MouseConverter   -->IS
    De --Silk.NET.Input--> DG([Gamepad])        --GamepadConverter -->IS
    De --Silk.NET.Input--> DAG([Gamepad Axis])  --GamepadConverter -->IS
    end

    DE --> IAN(Input Analyzer) --> BD


    subgraph BD[Bindings]
        KB(Key Binding)           --> IB(Input Binding)
        MB(Mouse Binding)         --> IB
        GB(Gamepad Binding)       --> IB
        GAB(Gamepad Axis Binding) --> IB
    end
    
    BD --> IA(Input Action)
    IA --> IAM(Input Action Maps)
    IAM --> IR(Input Registry)
    IR --> IM(Input Manager)
```