// Copyright (c) Spellbound Studios. All rights reserved.

using System;
using System.Collections.Generic;

namespace Spellbound.Core.StableIds {
    public static class StableIdRows {
        public static int EnsureUnique<TRow>(IList<TRow> rows, Func<TRow, StableId> idOf,
            Func<TRow, StableId, TRow> withId) {
            if (rows == null) {
                throw new ArgumentNullException(nameof(rows));
            }

            if (idOf == null) {
                throw new ArgumentNullException(nameof(idOf));
            }

            if (withId == null) {
                throw new ArgumentNullException(nameof(withId));
            }

            var seen = new HashSet<StableId>();
            var changed = 0;

            for (var index = 0; index < rows.Count; index++) {
                var row = rows[index];
                var id = idOf(row);

                if (!id.IsNone && seen.Add(id)) {
                    continue;
                }

                StableId minted;

                do {
                    minted = StableId.Mint();
                } while (!seen.Add(minted));

                rows[index] = withId(row, minted);
                changed++;
            }

            return changed;
        }

        public static bool TryFindDuplicate<TRow>(IReadOnlyList<TRow> rows, Func<TRow, StableId> idOf,
            out int firstIndex, out int duplicateIndex) {
            if (rows == null) {
                throw new ArgumentNullException(nameof(rows));
            }

            if (idOf == null) {
                throw new ArgumentNullException(nameof(idOf));
            }

            var firstIndexOf = new Dictionary<StableId, int>();

            for (var index = 0; index < rows.Count; index++) {
                var id = idOf(rows[index]);

                if (id.IsNone) {
                    continue;
                }

                if (firstIndexOf.TryGetValue(id, out var earlier)) {
                    firstIndex = earlier;
                    duplicateIndex = index;
                    return true;
                }

                firstIndexOf.Add(id, index);
            }

            firstIndex = -1;
            duplicateIndex = -1;
            return false;
        }
    }
}
