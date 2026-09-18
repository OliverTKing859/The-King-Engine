# Window System Future TODO

## Stabiler Kernstand

Die aktuellen Windows-Kernmodi sind durch logische und native Tests abgesichert:

- `Windowed`
- `BorderlessWindowed`
- `BorderlessFullscreen`
- `Fullscreen`

`ExclusiveFullscreen` bleibt ein eigener neutraler Modus und wird im aktuellen
Silk.NET-/GLFW-Backend als nicht unterstützt behandelt.

## Offene Arbeiten

- [ ] `ExclusiveFullscreen` über Windows Display-Mode APIs untersuchen und kapseln
- [ ] verfügbare Display Modes und Refresh Rates ermitteln
- [ ] Exclusive Display Mode wechseln und zuverlässig restaurieren
- [ ] Alt+Tab-, Focus-Verlust- und Rollback-Verhalten für Exclusive Fullscreen testen
- [ ] kontrollierte DPI-Wechsel zwischen unterschiedlich skalierten Monitoren automatisieren
- [ ] erweiterte Taskbar-Occlusion-Tests durchführen
- [ ] erweiterte Focus-/Activation-Tests mit mehreren sichtbaren Fenstern durchführen
- [ ] erweiterte Z-Order-Tests durchführen
- [ ] Linux/X11 Runtime-Tests durchführen
- [ ] Linux/Wayland Runtime-Tests durchführen
- [ ] macOS/Cocoa Runtime-Tests durchführen
- [ ] weitere Multi-Monitor-Szenarien automatisieren
- [ ] vollständige Content-Scale-/Framebuffer-Semantik ergänzen

## Bewusste Grenzen

- Wayland wird nicht durch X11- oder XWayland-Hacks erweitert.
- `ExclusiveFullscreen` wird nicht als normales Fullscreen oder
  `BorderlessFullscreen` emuliert.
- Die bestehende Window-/Graphics-Resize-Grenze bleibt unverändert.
- Die vorhandene primäre Runtime-Verbindung über `WindowModule.WindowId` bleibt
  bestehen, während die WindowRegistry und Plattforminstanzen per Window
  unabhängig bleiben.
