using System;
using System.IO;
using System.Text;
using TKingEngine.Infrastructure.Configuration.Discovery;

namespace TKingEngine.Infrastructure.Configuration.Loading
{
    /// <summary>Reads raw UTF-8 content from a discovered settings file.</summary>
    internal sealed class SettingsLoader
    {
        private static readonly UTF8Encoding Utf8 = new(
            encoderShouldEmitUTF8Identifier: false,
            throwOnInvalidBytes: true);

        public string Load(SettingsFile file)
        {
            ArgumentNullException.ThrowIfNull(file);

            if (file.State == SettingsFileState.Removed)
                throw new SettingsLoadException(
                    file,
                    new FileNotFoundException(
                        "The settings file has already been marked as removed.",
                        file.FullPath));

            try
            {
                string content = File.ReadAllText(file.FullPath, Utf8);
                file.MarkLoaded();
                return content;
            }
            catch (Exception exception) when (
                exception is FileNotFoundException
                or DirectoryNotFoundException
                or UnauthorizedAccessException
                or IOException
                or DecoderFallbackException)
            {
                if (exception is FileNotFoundException or DirectoryNotFoundException)
                    file.MarkRemoved();
                throw new SettingsLoadException(file, exception);
            }
        }
    }
}
