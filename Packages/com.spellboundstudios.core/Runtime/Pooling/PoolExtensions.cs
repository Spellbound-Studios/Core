// Copyright (c) Spellbound Studios. All rights reserved.

using UnityEngine.Pool;

namespace Spellbound.Core.Pooling {
    public static class PoolExtensions {
        public static void Prewarm<T>(this IObjectPool<T> pool, int count) where T : class {
            using (ListPool<T>.Get(out var items)) {
                for (var index = 0; index < count; index++) {
                    items.Add(pool.Get());
                }

                foreach (var item in items) {
                    pool.Release(item);
                }
            }
        }
    }
}
