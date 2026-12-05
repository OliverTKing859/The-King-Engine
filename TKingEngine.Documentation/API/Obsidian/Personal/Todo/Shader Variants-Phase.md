# Shader Rework – Phase 8: Shader Variants

Phase 8 behandelt Shader Variants als immutable, definierte Konfigurationen und nicht als lose
Compiler-Optionen oder Dateinamen-Konventionen.

## Identitäten

`ShaderVariantId` und `ProgramVariantId` beschreiben logische Identitäten. Der technische
`VariantConfigurationFingerprint` beschreibt ausschließlich die normalisierte Variant-Konfiguration.
Artifact Identity, Program Identity und Program Composition Fingerprint bleiben davon getrennt.

## Configuration und Defines

Variant Defines werden neutral über `ShaderDefine` mit Name und optionalem Wert modelliert. Ein Define
ohne Wert ist von einem Define mit leerem Stringwert unterscheidbar. Doppelte Define-Namen werden
abgewiesen und die Konfiguration wird deterministisch normalisiert.

Variant Configuration und allgemeine Compilation Options bleiben getrennt. Für eine Compilation werden
beide kontrolliert zu effektiven Request-Inputs zusammengeführt.

## Registries und Program Variants

Shader Variants werden über eine eigene Registry verwaltet. Gleiche IDs mit gleicher Konfiguration sind
idempotent, gleiche IDs mit abweichender Konfiguration erzeugen einen Konflikt.

Program Variants besitzen eine eigene Identity und referenzieren explizit ein Basisprogramm, Shader
Variants und bereits vorhandene Artifacts. Sie lösen keine automatische Compilation und keine implizite
Variant-Kombination aus.

## Abgrenzung

Reflection, Pipeline Variants, Scheduling, Hot Reload, Generation Tracking, automatische Variant-
Erzeugung und Backend-spezifische Variant-Verwaltung bleiben späteren Phasen vorbehalten.
