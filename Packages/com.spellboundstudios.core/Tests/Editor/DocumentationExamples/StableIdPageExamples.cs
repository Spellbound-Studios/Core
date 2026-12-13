// Copyright (c) Spellbound Studios. All rights reserved.

using System;
using System.Collections.Generic;
using Spellbound.Core.Hashing;
using Spellbound.Core.Logging;
using Spellbound.Core.StableIds;

namespace Spellbound.Core.Editor.Tests.DocumentationExamples {
    [Serializable]
    public struct LootRow {
        public StableId id;
        public int weight;
    }

    public static class StableIdPageExamples {
        public static void HashTextOrBytes() {
            var key = StableHash.Fnv1A64("palette.warm");
            var combined = StableHash.Fnv1A64(new byte[] { 1, 2, 3 }, key);
        }

        public static void ReadTheId(ColorPalette palette) {
            var id = palette.Id;
            Log.Info(palette.name + " has the id " + id + ".");
        }

        public static void ParseAnId() {
            if (StableId.TryParse("00000000075BCD15", out var parsed)) {
                Log.Info("Read the id " + parsed.Value + ".");
            }
        }

        public static void KeepRowIdsUnique(List<LootRow> rows) {
            var changed = StableIdRows.EnsureUnique(rows, row => row.id, (row, fresh) => {
                row.id = fresh;
                return row;
            });
        }

        public static void PackAnId(ColorPalette palette) {
            Span<byte> buffer = stackalloc byte[8];
            StableIdPacker.Write(ref buffer, palette.Id);
        }
    }
}
