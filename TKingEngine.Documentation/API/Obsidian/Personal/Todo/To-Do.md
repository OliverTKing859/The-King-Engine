Nach Threading

# Instanzhaltung

- Tests einbauen, wo es relevant ist
- Logger einbauen, wo es nötig ist
- Code Struktur Konsistent anpassen
- Code nach Performance schwächen prüfen
- XML Dokumentation
- Markdown Dokumentation

# Nebenbei

- TKE.API Core: Fragen was wirkich zur Public API dazu gehört.

- Config(Window Title in Engine, nicht vorhaben)

- Alle Module sollen eine neue explizite Lifecycle Funktion bekommen, zwischen Runtime() und Disposed(), Shutdown().

- RenderThread wird nicht mit Vulkan richtig disposed.

# Bekannte Bugs

- Kamera aka Delta bewegt sich noch aber nur wenn sich der Window Mode sich verändert.

- Die Kamera kann noch immermal springen, mal leicht schnell, denke das hat immer noch was mit der Synchronisation mit den Frames zu tun.

- Es gibt immer noch Memory Leaks.

- Die Pipeline in Vulkan ist noch nicht zu 100% mit dem Multithreading angekommen. Die THreads Render Disposed sich nach Vulkan, normalerweise müsste es sich während Vulkan sich schließen.