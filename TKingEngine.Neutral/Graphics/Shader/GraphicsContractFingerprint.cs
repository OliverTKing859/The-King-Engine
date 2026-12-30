using System.Security.Cryptography;
using System.Text;

namespace TKingEngine.Neutral.Graphics.Shader;

/// <summary>
///     Computes the canonical fingerprint identity shared by all backend-neutral shader
///     contracts (resource layouts, pipeline layouts and pipeline descriptions).
/// </summary>
/// <remarks>
///     Every contract serializes its identity-relevant data through a <see cref="BinaryWriter"/>
///     and delegates the resulting hash to this helper, so all contracts agree on exactly one
///     fingerprint format (<c>sha256:{lowercase hex}</c>) instead of duplicating it per class.
/// </remarks>
internal static class GraphicsContractFingerprint
{
    // ════════════════════════════════════════════════════════════════════════════════
    // COMPUTE
    // ════════════════════════════════════════════════════════════════════════════════
    /// <summary>
    ///     Serializes the identity data through the supplied writer and returns the
    ///     canonical SHA-256 fingerprint of the resulting bytes.
    /// </summary>
    /// <param name="writeIdentityData">Writes the contract's identity-relevant data.</param>
    /// <returns>The fingerprint string in the form <c>sha256:{lowercase hex}</c>.</returns>
    public static string Compute(Action<BinaryWriter> writeIdentityData)
    {
        ArgumentNullException.ThrowIfNull(writeIdentityData);

        using var stream = new MemoryStream();

        using (var writer = new BinaryWriter(
            stream,
            Encoding.UTF8,
            leaveOpen: true
            ))
        {
            writeIdentityData(writer);
        }

        return Hash(stream.ToArray());
    }

    // ════════════════════════════════════════════════════════════════════════════════
    // HASH
    // ════════════════════════════════════════════════════════════════════════════════
    /// <summary>
    ///     Returns the canonical fingerprint string for already serialized identity data.
    /// </summary>
    /// <param name="identityData">The serialized identity bytes.</param>
    /// <returns>The fingerprint string in the form <c>sha256:{lowercase hex}</c>.</returns>
    public static string Hash(ReadOnlySpan<byte> identityData)
        => $"sha256:{Convert.ToHexString(SHA256.HashData(identityData)).ToLowerInvariant()}";
}
