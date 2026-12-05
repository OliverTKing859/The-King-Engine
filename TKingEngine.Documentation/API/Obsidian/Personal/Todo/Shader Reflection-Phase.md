# Shader Rework – Phase 9: Reflection & Logical Interface Validation

Phase 9 etabliert ein eigenes, compiler- und backend-neutrales Reflection-System.

## Architektur

`ShaderReflectionResult` ist ein eigenständiges immutable Ergebnis und wird über die konkrete
`ShaderArtifactId`, das Reflection-Schema und die Reflector-Identity identifiziert. Reflection-
Diagnostics und Compilation-Diagnostics bleiben getrennt.

Das neutrale Reflection-Modell beschreibt Entry Points, Shader Interfaces, Resource Bindings,
logische Resource Layouts, Specialization Constants und Compute Workgroup-Informationen. Vulkan-
Descriptor-Objekte und andere native GPU-Layouts sind kein Bestandteil dieses Modells.

## Eigener SPIR-V-Analyzer

Die Infrastructure enthält einen eigenen modularen SPIR-V-Reader und Analyzer. Er verarbeitet die
SPIR-V-Binärstruktur, Typen, Decorations, Entry Points, Interfaces, Ressourcen und Workgroup-Daten
und übersetzt die Ergebnisse in die neutralen Reflection-Verträge. Nicht unterstützte oder ungültige
Konstrukte werden über Reflection-Diagnostics sichtbar gemacht.

Es wird keine externe Shader-Reflection-Bibliothek verwendet.

## Validation

Graphics- und Compute-Programs werden getrennt validiert. Die Reflection-basierte Validation ergänzt
die strukturelle Program-Validation aus Phase 7. Fehlende Reflection Results führen nicht zu einer
unbemerkten erfolgreichen Program-Validation.

## Abgrenzung

Native Vulkan-/OpenGL-/DX12-Layouts, GPU-Pipelines, Device-Limits, Runtime-Specialization, Dispatch,
Hot Reload, Scheduling und GPU-Caching bleiben späteren Phasen vorbehalten.
