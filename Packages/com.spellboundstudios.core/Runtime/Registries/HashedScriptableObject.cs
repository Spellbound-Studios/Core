// Copyright (c) Spellbound Studios. All rights reserved.

using Spellbound.Core.Hashing;
using Spellbound.Core.Tooling;
using UnityEngine;

namespace Spellbound.Core.Registries {
    public abstract class HashedScriptableObject : ScriptableObject, IRegistryEntry {
        [SerializeField, Immutable] private string guid;
        [SerializeField, Immutable] private uint hash;

        public string Guid => guid;
        public uint Hash => hash;

#if UNITY_EDITOR
        private void OnValidate() => Restamp();

        internal void Restamp() {
            var assetPath = UnityEditor.AssetDatabase.GetAssetPath(this);

            if (string.IsNullOrEmpty(assetPath))
                return;

            var dirty = false;
            var fileName = System.IO.Path.GetFileNameWithoutExtension(assetPath);

            if (name != fileName) {
                name = fileName;
                dirty = true;
            }

            var assetGuid = UnityEditor.AssetDatabase.GUIDFromAssetPath(assetPath).ToString();
            var isNewAsset = string.IsNullOrEmpty(guid);

            if (guid != assetGuid) {
                guid = assetGuid;
                dirty = true;
            }

            var newHash = StableHash.Fnv1A32(guid);

            if (hash != newHash) {
                hash = newHash;
                dirty = true;
                HashCollisionGuard.Check(this, assetPath, isNewAsset);
            }

            if (dirty)
                UnityEditor.EditorUtility.SetDirty(this);

            OnValidateAsset();
        }

        protected virtual void OnValidateAsset() { }
#endif
    }
}
