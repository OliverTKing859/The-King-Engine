namespace TKingEngine.Modules.Configuration.Registry;

/// <summary>Stores configuration entries and their type-based identity.</summary>
internal sealed class ConfigRegistry
{
    // ════════════════════════════════════════════════════════════════════════════════
    // FIELDS
    // ════════════════════════════════════════════════════════════════════════════════
    private readonly Dictionary<Type, ConfigRegistration> _registrations = new();

    // ════════════════════════════════════════════════════════════════════════════════
    // PROPERTIES
    // ════════════════════════════════════════════════════════════════════════════════
    public IReadOnlyCollection<Type> RegisteredTypes
        => _registrations.Keys.ToArray();

    // ════════════════════════════════════════════════════════════════════════════════
    // CONFIGURATION REGISTRATION
    // ════════════════════════════════════════════════════════════════════════════════
    public bool Contains<TConfig>()
        where TConfig : class
        => _registrations.ContainsKey(typeof(TConfig));

    public void Register<TConfig>(TConfig configuration)
        where TConfig : class
    {
        ArgumentNullException.ThrowIfNull(configuration);

        Type type = typeof(TConfig);
        if (!_registrations.TryAdd(type, new ConfigRegistration(type, configuration)))
            throw new InvalidOperationException(
                $"Configuration type '{type.FullName}' is already registered."
                );
    }

    public bool TryGet<TConfig>(out TConfig? configuration)
        where TConfig : class
    {
        if (_registrations.TryGetValue(typeof(TConfig), out ConfigRegistration? entry))
        {
            configuration = (TConfig)entry.Value;

            return true;
        }

        configuration = null;

        return false;
    }

    public bool TryUpdate<TConfig>(TConfig configuration)
        where TConfig : class
    {
        ArgumentNullException.ThrowIfNull(configuration);

        Type type = typeof(TConfig);
        if (!_registrations.ContainsKey(type))
            return false;

        _registrations[type] = new ConfigRegistration(type, configuration);

        return true;
    }

    public bool Remove<TConfig>()
        where TConfig : class
        => _registrations.Remove(typeof(TConfig));
}
