# Plan – 3D-Block + **Kamera**

### Camera Motion / Movement – neue Phasen

**Phase 11 – Camera Motion Foundation**

- Velocity
- Acceleration / Deceleration
- MaxSpeed
- VerticalSpeed
- saubere Ground-Movement-Integration
- keine statische Positionsänderung mehr
- Movement bleibt Gameplay-seitig

**Phase 12 – Camera Look & Smoothing**

- LookSensitivity
- LookSmoothing
- SmoothedLookDelta
- sanfte Mausbewegung
- Pitch-Limit
- Yaw
- Roll
- keine Input-Logik in `Camera`

**Phase 13 – Sprint & Movement Modes**

- Shift Sprint
- SprintMultiplier
- Ground Movement
- Vorbereitung für spätere Movement Modes
- noch kein Elytra-/Flugsystem

**Phase 14 – Camera Rotation & Roll Policy**

- `AllowRoll`
- Roll-Verhalten
- Roll Return
- saubere Trennung zwischen Ground Camera und späteren Kameramodi
- Camera Switching berücksichtigen

**Phase 15 – Camera Configuration**

- `CameraInputConfiguration`
- `InvertX`
- `InvertY`
- Sensitivity/Smoothing nur dort konfigurieren, wo es architektonisch sinnvoll ist
- Defaults explizit definieren statt nur `new CameraInputConfiguration()`
- EngineConfig bleibt für Engine-/Input-Konfiguration zuständig, Gameplay-Werte bleiben möglichst in CyAGame

**Phase 16 – Integration & Feel**

- Zusammenspiel von Velocity + Acceleration + Deceleration + Smoothing
- Ground Movement bei verschiedenen Pitch/Yaw-Werten
- Sprint
- Maus
- Pitch-Limit
- Roll
- Camera Switching
- DeltaTime-Verhalten
- keine Frame-/Tick-Duplikation

**Phase 17 – Architecture & Cleanup**

- alte 0.1.0.0-Konzepte nicht blind übernehmen
- keine `CameraMotionModel`-Monolithen
- keine Gameplay-Abhängigkeiten in TKE
- keine neue unnötige Runtime-/Controller-Hierarchie
- Public API minimal halten
- abschließender Architekturcheck