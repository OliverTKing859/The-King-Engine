Ja, genau das würde ich auch so designen. Das ist für ein Game-Input-System wesentlich natürlicher.

Bei einem Chord sollten Modifier wie Ctrl, Shift, Alt usw. keine eigenen temporalen Events erzeugen müssen. Sie bilden den Kontext, während eine normale Taste das eigentliche Ereignis auslöst.

Also:

Ctrl  = Held
Shift = Held
S     = DoublePressed

ergibt:

Ctrl + Shift + S → Double Press

und:

Ctrl  = Held
Shift = Held
S     = LongPressed

ergibt:

Ctrl + Shift + S → Long Press

Das ist deutlich intuitiver.

Ich würde das konzeptionell so aufteilen

Dein InputChord beschreibt momentan nur:

[Ctrl] [Shift] [S]

Langfristig wäre es aber interessant, wenn ein Chord semantisch zwischen Modifier/Context und Trigger unterscheiden kann:

Chord
├── Modifiers
│   ├── Ctrl  → Held
│   └── Shift → Held
│
└── Trigger
    └── S
        ├── Pressed
        ├── DoublePressed
        └── LongPressed

Dann wäre die Auswertung beispielsweise:

Ctrl  → IsHeld
Shift → IsHeld
S     → IsDoublePressed

statt:

Ctrl  → IsDoublePressed
Shift → IsDoublePressed
S     → IsDoublePressed
Und das Schöne daran

Damit kannst du später sehr viele natürliche Bindings ausdrücken:

Ctrl + S
Ctrl + Shift + S
Alt + F4
Ctrl + Shift + DoubleClick
Shift + MouseButton

Bei:

Ctrl + Shift + S

ist Ctrl und Shift der Kontext, während S der Trigger ist.

Bei einem Long Press:

Ctrl + Shift + S
             ↑
          LongPress

Bei Double Press:

Ctrl + Shift + S S
             ↑ ↑
          DoublePress

Das passt meiner Meinung nach auch viel besser zu deiner Binding-Architektur.

Deine aktuelle Implementierung würde ich deshalb erstmal genau so lassen und das Thema in der TODO behalten. Vor allem würde ich jetzt nicht vorschnell InputChord umbauen, solange wir noch nicht entschieden haben, wie du Modifier semantisch klassifizieren möchtest.

Eine wichtige Designentscheidung wäre später noch: Soll wirklich nur Ctrl/Shift/Alt Modifier sein, oder soll ein Chord grundsätzlich einen expliziten Trigger besitzen? Letzteres wäre langfristig wahrscheinlich die sauberere Engine-Abstraktion.