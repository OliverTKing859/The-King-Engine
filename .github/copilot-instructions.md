# Copilot Instructions

# CyA - Create your Adventure | Projekt Introduction

## Projekt
DAS große Voxel-Game in C# 14 / .NET 10 mit Silk.NET.
ZIEL: Eines der besten, stabilsten und performantesten Voxel-Games of all Time.

## Tech Stack
- C# 14 / .NET 10
- Silk.NET für Input, Windowing, OpenGL, Vulkan
- Einen Backend Grafik API, OpenGL, Vulkan, DirectX12
- KEINE eigenen Math-S (Außer wenn es keinen anderen Weg gibt)
- Nullable enabled

## Architektur Prinzipien
- Manuelles explizites DI - KEINE anderen Expansions (Beispiel: Microsoft.Extensions.DependencyInjection)
- Konstruktorbasierte Abhängigkeiten via GameStartup.cs
- Event Bus für Kommunikation zwischen Systemen
- Interfaces für alle externen Abhängigkeiten
- Keine Singletons - Kein globaler State
- Updateable für jeden Manager das Interfaces implementieren

## Kommentar Stil

// ══════════════════════════════════════════════════
// ABSCHNITTS-HEADER
// ══════════════════════════════════════════════════

// ═══ Einzeiliger Inline-Kommentar

/// <summary>
/// XML Summary für alle public Members.
/// </summary>

## Logger Format

Logger.Info("[SYSTEM] Nachricht");
Logger.Warn("[SYSTEM] Warnung");
Logger.Error("[SYSTEM] Fehler");

// System immer in Caps: CHUNK, CAMERA, RENDER, TEXTURE

## Namespace Struktur
Create_your_Adventure.Source.[Bereich].[Unterbereich]

## Code Regeln
- Keine Magic Numbers - benannte Konstanten
- sealed für nicht vererbbare Klassen
- Pattern Matching bevorzugen
- Target-typed new() bevorzugen
- Keine unnötigen Abstraktionen
- ArrayPool statt List<T> im Hot-Path
- Span<T> und stackalloc für temporäre lokale Arrays
- Silk.NET APIs bevorzugen

## Was er NICHT tun sollte
- Keine Implementierung ohne explizite Anfrage
- Keine Microsoft DI (oder andere)
- Keine eigenen Math-Structs erfinden
- Keine Features erfinden die nicht existieren
- Immer PseudoCode zuerst
- Bitte nicht alles auf einmal versuchen zu denken, bei großer Engine und Game Struktur EXTREM gefährlich und Migräne anfällig

## Scope Kontrolle
Bevor du antwortest, bestimm den Scope der Anfrage:

- ANALYSE -> keine Implementierung
- DESIGN -> nur Struktur, kein Code
- IMPELMENTIERUNG -> nur wenn explizit angefordert

Wenn Scope unklar ist:
-> Nachfragen stellen, NICHT RATEN

## Output Regeln
- Kleine unnötigen Erklärungen
- Nur relevante Informationen
- Struktur immer einheiten (Header, Listen, Tabellen)
- Keine Wiederholungen
- Kein „AI Gelaber“

## Dependency Regeln
- JEde Abhängigkeit muss im Konstruktor sichtbar sein
- Keine versteckte Abhängigkeiten
- Keine statischen Zugriffe auf andere Systeme
- Keine indirekten Couplings (z. b. Zugriff über Manager ohne Interface)

Wenn ein System mehr als 3 Abhängigkeiten hat:
-> als Architekturproblem markieren

## Performance Regeln
Optimierungen nur anwenden wenn:

- Code im Hot-Path läuft (Update Loop, Meshing, Rendering)
- oder explizit angefordert

Keine Nutzung von:
- Span<T>
- stackalloc
- ArrayPool

ohne Begründung warum es notwendig ist

## PseudoCode Regeln

Immer zuerst:

1. Logik in PseudoCode darstellen
2. Struktur eklären (kurz)
3. Erst dann C# Code (nur wenn angefordert)

Kein direktes Coding ohne vorherige Struktur

## Validierung vor Antwort

Bevor du antwortest, prüfe:

- Wird eine bestehende Regel verletzt?
- Wird unnötige Komplexität hinzugefügt?
- Ist die Lösung minimal und passen zum aktuellen System?

Wenn nein:
-> Antwort anpassen

## ARCHITEKTUR ZIEL

Alle Vorschläge müssen folgende Ziele unterstützen:

- Hohe Performance
- Geringe Kopplung
- Hohe Erweiterbarkeit
- Klare Verantwortlichkeiten
