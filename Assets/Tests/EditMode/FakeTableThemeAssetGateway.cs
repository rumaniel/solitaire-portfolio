using System;
using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using Data.Table;
using Gateway.Table;
using UnityEngine;

namespace Tests.EditMode
{
    /// <summary>In-memory gateway: returns a distinct TableThemeAsset per reference, records Release calls.
    /// References in <see cref="Failing"/> throw on load, simulating an unreachable remote bundle.</summary>
    internal class FakeTableThemeAssetGateway : ITableThemeAssetGateway
    {
        private readonly Dictionary<TableThemeAssetReference, TableThemeAsset> assets = new();
        public readonly List<TableThemeAssetReference> Released = new();
        public readonly HashSet<TableThemeAssetReference> Failing = new();
        public int LoadCalls { get; private set; }

        private TableThemeAsset GetOrCreate(TableThemeAssetReference reference)
        {
            if (!assets.TryGetValue(reference, out var asset))
            {
                asset = ScriptableObject.CreateInstance<TableThemeAsset>();
                assets[reference] = asset;
            }
            return asset;
        }

        public UniTask<TableThemeAsset> LoadAsync(TableThemeAssetReference reference)
        {
            LoadCalls++;
            if (Failing.Contains(reference))
                return UniTask.FromException<TableThemeAsset>(new InvalidOperationException($"Simulated load failure for '{reference.AssetGUID}'."));
            return UniTask.FromResult(GetOrCreate(reference));
        }

        public void Release(TableThemeAssetReference reference) => Released.Add(reference);
    }
}
