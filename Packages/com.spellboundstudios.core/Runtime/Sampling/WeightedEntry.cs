// Copyright (c) Spellbound Studios. All rights reserved.

using System;
using UnityEngine;

namespace Spellbound.Core.Sampling {
    [Serializable]
    public struct WeightedEntry<T> {
        public T candidate;
        [Min(0)] public int weight;
    }
}
