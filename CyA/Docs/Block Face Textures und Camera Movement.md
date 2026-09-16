# CyA: Block-Face-Texturen und Camera Movement

## Block-Face-Texturen

Die Spiegelung entstand in `CyAGame.CreateCubeVertices()`, nicht im Shader und nicht im Texture-Sampling. Die Side-Faces verwendeten eine zur gewünschten räumlichen Orientierung invertierte U-Richtung.

Korrigiert wurden die U-Koordinaten der vier vertikalen Faces:

- Front (`-Z`)
- Back (`+Z`)
- Left (`-X`)
- Right (`+X`)

Die Vertex-Reihenfolge, Indices, Winding Order und V-Koordinaten bleiben unverändert. Top und Bottom wurden nicht verändert.

## Camera Movement

Die vorherige Bewegung normalisierte den kombinierten `(forward, right, up)`-Vektor. Bei horizontaler und vertikaler Eingabe wurde dadurch die horizontale Geschwindigkeit reduziert.

Jetzt werden die Ebenen getrennt behandelt:

```text
Horizontal X/Z -> eigene Target Velocity und Acceleration/Deceleration
Vertical Y     -> eigene Target Velocity und Acceleration/Deceleration
```

Die resultierenden Geschwindigkeiten werden erst nach der getrennten Glättung kombiniert.

Aktuelle Parameter:

```text
HorizontalAccelerationRate = 12
HorizontalDecelerationRate = 9
VerticalAccelerationRate   = 6
VerticalDecelerationRate   = 5
```

Die Berechnung bleibt delta-time-basiert über:

```text
1 - exp(-rate * deltaTime)
```

Dadurch wird horizontale Bewegung etwas direkter, vertikale Bewegung stärker gedämpft und keine Achse durch die andere künstlich verlangsamt.
