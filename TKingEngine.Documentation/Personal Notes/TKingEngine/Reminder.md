```txt
[INFO][ROOT:Orchestrator] Running module dispose phase (reverse order)
[INFO][ROOT:RendererModule] Dispose started
[INFO][RENDER:Manager] RenderManager disposed.
[INFO][VULKAN:RendererBackend] VulkanRendererBackend disposing.
[DEBUG][VULKAN:DeviceContext] DeviceWaitIdle completed.
[DEBUG][VULKAN:VertexBuffer] Vertex buffer destroyed.
[DEBUG][VULKAN:Scene] Scene resources destroyed.
[DEBUG][VULKAN:GraphicsPipeline] Graphics pipeline destroyed.
[DEBUG][VULKAN:Synchronization] Destroyed Vulkan synchronization primitives (Fence, RenderFinishedSemaphore, ImageAvailableSemaphore).
[DEBUG][VULKAN:CommandBuffer] Freed Vulkan command buffer.
[DEBUG][VULKAN:CommandPool] Destroyed Vulkan command pool.
[DEBUG][VULKAN:Swapchain] Destroying Vulkan swapchain resources.
[DEBUG][VULKAN:FrameBuffer] Framebuffers destroyed.
[DEBUG][VULKAN:RenderPass] Destroyed Vulkan render pass.
[DEBUG][VULKAN:Swapchain] All image views destroyed.
[DEBUG][VULKAN:Swapchain] Destroyed Swapchain Handle
[INFO][VULKAN:Swapchain] Vulkan swapchain destroyed.
[DEBUG][VULKAN:SwapchainManager] Vulkan Swapchain destroyed.
[INFO][VULKAN:DeviceContext] VulkanDeviceContext disposed.
[DEBUG][VULKAN:Surface] Vulkan surface destroyed.
[DEBUG][VULKAN:DebugMessenger] Debug messenger destroyed.
[DEBUG][VULKAN:Instance] Vulkan Instance destroyed.
[INFO][ROOT:RendererModule] Dispose completed
[INFO][ROOT:CursorModule] Dispose skipped
[INFO][ROOT:InputModule] Dispose started
[DEBUG][INPUT:Manager] InputManager disposing: 2 device(s)
[DEBUG][INPUT:ActionMap] ActionMap 'Gameplay' destroyed
[DEBUG][INPUT:Registry] All input maps cleared
[DEBUG][INPUT:KeyboardDevice] Keyboard events unregistered
[DEBUG][INPUT:InputDevice] Silk.NET Keyboard (via GLFW) disposed
[DEBUG][INPUT:MouseDevice] Mouse events unregistered
[DEBUG][INPUT:InputDevice] Silk.NET Mouse (via GLFW) disposed
[DEBUG][INPUT:Manager] InputManager disposed
[INFO][ROOT:InputModule] Dispose completed
[INFO][ROOT:WindowModule] Dispose skipped
[INFO][ROOT:Orchestrator] Module dispose phase completed
[INFO][CORE:EngineLoop] TKingEngine shutdown initiated.
[DEBUG][CORE:EngineLifeCycle] Disposing systems: 0
[INFO][CORE:EngineLifeCycle] All systems disposed.
[INFO][CORE:EngineLoop] TKingEngine shutdown completed.
```

```txt
[INFO][CORE:EngineLoop] TKingEngine shutdown initiated.
[DEBUG][CORE:EngineLifeCycle] Disposing systems: 0
[INFO][CORE:EngineLifeCycle] All systems disposed.
[INFO][CORE:EngineLoop] TKingEngine shutdown completed.
```

Der EngineLoop ist sein eigenes System und Orchestrator macht sozusagen sein eigenen Cycle. Normalerweise sollte es im Loop erst mit dem Shutdown initiiert werden,
und dann fängt die geschichte an und dann wird am Ende gesagt TKingEngine ist fertig mit dem Shutdown.

Der Orchestrator soll aber vom Grund so bleiben.