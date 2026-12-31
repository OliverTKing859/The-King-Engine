# Graphics Buffer Descriptor

## Zweck

`GraphicsBufferDescriptor` beschreibt die neutralen Anforderungen und Präferenzen eines GPU-Buffers. Die Beschreibung trennt GPU-Nutzung, CPU-Zugriff, erwartetes Updateverhalten und grobe Speicherpräferenzen.

## Eigenschaften

`GraphicsBufferUsage` ist ein kombinierbares Flags-Modell. Es enthält aktuell `Vertex`, `Index`, `Uniform`, `Storage`, `Indirect`, `TransferSource` und `TransferDestination`.

`GraphicsBufferCpuAccess` beschreibt ausschließlich den erforderlichen CPU-Zugriff: `None`, `Read`, `Write` oder `ReadWrite`. Die Eigenschaft garantiert kein direktes Mapping, keine Persistenz und keine Host-Coherence.

`GraphicsBufferUpdateMode` ist eine Backend-Hinweisinformation. Die aktuellen Werte sind `Static`, `Occasional`, `Frequent`, `PerFrame` und `GpuGenerated`. Der Wert legt keine konkrete Speicher- oder Synchronisationsstrategie fest.

`GraphicsBufferMemoryPreference` bietet mit `Auto`, `DeviceLocalPreferred` und `HostVisiblePreferred` eine grobe Präferenz. Vulkan-Memory-Types, `MemoryPropertyFlags`, Mapping, Coherence, Flush und Invalidate bleiben Backend-Verantwortung.

## Erzeugung

Statische Mesh-Vertex- und Indexbuffer verwenden ihre jeweilige GPU-Nutzung zusammen mit `TransferDestination` und bevorzugen device-local Speicher. Das Vulkan-Backend initialisiert sie weiterhin über den vorhandenen Transferpfad.

Overlay-Vertex- und Indexbuffer verwenden ihre jeweilige GPU-Nutzung mit `CPUAccess.Write`, `UpdateMode.PerFrame` und `HostVisiblePreferred`. Das Backend kann sie direkt mappen oder eine andere geeignete Upload-Strategie verwenden.

## Updates

`GraphicsDevice.WriteBuffer` ist nur für Descriptoren mit CPU-Schreibzugriff zulässig. Die Operation garantiert keine GPU-Synchronisation. Der Aufrufer muss sicherstellen, dass die GPU den betroffenen Bereich nicht gleichzeitig verwendet.

## Transfers und Synchronisation

Ein Buffer muss für einen Upload als `TransferDestination` beschrieben sein. `GraphicsBufferUsage` beschreibt mögliche GPU-Nutzungen, nicht den aktuellen Resource State. Der Vulkan-Transferpfad leitet sein Ziel aus den Usage-Flags ab, ohne ein vollständiges Resource-State-System einzuführen.

Interne Staging-Ressourcen bleiben Bestandteil des Backend- und Transfersystems. Sie müssen nicht als öffentliche Buffer-Klassifikation modelliert werden.

## Backend-Grenze

Die neutrale Graphics-API kennt keine Vulkan-Usage-Flags, Memory-Types oder Mappingdetails. Das Backend validiert unterstützte Kombinationen und entscheidet über Buffer-Usage, Speicherplatzierung, Mapping, Coherence und interne Transferstrategien.
