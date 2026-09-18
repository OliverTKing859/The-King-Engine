using System;
using TKingEngine.API.Module.Window;
using TKingEngine.Infrastructure.Configuration.Models;
using TKingEngine.Internal.Graphics.Config;
using TKingEngine.Internal.Window.Config;

namespace TKingEngine.Composition.Configuration.Mapping
{
    /// <summary>Maps known engine settings sections to existing typed TKE records.</summary>
    internal sealed class EngineSettingsMapper
    {
        private const string WindowSection = "Window";
        private const string GraphicsSection = "Graphics";

        private const string TitleKey = "Title";
        private const string WidthKey = "Width";
        private const string HeightKey = "Height";
        private const string ResizableKey = "Resizable";
        private const string ModeKey = "Mode";
        private const string VSyncKey = "VSync";

        public MappedEngineSettings Map(ConfigurationDocument? document)
        {
            if (document is null)
                return Defaults();

            return new MappedEngineSettings(
                MapWindow(document),
                MapGraphics(document));
        }

        private static WindowConfig MapWindow(ConfigurationDocument document)
        {
            WindowConfig result = new();
            ConfigurationTable? section = GetSection(document, WindowSection);

            if (section is null)
                return result;

            if (TryGet(section, TitleKey, out ConfigurationValue raw))
                result = result with { Title = ReadString(document, WindowSection, TitleKey, raw) };
            if (TryGet(section, WidthKey, out raw))
                result = result with { Width = ReadInt32(document, WindowSection, WidthKey, raw) };
            if (TryGet(section, HeightKey, out raw))
                result = result with { Height = ReadInt32(document, WindowSection, HeightKey, raw) };
            if (TryGet(section, ResizableKey, out raw))
                result = result with { Resizable = ReadBoolean(document, WindowSection, ResizableKey, raw) };
            if (TryGet(section, ModeKey, out raw))
                result = result with { Mode = ReadEnum<WindowMode>(document, WindowSection, ModeKey, raw) };

            return result;
        }

        private static GraphicsConfig MapGraphics(ConfigurationDocument document)
        {
            GraphicsConfig result = new();
            ConfigurationTable? section = GetSection(document, GraphicsSection);

            if (section is not null
                && TryGet(section, VSyncKey, out ConfigurationValue raw))
                result = result with
                {
                    VSync = ReadBoolean(document, GraphicsSection, VSyncKey, raw)
                };

            return result;
        }

        private static ConfigurationTable? GetSection(
            ConfigurationDocument document,
            string sectionName)
        {
            if (!document.Root.Values.TryGetValue(sectionName, out ConfigurationValue? value))
                return null;

            if (value is ConfigurationTable table)
                return table;

            throw MappingError(
                document,
                sectionName,
                sectionName,
                GetRawValue(value),
                typeof(ConfigurationTable));
        }

        private static bool TryGet(
            ConfigurationTable section,
            string key,
            out ConfigurationValue value)
        {
            if (section.Values.TryGetValue(key, out ConfigurationValue? candidate)
                && candidate is not null)
            {
                value = candidate;
                return true;
            }

            value = null!;
            return false;
        }

        private static string ReadString(
            ConfigurationDocument document,
            string section,
            string key,
            ConfigurationValue value)
        {
            if (GetRawValue(value) is string result)
                return result;

            throw MappingError(document, section, key, GetRawValue(value), typeof(string));
        }

        private static bool ReadBoolean(
            ConfigurationDocument document,
            string section,
            string key,
            ConfigurationValue value)
        {
            if (GetRawValue(value) is bool result)
                return result;

            throw MappingError(document, section, key, GetRawValue(value), typeof(bool));
        }

        private static int ReadInt32(
            ConfigurationDocument document,
            string section,
            string key,
            ConfigurationValue value)
        {
            object? raw = GetRawValue(value);

            try
            {
                return raw switch
                {
                    byte number => number,
                    sbyte number => number,
                    short number => number,
                    ushort number => number,
                    int number => number,
                    uint number when number <= int.MaxValue => (int)number,
                    long number when number >= int.MinValue && number <= int.MaxValue => (int)number,
                    ulong number when number <= int.MaxValue => (int)number,
                    _ => throw MappingError(document, section, key, raw, typeof(int))
                };
            }
            catch (SettingsMappingException)
            {
                throw;
            }
            catch (Exception exception)
            {
                throw MappingError(document, section, key, raw, typeof(int), exception);
            }
        }

        private static TEnum ReadEnum<TEnum>(
            ConfigurationDocument document,
            string section,
            string key,
            ConfigurationValue value)
            where TEnum : struct, Enum
        {
            object? raw = GetRawValue(value);

            if (raw is string text)
            {
                if (typeof(TEnum) == typeof(WindowMode)
                    && string.Equals(text, "Borderless", StringComparison.OrdinalIgnoreCase))
                    return (TEnum)(object)WindowMode.WindowedBorderless;

                if (typeof(TEnum) == typeof(WindowMode)
                    && string.Equals(text, "ExclusiveFullscreen", StringComparison.OrdinalIgnoreCase))
                    return (TEnum)(object)WindowMode.FullscreenExclusive;

                if (Enum.TryParse(text, ignoreCase: true, out TEnum result)
                    && Enum.IsDefined(result))
                    return result;
            }

            throw MappingError(document, section, key, raw, typeof(TEnum));
        }

        private static object? GetRawValue(ConfigurationValue value)
            => value is ConfigurationScalar scalar
                ? scalar.Value
                : value;

        private static SettingsMappingException MappingError(
            ConfigurationDocument document,
            string section,
            string key,
            object? value,
            Type expectedType,
            Exception? innerException = null)
            => new(document, section, key, value, expectedType, innerException);

        private static MappedEngineSettings Defaults()
            => new(new WindowConfig(), new GraphicsConfig());
    }
}
