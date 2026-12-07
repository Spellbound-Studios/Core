// Copyright (c) Spellbound Studios. All rights reserved.

using System.Collections.Generic;

namespace Spellbound.Core.ObjectPooling {
    public abstract class ObjectPool<T> where T : class {
        private readonly Stack<T> _free = new();

        public int Available => _free.Count;

        public int MaximumRetained { get; set; }

        public T Rent() => _free.Count > 0 ? _free.Pop() : Create();

        public void Return(T item) {
            if (MaximumRetained > 0 && _free.Count >= MaximumRetained) {
                Discard(item);

                return;
            }

            Reset(item);
            _free.Push(item);
        }

        public void Prewarm(int count) {
            var target = MaximumRetained > 0 && count > MaximumRetained ? MaximumRetained : count;

            while (_free.Count < target) {
                var item = Create();
                Reset(item);
                _free.Push(item);
            }
        }

        protected abstract T Create();

        protected virtual void Reset(T item) { }

        protected virtual void Discard(T item) { }
    }
}
