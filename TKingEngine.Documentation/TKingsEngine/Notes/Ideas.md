# Idea

## Core

### Logger

Category-based Logging machen

Beispiel:

[ROOT]
[INPUT]
[WINDOW]
[RENDERER]
[VULKAN]
[PHYSICS]
[AUDIO]

UND:

[DEBUG]
[INFO]
[WARN]

Dann kannst du später sowas machen:

Disable: INPUT.DEBUG
Enable: RENDERER.DEBUG

## Module

## Root

- `EngineComposition` jedes Module eventuell mit einem IEngineModlue registrieren lassen