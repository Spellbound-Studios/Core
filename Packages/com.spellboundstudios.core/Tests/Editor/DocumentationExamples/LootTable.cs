// Copyright (c) Spellbound Studios. All rights reserved.

using System.Collections.Generic;
using Spellbound.Core.Registries;
using Spellbound.Core.StableIds;

namespace Spellbound.Core.Editor.Tests.DocumentationExamples {
    public sealed class LootTable : StableIdAsset {
        public List<LootRow> rows = new List<LootRow>();

        protected override void OnValidateAsset() {
#if UNITY_EDITOR
            if (StableIdRows.EnsureUnique(rows, row => row.id, (row, fresh) => {
                    row.id = fresh;
                    return row;
                }) > 0) {
                UnityEditor.EditorUtility.SetDirty(this);
            }
#endif
        }
    }
}
