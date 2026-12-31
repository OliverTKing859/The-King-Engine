using TKingEngine.Infrastructure.Configuration.Sources;

namespace TKingEngine.Infrastructure.Text.Configuration;

/// <summary>Persists a document through an injected format writer.</summary>
public sealed class ConfigurationDocumentFileWriter
{
    // ════════════════════════════════════════════════════════════════════════════════════
    // DOCUMENT PERSISTENCE
    // ════════════════════════════════════════════════════════════════════════════════════
    public void WriteToFile(
        ConfigurationDocument document,
        ConfigurationSource   destination,
        IConfigurationWriter  writer
        )
    {
        ArgumentNullException.ThrowIfNull(document);
        ArgumentNullException.ThrowIfNull(destination);
        ArgumentNullException.ThrowIfNull(writer);

        string? directory = Path.GetDirectoryName(destination.Path);

        if (!string.IsNullOrEmpty(directory))
            Directory.CreateDirectory(directory);

        string temporaryPath = destination.Path + ".tmp";

        try
        {
            using (FileStream stream = File.Open(
                temporaryPath,
                FileMode.Create,
                FileAccess.Write,
                FileShare.None
                )
                )
            {
                writer.Write(document, stream);
            }

            File.Move(
                temporaryPath,
                destination.Path,
                true
                );
        }

        catch (FormatException)
        {
            TryDeleteTemporaryFile(temporaryPath);
            throw;
        }

        catch (IOException)
        {
            TryDeleteTemporaryFile(temporaryPath);
            throw;
        }

        catch (Exception exception) when (exception is not OutOfMemoryException)
        {
            TryDeleteTemporaryFile(temporaryPath);
            throw new IOException(
                $"Could not write configuration '{destination.Path}'.",
                exception
                );
        }
    }

    // ════════════════════════════════════════════════════════════════════════════════════
    // TEMPORARY FILE CLEANUP
    // ════════════════════════════════════════════════════════════════════════════════════
    private static void TryDeleteTemporaryFile(string path)
    {
        try
        {
            if (File.Exists(path))
                File.Delete(path);
        }

        catch (IOException)
        {
            // ═══ Preserve the original write failure.
        }
    }
}
