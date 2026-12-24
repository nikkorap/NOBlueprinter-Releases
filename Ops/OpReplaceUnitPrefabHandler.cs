using System;
using System.Collections.Generic;
using System.Linq;
using Mirage;
using UnityEngine;

namespace Blueprinter.Ops;

[Serializable]
public sealed class OpReplaceUnitPrefabPayload
{
    public string targetJsonKey;
    public AssetRef replacementPrefab;
    public int priority;
    public string expectedPrefabName;
}

internal static class OpReplaceUnitPrefabHandler
{
    public const string OpId = "OpReplaceUnitPrefab";

    public static void ApplyAll(IReadOnlyList<LoadedBundle> bundles)
    {
        var candidates = new List<(LoadedBundle Bundle, OpReplaceUnitPrefabPayload Payload)>();
        foreach (var bundle in bundles)
        {
            if (bundle.Manifest?.Ops == null)
                continue;

            foreach (var op in bundle.Manifest.Ops)
            {
                if (op?.opId != OpId)
                    continue;

                try
                {
                    var payload = JsonUtilities.Deserialize<OpReplaceUnitPrefabPayload>(op.payloadJson);
                    if (string.IsNullOrWhiteSpace(payload?.targetJsonKey) || payload.replacementPrefab == null)
                        throw new ArgumentException("Missing unit key or replacement prefab");

                    candidates.Add((bundle, payload));
                }
                catch (Exception ex)
                {
                    Plugin.Log.LogWarning($"[{OpId}] ({bundle.bundleName}) Invalid payload: {ex.Message}");
                }
            }
        }

        if (candidates.Count == 0)
            return;

        if (Encyclopedia.Lookup == null)
        {
            Plugin.Log.LogWarning($"[{OpId}] Unit lookup unavailable, skipping replacements");
            return;
        }

        var occupied = new HashSet<GameObject>(Encyclopedia.Lookup.Values.Where(d => d && d.unitPrefab).Select(d => d.unitPrefab));
        var winners = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var (bundle, payload) in candidates.OrderByDescending(c => c.Payload.priority).ThenBy(c => c.Bundle.bundleName, StringComparer.Ordinal).ThenBy(c => c.Payload.targetJsonKey, StringComparer.Ordinal))
        {
            var key = payload.targetJsonKey;
            try
            {
                if (winners.TryGetValue(key, out var winner))
                {
                    Plugin.Log.LogWarning($"[{OpId}] ({bundle.bundleName}) Skipping '{key}', already replaced by {winner}");
                    continue;
                }

                if (!Encyclopedia.Lookup.TryGetValue(key, out var definition) || !definition || !definition.unitPrefab)
                    throw new InvalidOperationException("Unit or original prefab missing");

                var original = definition.unitPrefab;
                if (!string.IsNullOrEmpty(payload.expectedPrefabName) && original.name != payload.expectedPrefabName)
                    throw new InvalidOperationException($"Expected '{payload.expectedPrefabName}', found '{original.name}'");

                var prefab = ResourcesAssetResolver.ResolveBundleAsset(bundle, payload.replacementPrefab) as GameObject;
                if (!prefab || occupied.Contains(prefab))
                    throw new InvalidOperationException("Replacement missing or already registered");

                if (!original.TryGetComponent<Unit>(out var source) || !prefab.TryGetComponent<Unit>(out var unit) || !source.GetType().IsInstanceOfType(unit))
                    throw new InvalidOperationException("Incompatible root Unit component");

                if (!prefab.TryGetComponent<NetworkIdentity>(out var identity) || identity.PrefabHash == 0)
                    throw new InvalidOperationException("Missing root NetworkIdentity or unassigned prefab hash");

                unit.definition = definition;
                definition.unitPrefab = prefab;
                occupied.Add(prefab);
                winners.Add(key, bundle.bundleName);
                Plugin.Log.LogInfo($"[{OpId}] ({bundle.bundleName}) {key}: {original.name} -> {prefab.name} (priority {payload.priority})");
            }
            catch (Exception ex)
            {
                Plugin.Log.LogWarning($"[{OpId}] ({bundle.bundleName}) Skipping '{key}': {ex.Message}");
            }
        }
    }
}
