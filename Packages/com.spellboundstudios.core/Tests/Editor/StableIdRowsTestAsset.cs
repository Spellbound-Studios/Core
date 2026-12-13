// Copyright (c) Spellbound Studios. All rights reserved.

using System;
using System.Collections.Generic;
using Spellbound.Core.Registries;
using Spellbound.Core.StableIds;

namespace Spellbound.Core.Editor.Tests {
    [Serializable]
    public struct StableIdTestRow {
        public StableId id;
        public string label;
    }

    public class StableIdRowsTestAsset : StableIdAsset {
        public List<StableIdTestRow> rows = new List<StableIdTestRow>();

        protected override void OnValidateAsset() {
#if UNITY_EDITOR
            if (StableIdRows.EnsureUnique(rows, row => row.id, (row, id) => {
                    row.id = id;
                    return row;
                }) > 0)
                UnityEditor.EditorUtility.SetDirty(this);
#endif
        }
    }
}
