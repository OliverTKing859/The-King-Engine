

using Silk.NET.Vulkan;
using System;
using System.IO;

namespace TKingEngine.Infrastructure.Graphics.Vulkan.Resources.Shader
{
    public sealed unsafe class VulkanShaderModule : IDisposable
    {
        private readonly Vk vkApi;
        private readonly Device vkDevice;

        public ShaderModule Handle { get; private set; }

        public VulkanShaderModule(
            Vk vkApi,
            Device vkDevice,
            string shaderPath
            )
        {
            this.vkApi = vkApi;
            this.vkDevice = vkDevice;

            Create(shaderPath);
        }

        private void Create(string shaderPath)
        {
            byte[] shaderCode =
                File.ReadAllBytes(shaderPath);

            fixed (byte* shaderCodePtr = shaderCode)
            {
                ShaderModuleCreateInfo shaderModuleCreateInfo = new()
                {
                    SType = StructureType.ShaderModuleCreateInfo,

                    CodeSize = (nuint)shaderCode.Length,

                    PCode = (uint*)shaderCodePtr
                };

                if (vkApi.CreateShaderModule(
                    vkDevice,
                    &shaderModuleCreateInfo,
                    null,
                    out ShaderModule shaderModule) != Result.Success)
                {
                    throw new InvalidOperationException(
                        $"Failed to create shader module: {shaderPath}");
                }

                Handle = shaderModule;
            }
        }

        public void Dispose()
        {
            vkApi.DestroyShaderModule(
                vkDevice,
                Handle,
                null
            );
        }
    }
}
