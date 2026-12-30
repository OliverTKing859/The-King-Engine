using System.Reflection;

using TKingEngine.Internal.Composition;

namespace TKingEngine.Core.Module.Registry;

/// <summary>Stores module instances and their deterministic registration order for Core.</summary>
public sealed class ModuleRegistry : IModuleRegistry
{
    private readonly Dictionary<Type, IModule>                _byType = new();
    private readonly List<IModule>                            _ordered = new();
    private readonly HashSet<string>                          _names = new(StringComparer.Ordinal);
    private readonly Dictionary<Type, List<ContractProvider>> _contracts = new();

    public sealed record ContractProvider(Type ContractType, object Instance, ModuleContractPolicyAttribute Policy);

    internal IReadOnlyList<IModule> OrderedModules => _ordered;

    /// <inheritdoc />
    public void Register<TModule>(TModule module) where TModule : class, IModule
    {
        ArgumentNullException.ThrowIfNull(module);

        Type moduleType = module.GetType();
        if (_byType.ContainsKey(moduleType))
            throw new InvalidOperationException(
                $"A module of type '{moduleType.FullName}' is already registered."
                );

        if (_names.Contains(module.Name))
            throw new InvalidOperationException(
                $"A module named '{module.Name}' is already registered."
                );

        KeyValuePair<Type, ModuleContractPolicyAttribute>[] contracts = moduleType.GetInterfaces()
            .Select(contract => (Contract: contract, Policy: contract.GetCustomAttribute<ModuleContractPolicyAttribute>()))
            .Where(static pair => pair.Policy is not null)
            .Select(static pair => new KeyValuePair<Type, ModuleContractPolicyAttribute>(pair.Contract, pair.Policy!))
            .ToArray();

        foreach ((Type contractType, ModuleContractPolicyAttribute policy) in contracts)
        {
            if (!string.Equals(
                policy.Provider,
                GetPolicyModuleName(module),
                StringComparison.Ordinal
                )
                && !string.Equals(
                    policy.Provider,
                    "Composition",
                    StringComparison.Ordinal
                    ))
                throw new InvalidOperationException(
                    $"Module '{module.Name}' cannot register '{contractType.FullName}' owned by '{policy.Provider}'."
                    );
        }

        _names.Add(module.Name);
        _byType.Add(moduleType, module);
        _ordered.Add(module);

        foreach ((Type contractType, ModuleContractPolicyAttribute policy) in contracts)
        {
            if (!_contracts.TryGetValue(contractType, out List<ContractProvider>? providers))
            {
                providers = new List<ContractProvider>();
                _contracts.Add(contractType, providers);
            }

            providers.Add(new ContractProvider(
                contractType,
                module,
                policy
                )
            );
        }
    }

    internal bool TryGet(Type moduleType, out IModule? module)
        => _byType.TryGetValue(moduleType, out module);

    internal IReadOnlyList<ContractProvider> GetContractProviders(Type contractType)
        => _contracts.TryGetValue(contractType, out List<ContractProvider>? providers)
            ? providers
            : Array.Empty<ContractProvider>();

    private static string GetPolicyModuleName(IModule module)
        => module.Name == "UI" ? "UserInterface" : module.Name;
}
