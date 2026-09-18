using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using TKingEngine.API.Module.Window;
using TKingEngine.Composition.Configuration.Adapter;
using TKingEngine.Composition.Configuration.Runtime;
using TKingEngine.Infrastructure.Configuration.Formats.Toml;
using TKingEngine.Infrastructure.Configuration.Models;
using TKingEngine.Infrastructure.Configuration.Sources;
using TKingEngine.Infrastructure.Configuration.Writer;

namespace TKingEngine.Composition.Configuration.Persistence
{
    /// <summary>
    /// Persists an explicit, already validated runtime settings snapshot.
    /// It does not validate, apply, watch, or commit settings.
    /// </summary>
    internal sealed class SettingsWriter
    {
        public void WriteEngineSettings(
            string settingsRootPath,
            RuntimeSettingsState state)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(settingsRootPath);
            ArgumentNullException.ThrowIfNull(state);

            ConfigurationDocument document = CreateEngineDocument(settingsRootPath, state);
            new TomlConfigurationWriter().WriteToFile(document, document.Source);
        }

        public string SerializeEngineSettings(
            string settingsRootPath,
            RuntimeSettingsState state)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(settingsRootPath);
            ArgumentNullException.ThrowIfNull(state);

            ConfigurationDocument document = CreateEngineDocument(settingsRootPath, state);
            using var stream = new MemoryStream();
            new TomlConfigurationWriter().Write(document, stream);
            return Encoding.UTF8.GetString(stream.ToArray());
        }

        private static ConfigurationDocument CreateEngineDocument(
            string settingsRootPath,
            RuntimeSettingsState state)
        {
            var source = new ConfigurationSource(
                System.IO.Path.Combine(settingsRootPath, "Engine.toml"));
            var values = new Dictionary<string, object?>(StringComparer.Ordinal)
            {
                ["Window"] = new Dictionary<string, object?>(StringComparer.Ordinal)
                {
                    ["Title"] = state.Window.Title,
                    ["Width"] = state.Window.Width,
                    ["Height"] = state.Window.Height,
                    ["Resizable"] = state.Window.Resizable,
                    ["Mode"] = state.Window.Mode switch
                    {
                        WindowMode.BorderlessWindowed => "BorderlessWindowed",
                        WindowMode.ExclusiveFullscreen => "ExclusiveFullscreen",
                        _ => state.Window.Mode.ToString()
                    }
                },
                ["Graphics"] = new Dictionary<string, object?>(StringComparer.Ordinal)
                {
                    ["VSync"] = state.Graphics.VSync
                }
            };

            return ConfigurationDataAdapter.ToDocument(
                source,
                new TKingEngine.Internal.Configuration.ConfigurationData(values));
        }
    }
}
