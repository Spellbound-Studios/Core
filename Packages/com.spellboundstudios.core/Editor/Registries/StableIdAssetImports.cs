// Copyright (c) Spellbound Studios. All rights reserved.

using UnityEditor;

namespace Spellbound.Core.Registries.Editor {
    internal sealed class StableIdAssetImports : AssetPostprocessor {
        private static void OnPostprocessAllAssets(string[] importedAssets, string[] deletedAssets,
            string[] movedAssets, string[] movedFromAssetPaths) {
            StableIdAssetLedger.Receive(importedAssets);
        }
    }
}
