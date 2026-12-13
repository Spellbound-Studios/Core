// Copyright (c) Spellbound Studios. All rights reserved.

using Spellbound.Core.StableIds;

namespace Spellbound.Core.Editor.Tests {
    public sealed class StableIdRowsRenewedTestAsset : StableIdRowsTestAsset {
        protected override void OnDuplicated() {
            for (var index = 0; index < rows.Count; index++) {
                var row = rows[index];
                row.id = StableId.Mint();
                rows[index] = row;
            }
        }
    }
}
