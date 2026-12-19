// Copyright (c) Spellbound Studios. All rights reserved.

using System.Collections.Generic;
using Spellbound.Core.Simulation;
using UnityEngine;

namespace Spellbound.Core.Sampling {
    public abstract class WeightedTableAsset<T> : ScriptableObject where T : class {
        [SerializeField] private WeightedTable<T> table = new();

        public WeightedTable<T> Table => table ??= new WeightedTable<T>();

        public bool TryPick(System.Random rng, out T candidate) => Table.TryPick(rng, out candidate);

        public List<T> Sample(int count, System.Random rng, bool withReplacement = false) =>
                Table.Sample(count, rng, withReplacement);

        public List<T> Sample(int count, SeededStream stream, bool withReplacement = false) =>
                Table.Sample(count, stream, withReplacement);
    }
}
