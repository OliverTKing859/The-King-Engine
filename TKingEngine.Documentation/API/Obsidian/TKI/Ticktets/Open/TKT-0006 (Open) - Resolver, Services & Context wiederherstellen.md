# Ticket

- Name: Graphics – Resolver, Services & Context wiederherstellen
    
- Datum: 07.09.2026
    
- Typ: Fixed Ticket
    

---

# Data

- Thema: Korrektur der Graphics-Architektur und Wiederherstellung des bestehenden TKE-Patterns für Resolver, Services und Context.
    
- Bug: In `TKE.Graphics` wurde eine `IGraphicsBackendFactory` / `GraphicsBackendFactory` eingeführt, die die bisherige TKE-Architektur mit Resolver, Services und Context ersetzt bzw. deren Verantwortung übernimmt. Diese Factory-Struktur entspricht nicht der vorgesehenen TKE-Architektur und soll vollständig entfernt werden.
    

---

# Info

- Fehler:
    
    - `TKE.Graphics` verwendet aktuell eine Backend-Factory als zentrale Auflösungs-/Erzeugungslogik.
        
    - Dieses Pattern passt nicht zur bestehenden TKE-Architektur.
        
    - Das Input-System verwendet bereits das gewünschte Konzept mit **Resolver, Services und Context** innerhalb von `TKE.Infrastructure`.
        
    - Die Graphics-Schicht soll sich architektonisch an diesem bestehenden TKE-Pattern orientieren und keine parallele Factory-Architektur einführen.
        
    - `EngineBootstrapper` wurde durch die neue Factory-Struktur entsprechend verändert und muss wieder auf die vorgesehene Resolver-/Service-Struktur zurückgeführt werden.
        
    - `ServiceBackend` fehlt aktuell und muss wieder Bestandteil der Architektur werden.
        
    - Es soll keine neue Factory als Ersatz für den Resolver entstehen.
        
- Aufgabe:
    
    1. Die gesamte neu eingeführte Graphics-Backend-Factory-Struktur entfernen:
        
        - `IGraphicsBackendFactory`
            
        - konkrete Graphics-Backend-Factory-Implementierungen
            
        - Factory-Abhängigkeiten in `GraphicsManager`
            
        - Factory-Abhängigkeiten in `EngineBootstrapper`
            
        - weitere ausschließlich für diese Factory eingeführte Strukturen.
            
    2. Den **Resolver** wieder gemäß der bestehenden TKE-Architektur in `TKE.Infrastructure` implementieren bzw. wiederherstellen.
        
    3. Die bestehende Architektur des Input-Systems als Referenz verwenden:
        
        - Resolver
            
        - Services
            
        - Context
            
        - ServiceBackend
            
    4. `ServiceBackend` wiederherstellen und korrekt in die Service-/Resolver-Struktur integrieren.
        
    5. `EngineBootstrapper` wieder auf die bestehende Resolver-/Service-/Context-Architektur umstellen.
        
    6. `EngineBootstrapper` darf die Graphics-Backend-Auflösung nicht über eine separate Factory durchführen.
        
    7. Die Verantwortung soll wieder entsprechend dem TKE-Architekturprinzip über Resolver und Services erfolgen.
        
    8. Bestehende funktionierende Lifecycle-Strukturen von `GraphicsModule`, `RendererModule` und den übrigen Modulen möglichst erhalten. Es soll ausschließlich die fehlerhafte Factory-Struktur korrigiert werden.
        
    9. Keine neue parallele Abstraktion einführen, die funktional nur ein Ersatz für den Resolver ist.
        
    10. Abhängigkeiten und Namespaces nach der Änderung vollständig bereinigen.
        
    11. Prüfen, dass keine Referenzen auf die entfernte Factory zurückbleiben.
        
    12. Projekt kompilieren und vorhandene Tests ausführen.
        
- Referenzen:
    
    - Bestehende Resolver-/Services-/Context-Architektur des Input-Systems unter `TKE.Infrastructure`.
        
    - `ServiceBackend` innerhalb der bestehenden TKE-Infrastruktur.
        
    - `EngineBootstrapper` als zentrale Stelle für die Engine-Initialisierung.
        
    - Aktuelle Graphics-Implementierung unter `TKE.Graphics`.
        
    - Aktueller `GraphicsManager`.
        
    - Aktuelle `IGraphicsBackend`-Abstraktion.
        
    - Bestehende `GraphicsModule`-/`RendererModule`-Lifecycle-Struktur.
        

---

# Goal

- Ziel:
    
    - `TKE.Graphics` soll vollständig in die bestehende TKE-Architektur integriert sein.
        
    - Die neu eingeführte Factory-Struktur soll vollständig verschwinden.
        
    - Backend-/Service-Auflösung soll wieder über das etablierte **Resolver → Services → Context / ServiceBackend**-Pattern erfolgen.
        
    - `TKE.Infrastructure` soll wieder die dafür vorgesehenen Infrastruktur-Verantwortlichkeiten besitzen.
        
    - `EngineBootstrapper` soll wieder mit der vorgesehenen Resolver-/Service-Struktur arbeiten.
        
    - Es darf keine zweite, parallele Factory-basierte Dependency-/Backend-Auflösungsarchitektur neben dem bestehenden TKE-System existieren.
        
    - Die bereits funktionierende Graphics-Lifecycle-Integration soll dabei erhalten bleiben.
        

---

# Addition

- Zusatz Informationen:
    
    - **Architekturtreue hat Priorität vor einer einfachen funktionalen Lösung.**
        
    - Nicht versuchen, den Resolver lediglich unter einem anderen Namen oder als Factory neu zu implementieren.
        
    - Der bestehende Resolver aus der TKE-Infrastruktur ist das gewünschte Pattern.
        
    - Das Input-System dient als konkrete architektonische Referenz.
        
    - `ServiceBackend`, Services und Context gehören wieder in dieses bestehende Konzept.
        
    - Keine God-Class und keine neue zentrale Factory als Ersatz schaffen.
        
    - Bestehende funktionierende Teile der Graphics-Schicht nicht unnötig neu schreiben.
        
    - Die Aufgabe ist primär eine **Architekturkorrektur**, keine erneute komplette Graphics-Migration.
        
    - Nach Abschluss muss die Codebasis frei von der zuvor eingeführten `GraphicsBackendFactory`-Struktur sein.
        
    - Bei Unsicherheit über die konkrete Implementierung soll die bestehende Resolver-/Service-Struktur des Input-Systems als maßgebliche Referenz untersucht und entsprechend übernommen werden.