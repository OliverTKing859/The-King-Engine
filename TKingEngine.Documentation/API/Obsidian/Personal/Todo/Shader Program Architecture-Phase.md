# Shader Rework – Phase 7: Shader Program Architecture

Phase 7 etabliert Logical Shader Programs unabhängig von Compiler- und Backend-Implementierungen.

## Program-Modell

`ShaderProgramId` beschreibt die dauerhafte logische Identität eines Programs. Der Composition
Fingerprint beschreibt unabhängig davon die konkrete Zusammensetzung aus Program-Kind, Shader-Stages
und `ShaderArtifactId`-Referenzen.

Graphics und Compute besitzen getrennte Program-Modelle und getrennte Validierungsregeln. Graphics
Programs verwenden eine erweiterbare Stage-Zuordnung. Compute Programs referenzieren genau ein
Compute-Artifact.

## Composition und Publication

Program Definitions dürfen unvollständig sein. Die Composition löst Artifact IDs über die bestehende
Artifact Registry auf, validiert Stage- und Program-Regeln und veröffentlicht nur erfolgreich
komponierte immutable Programs in der separaten Program Registry.

Artifact Identity und Program Identity bleiben getrennt. Ein Artifact kann von mehreren Programs
verwendet werden.

## Abgrenzung

Graphics-/Compute-Pipelines, Reflection, Resource Interfaces, Backend-Capabilities, GPU-Ressourcen,
Hot Reload, Scheduling und Variant-Lifecycle sind nicht Bestandteil dieser Phase.
