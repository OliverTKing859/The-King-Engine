using TKingEngine.Core.Module.Registry;

namespace TKingEngine.Core.Module.Context;

/// <summary>Core-owned read-only view over the module registry.</summary>
public sealed class ModuleContext(ModuleRegistry registry, IModule consumer) : IModuleContext
{
    private readonly ModuleRegistry _registry = registry ?? throw new ArgumentNullException(nameof(registry));
    private readonly IModule        _consumer = consumer ?? throw new ArgumentNullException(nameof(consumer));

    /// <inheritdoc />
    public TModule Get<TModule>() where TModule : class, IModule
    {
        if (_registry.TryGet(typeof(TModule), out IModule? module))
        {
            EnsureModuleDependency(module);

            return (TModule)module;
        }

        throw new InvalidOperationException(
            $"Module '{typeof(TModule).FullName}' is not registered in this engine composition."
            );
    }

    /// <inheritdoc />
    public bool TryGet<TModule>(out TModule? module) where TModule : class, IModule
    {
        if (_registry.TryGet(typeof(TModule), out IModule? registered))
        {
            EnsureModuleDependency(registered);
            module = (TModule)registered;

            return true;
        }

        module = null;

        return false;
    }

    /// <inheritdoc />
    public bool Has<TModule>() where TModule : class, IModule
    {
        if (!_registry.TryGet(typeof(TModule), out IModule? module))
            return false;

        EnsureModuleDependency(module);

        return true;
    }

    /// <inheritdoc />
    public TContract GetContract<TContract>() where TContract : class
    {
        IReadOnlyList<TContract> contracts = GetContracts<TContract>();

        return contracts.Count switch
        {
            1 => contracts[0],
            0 => throw new InvalidOperationException(
                $"No module contract '{typeof(TContract).FullName}' is registered."
                ),
            _ => throw new InvalidOperationException(
                $"More than one provider registered module contract '{typeof(TContract).FullName}'; use GetContracts<T>()."
                )
        };
    }

    /// <inheritdoc />
    public bool TryGetContract<TContract>(out TContract? contract) where TContract : class
    {
        IReadOnlyList<TContract> contracts = GetContracts<TContract>();
        if (contracts.Count > 1)
            throw new InvalidOperationException(
                $"More than one provider registered module contract '{typeof(TContract).FullName}'; use GetContracts<T>()."
                );

        contract = contracts.Count == 1 ? contracts[0] : null;

        return contract is not null;
    }

    /// <inheritdoc />
    public IReadOnlyList<TContract> GetContracts<TContract>() where TContract : class
    {
        IReadOnlyList<ModuleRegistry.ContractProvider> providers = _registry.GetContractProviders(typeof(TContract));
        foreach (ModuleRegistry.ContractProvider provider in providers)
            EnsureContractConsumer(provider);

        return providers.Select(static provider => (TContract)provider.Instance).ToArray();
    }

    private void EnsureModuleDependency(IModule provider)
    {
        if (ReferenceEquals(provider, _consumer)
            || _consumer.Dependencies.Contains(provider.Name, StringComparer.Ordinal))
            return;

        throw new InvalidOperationException(
            $"Module '{_consumer.Name}' requested module '{provider.Name}' without declaring it in IModule.Dependencies."
            );
    }

    private void EnsureContractConsumer(ModuleRegistry.ContractProvider provider)
    {
        string consumerName = _consumer.Name == "UI" ? "UserInterface" : _consumer.Name;
        if (string.Equals(
            provider.Policy.Provider,
            consumerName,
            StringComparison.Ordinal
            )
            || provider.Policy.Consumers.Contains(consumerName, StringComparer.Ordinal))
            return;

        throw new InvalidOperationException(
            $"Module '{_consumer.Name}' is not an allowed consumer of '{provider.ContractType.FullName}'."
            );
    }
}
