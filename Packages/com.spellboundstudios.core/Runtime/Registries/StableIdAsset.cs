// Copyright (c) Spellbound Studios. All rights reserved.

using System;
using Spellbound.Core.StableIds;
using Spellbound.Core.Tooling;
using UnityEngine;

namespace Spellbound.Core.Registries {
    public abstract class StableIdAsset : ScriptableObject, IStableIdEntry {
        internal static Func<StableIdAsset, bool> KeepIdInEditor;

        [SerializeField, Immutable] private StableId id;

        public StableId Id => id;

        public static TAsset Create<TAsset>(StableId id) where TAsset : StableIdAsset {
            if (id.IsNone) {
                throw new ArgumentException(
                    $"A {typeof(TAsset).Name} needs an id other than StableId.None. Mint one in the editor, or pass " +
                    "the id the content was authored with.", nameof(id));
            }

            var asset = CreateInstance<TAsset>();
            asset.id = id;

            return asset;
        }

        internal void AssignId(StableId assigned) => id = assigned;

        internal void RaiseDuplicated() => OnDuplicated();

        protected virtual void OnValidateAsset() { }

        protected virtual void OnDuplicated() { }

#if UNITY_EDITOR
        private void Reset() => OnValidate();

        private void OnValidate() {
            if (!UnityEditor.EditorUtility.IsPersistent(this))
                return;

            var keptInEditor = KeepIdInEditor != null && KeepIdInEditor(this);

            if (!keptInEditor && id.IsNone) {
                id = StableId.Mint();
                UnityEditor.EditorUtility.SetDirty(this);
                UnityEditor.EditorApplication.delayCall += SaveMintedId;
            }

            var dirtyCount = UnityEditor.EditorUtility.GetDirtyCount(this);
            OnValidateAsset();

            if (UnityEditor.EditorUtility.GetDirtyCount(this) != dirtyCount)
                MarkDirtyAfterLoading();
        }

        private void MarkDirtyAfterLoading() {
            var entityId = GetEntityId();
            UnityEditor.EditorApplication.delayCall += () => {
                var loaded = UnityEditor.EditorUtility.EntityIdToObject(entityId);

                if (loaded != null)
                    UnityEditor.EditorUtility.SetDirty(loaded);
            };
        }

        private void SaveMintedId() {
            if (this != null)
                UnityEditor.AssetDatabase.SaveAssetIfDirty(this);
        }
#endif
    }
}
