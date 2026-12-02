using TKingEngine.Internal.Shader.Stage;
using TKingEngine.Internal.Shader.Domain;

namespace TKingEngine.Internal.Shader.Artifacts
{
    /// <summary>
    ///     Backend-neutral compiled shader artifact produced by the shader domain.
    /// </summary>
    /// <remarks>
    ///     This is the current compatibility representation used by the graphics bootstrap
    ///     path. It implements the neutral artifact contract without introducing a compiler
    ///     integration redesign in this phase.
    /// </remarks>
    public sealed class CompiledShaderArtifact : IShaderArtifact
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // PROPERTIES
        // ════════════════════════════════════════════════════════════════════════════════
        public ShaderStage Stage { get; }

        public string Name { get; }

        public string EntryPoint { get; }

        public string BinaryFormat { get; }

        public ReadOnlyMemory<byte> Bytecode { get; }

        /// <inheritdoc />
        public ReadOnlyMemory<byte> Data => Bytecode;

        /// <inheritdoc />
        public ShaderArtifactId Id { get; }

        /// <inheritdoc />
        public ShaderCompilationRequestId? Request { get; }

        /// <inheritdoc />
        public ShaderArtifactFormat Format { get; }

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════
        public CompiledShaderArtifact(
            ShaderStage          stage,
            ReadOnlyMemory<byte> bytecode,
            string               name)
            : this(stage, bytecode, name, "main", "Unknown")
        { }

        public CompiledShaderArtifact(
            ShaderStage          stage,
            ReadOnlyMemory<byte> bytecode,
            string               name,
            string               entryPoint,
            string               binaryFormat)
            : this(
                new ShaderArtifactId($"legacy:{name}:{stage}:{entryPoint}:{binaryFormat}"),
                request: null,
                stage,
                bytecode,
                name,
                entryPoint,
                binaryFormat)
        { }

        /// <summary>
        ///     Creates the current compatibility artifact with explicit domain identity metadata.
        /// </summary>
        public CompiledShaderArtifact(
            ShaderArtifactId artifactId,
            ShaderCompilationRequestId? request,
            ShaderStage stage,
            ReadOnlyMemory<byte> bytecode,
            string name,
            string entryPoint,
            string binaryFormat)
        {
            ArgumentNullException.ThrowIfNull(name);
            ArgumentNullException.ThrowIfNull(entryPoint);
            ArgumentNullException.ThrowIfNull(binaryFormat);
            if (!artifactId.IsValid)
                throw new ArgumentException("The artifact identity is invalid.", nameof(artifactId));

            Stage = stage;
            Bytecode = bytecode.ToArray();
            Name = name;
            EntryPoint = entryPoint;
            BinaryFormat = binaryFormat;

            Id = artifactId;
            Request = request;
            Format = new ShaderArtifactFormat(binaryFormat);
        }
    }
}
