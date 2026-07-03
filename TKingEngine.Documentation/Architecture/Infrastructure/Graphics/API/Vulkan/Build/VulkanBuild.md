```mermaid
flowchart TD
    subgraph BOOT["🏁 Bootstrap  —  TKingEngine.Root"]
        direction TB
        A["IGame — Program Entry"]
        B["EngineBootstrap.Build()"]
        C["EngineOrchestrator.Create()"]
        D["Module Registration\nWindowModule · InputModule · CursorModule · RendererModule"]
        E["Pre-Runtime Lifecycle\nBuild() → Config() → Wire() → Validate()"]
        F["Service Registration\nIRendererBackendServices = RendererBackendServices"]
        A --> B --> C --> D --> E --> F
    end

    subgraph ACTIVATE["🔌 Activate Phase  —  RendererModule"]
        direction TB
        H["IRendererBackendServices\n.CreateResolver(windowHandle, eventBus, logger)"]
        I["Resolver.Resolve(EngineConfig.Graphics)"]
        J["VulkanFactory : IRendererFactory\n.Create(settings, windowHandle)"]
        K["VulkanBackend : IRendererBackend\n★ no GPU resources yet"]
        L["RenderManager  +  Runtime Loop Registration"]
        H --> I --> J --> K --> L
    end

    subgraph CTX["📦 VulkanContext  —  TKingEngine.Infrastructure  &lpar;Composition Root&rpar;"]
        direction TB
        V0["VulkanBackend.Initialize()\n→ new VulkanContext(logger, windowHandle, eventBus)"]
        C1["①  VulkanDeviceContext\nVk.GetApi()  ·  VulkanInstance  &lpar;VkInstance&rpar;  ·  VulkanDebugMessenger"]
        C2["②  VulkanSurface  &lpar;VkSurfaceKHR&rpar;"]
        C3["③  VulkanPhysicalLogicalDevice  ·  Queue Families"]
        C4["④  VulkanSwapchainManager"]
        C5["⑤  VulkanCommandPool  ·  CommandBuffer  ·  CommandRecorder"]
        C6["⑥  VulkanSynchronization  &lpar;Fences / Semaphores&rpar;"]
        C7["⑦  Swapchain Build  →  RenderPass Handle"]
        C8["⑧  VulkanGraphicsPipeline\nPipelineLayout  ·  SPIR-V vert/frag  ·  Fixed-Function State"]
        C9["⑨  VulkanScene  &lpar;Vertex + Index Buffers&rpar;"]
        C10["⑩  VulkanRendererResources  &lpar;Data Container, no Ownership&rpar;"]
        C11["⑪  KhrSwapchain Extension"]
        C12["⑫  VulkanRenderer  🖥️"]
        V0 --> C1 --> C2 --> C3 --> C4 --> C5 --> C6 --> C7 --> C8 --> C9 --> C10 --> C11 --> C12
    end

    GAME["🎮  game.Initialize&lpar;GameContext&rpar;  →  Frame Loop Running"]

    F      -->|"⚡ Window.Loaded Event"| H
    L      -->|"Backend.Initialize()"| V0
    C12    --> GAME
```