// Copyright (c) Spellbound Studios. All rights reserved.

#if UNITY_EDITOR
using Spellbound.Core.Logging;
using UnityEditor;

namespace Spellbound.Core.Registries {
    public static class HashedAssetTools {
        [MenuItem("Tools/Spellbound/Restamp All Hashed Assets")]
        private static void RestampAll() {
            var guids = AssetDatabase.FindAssets("t:HashedScriptableObject");

            foreach (var guid in guids) {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                var asset = AssetDatabase.LoadAssetAtPath<HashedScriptableObject>(path);

                if (asset != null)
                    asset.Restamp();
            }

            AssetDatabase.SaveAssets();
            Log.Info($"Restamped {guids.Length} hashed assets.");
        }
    }
}
#endif
