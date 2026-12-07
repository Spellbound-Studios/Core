// Copyright (c) Spellbound Studios. All rights reserved.

using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Spellbound.Core.Tooling {
    [Serializable]
    public sealed class ObservableArray<T> : IList<T>, ISerializationCallbackReceiver {
        [SerializeField] private List<T> serializedItems;
        [SerializeField] private int length;

        public delegate void ObservableArrayChanged(ObservableArrayChange<T> change);

        public event ObservableArrayChanged onChanged;

        private T[] _inner;

        public ObservableArray(int size) {
            _inner = new T[size];
            length = size;

            serializedItems = new List<T>(size);

            for (var i = 0; i < size; i++)
                serializedItems.Add(default);
        }

        public void OnBeforeSerialize() {
            length = _inner.Length;
            serializedItems.Clear();
            serializedItems.Capacity = _inner.Length;

            foreach (var t in _inner)
                serializedItems.Add(t);
        }

        public void OnAfterDeserialize() {
            serializedItems ??= new List<T>();
            _inner = new T[serializedItems.Count];
            serializedItems.CopyTo(_inner);
            length = _inner.Length;
        }

        public T this[int index] {
            get {
                if (index < 0 || index >= length)
                    throw new IndexOutOfRangeException();

                return _inner[index];
            }
            set {
                if (index < 0 || index >= length)
                    throw new IndexOutOfRangeException();

                if (EqualityComparer<T>.Default.Equals(_inner[index], value))
                    return;

                _inner[index] = value;

                InvokeChange(new ObservableArrayChange<T>(ObservableArrayOperation.Set, value, index));
            }
        }

        public int Length {
            get => _inner.Length;
            set => Resize(value);
        }

        public int Count => _inner.Length;

        public bool IsReadOnly => false;

        public void Clear() {
            Array.Clear(_inner, 0, length);
            InvokeChange(new ObservableArrayChange<T>(ObservableArrayOperation.Clear));
        }

        public void Resize(int newSize) {
            if (newSize < 0)
                throw new ArgumentOutOfRangeException(nameof(newSize));

            if (newSize == _inner.Length)
                return;

            Array.Resize(ref _inner, newSize);

            serializedItems.Clear();
            serializedItems.Capacity = newSize;

            foreach (var val in _inner)
                serializedItems.Add(val);

            length = _inner.Length;
            InvokeChange(new ObservableArrayChange<T>(ObservableArrayOperation.Resize));
        }

        public T[] ToArray() {
            var result = new T[_inner.Length];
            Array.Copy(_inner, result, _inner.Length);

            return result;
        }

        public void CopyTo(T[] array, int arrayIndex) {
            if (array == null)
                throw new ArgumentNullException(nameof(array));

            if (arrayIndex < 0)
                throw new ArgumentOutOfRangeException(nameof(arrayIndex));

            if (array.Length - arrayIndex < length)
                throw new ArgumentException("Destination array is not long enough.");

            Array.Copy(_inner, 0, array, arrayIndex, _inner.Length);
        }

        public int IndexOf(T item) {
            for (var i = 0; i < _inner.Length; i++) {
                if (EqualityComparer<T>.Default.Equals(_inner[i], item))
                    return i;
            }

            return -1;
        }

        public bool Contains(T item) => IndexOf(item) != -1;

        public void Add(T item) =>
                throw new NotSupportedException(
                    "ObservableArray does not support insertion. Use Resize and Set operations instead.");

        public void Insert(int index, T item) =>
                throw new NotSupportedException(
                    "ObservableArray does not support insertion. Use Resize and Set operations instead.");

        public bool Remove(T item) =>
                throw new NotSupportedException(
                    "ObservableArray does not support insertion. Use Resize and Set operations instead.");

        public void RemoveAt(int index) =>
                throw new NotSupportedException(
                    "ObservableArray does not support insertion. Use Resize and Set operations instead.");

        public IEnumerator<T> GetEnumerator() => ((IEnumerable<T>)_inner).GetEnumerator();
        IEnumerator IEnumerable.GetEnumerator() => _inner.GetEnumerator();

        private void InvokeChange(ObservableArrayChange<T> change) => onChanged?.Invoke(change);
    }

    public enum ObservableArrayOperation {
        Set,
        Clear,
        Resize
    }

    public readonly struct ObservableArrayChange<T> {
        public ObservableArrayOperation Operation { get; }
        public T NewValue { get; }
        public int Index { get; }

        public ObservableArrayChange(ObservableArrayOperation operation, T newVal = default, int index = -1) {
            Operation = operation;
            NewValue = newVal;
            Index = index;
        }

        public override string ToString() => $"New: {NewValue}\nIndex: {Index}\nOperation: {Operation}";
    }
}