using System;
using System.Collections.Generic;

namespace TKingEngine.Infrastructure.Text.Configuration;

/// <summary>Merges neutral configuration documents without knowing any domain.</summary>
internal static class ConfigurationDocumentMerger
{
    // ════════════════════════════════════════════════════════════════════════════════════
    // DOCUMENT MERGING
    // ════════════════════════════════════════════════════════════════════════════════════
    public static ConfigurationDocument? Merge(
        ConfigurationDocument? baseDocument,
        ConfigurationDocument? overrideDocument
        )
    {
        if (baseDocument is null)
            return overrideDocument;

        if (overrideDocument is null)
            return baseDocument;

        return new ConfigurationDocument(
            overrideDocument.Source,
            MergeTable(baseDocument.Root, overrideDocument.Root)
        );
    }

    // ════════════════════════════════════════════════════════════════════════════════════
    // TABLE MERGING
    // ════════════════════════════════════════════════════════════════════════════════════
    private static ConfigurationTable MergeTable(
        ConfigurationTable baseTable,
        ConfigurationTable overrideTable
        )
    {
        var values = new Dictionary<string, ConfigurationValue>(baseTable.Values);

        foreach (KeyValuePair<string, ConfigurationValue> entry in overrideTable.Values)
        {
            if (values.TryGetValue(entry.Key, out ConfigurationValue? baseValue)
                && baseValue is ConfigurationTable baseChild
                && entry.Value is ConfigurationTable overrideChild
                )
            {
                values[entry.Key] = MergeTable(baseChild, overrideChild);
            }
            else
            {
                values[entry.Key] = entry.Value;
            }
        }

        return new ConfigurationTable(values);
    }
}
