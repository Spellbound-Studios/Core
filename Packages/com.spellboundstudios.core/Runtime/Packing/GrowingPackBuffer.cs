// Copyright (c) Spellbound Studios. All rights reserved.

using System;
using System.Buffers;
using System.Collections.Generic;
using System.Runtime.InteropServices;

namespace Spellbound.Core.Packing {
    internal static unsafe class GrowingPackBuffer {
        internal struct Region {
            public bool Active;
            public byte* Stack;
            public byte[] Rented;
            public int Capacity;
            public int FirstRentBytes;
            public int MaximumPayloadBytes;
            public Type PayloadType;
            public int OutgrownStart;
        }

        [ThreadStatic] private static Region _current;
        [ThreadStatic] private static List<byte[]> _outgrown;

        public static int Capacity => _current.Capacity;

        public static Region EnterStack(byte* stack, int capacity, in PackingLimits limits, Type payloadType) {
            new Span<byte>(stack, capacity).Clear();
            var previous = _current;
            _current = new Region {
                Active = true,
                Stack = stack,
                Capacity = capacity,
                FirstRentBytes = limits.FirstRentBytes,
                MaximumPayloadBytes = limits.MaximumPayloadBytes,
                PayloadType = payloadType,
                OutgrownStart = _outgrown?.Count ?? 0
            };
            return previous;
        }

        public static Region EnterRented(byte[] rented, int capacity, in PackingLimits limits, Type payloadType) {
            rented.AsSpan(0, capacity).Clear();
            var previous = _current;
            _current = new Region {
                Active = true,
                Rented = rented,
                Capacity = capacity,
                FirstRentBytes = limits.FirstRentBytes,
                MaximumPayloadBytes = limits.MaximumPayloadBytes,
                PayloadType = payloadType,
                OutgrownStart = _outgrown?.Count ?? 0
            };
            return previous;
        }

        public static ReadOnlySpan<byte> Written(int remaining) {
            var written = _current.Capacity - remaining;
            return _current.Rented != null
                ? new ReadOnlySpan<byte>(_current.Rented, 0, written)
                : new ReadOnlySpan<byte>(_current.Stack, written);
        }

        public static PooledPackedBytes Detach(int remaining) {
            var written = _current.Capacity - remaining;
            var rented = _current.Rented;
            _current.Rented = null;
            return new PooledPackedBytes(rented, written);
        }

        public static Region Suspend() {
            var previous = _current;
            _current = default;
            return previous;
        }

        public static void Resume(in Region previous) {
            _current = previous;
        }

        public static void Leave(in Region previous) {
            var rented = _current.Rented;
            var outgrownStart = _current.OutgrownStart;
            _current = previous;

            if (rented != null) {
                ArrayPool<byte>.Shared.Return(rented);
            }

            if (_outgrown == null || _outgrown.Count <= outgrownStart) {
                return;
            }

            for (var index = outgrownStart; index < _outgrown.Count; index++) {
                ArrayPool<byte>.Shared.Return(_outgrown[index]);
            }

            _outgrown.RemoveRange(outgrownStart, _outgrown.Count - outgrownStart);
        }

        public static bool TryGrow(ref Span<byte> buffer, int byteCount) {
            if (!_current.Active || !IsTail(buffer)) {
                return false;
            }

            var written = _current.Capacity - buffer.Length;
            var needed = (long)written + byteCount;

            if (needed > _current.MaximumPayloadBytes) {
                throw new PayloadLimitException(_current.PayloadType, _current.MaximumPayloadBytes);
            }

            var size = Math.Max(needed, Math.Max((long)_current.Capacity * 2, _current.FirstRentBytes));
            size = Math.Min(size, _current.MaximumPayloadBytes);
            var grown = ArrayPool<byte>.Shared.Rent((int)size);
            var previous = _current.Rented;

            if (previous != null) {
                new ReadOnlySpan<byte>(previous, 0, written).CopyTo(grown);
                _outgrown ??= new List<byte[]>();
                _outgrown.Add(previous);
            }
            else {
                new ReadOnlySpan<byte>(_current.Stack, written).CopyTo(grown);
            }

            _current.Rented = grown;
            _current.Stack = null;
            _current.Capacity = Math.Min(grown.Length, _current.MaximumPayloadBytes);
            buffer = grown.AsSpan(written, _current.Capacity - written);
            buffer.Clear();
            return true;
        }

        private static bool IsTail(Span<byte> buffer) {
            fixed (byte* tail = &MemoryMarshal.GetReference(buffer))
            fixed (byte* rented = _current.Rented) {
                var start = _current.Rented != null ? rented : _current.Stack;
                return tail + buffer.Length == start + _current.Capacity;
            }
        }
    }
}
