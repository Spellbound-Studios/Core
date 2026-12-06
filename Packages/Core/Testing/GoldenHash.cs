// Copyright (c) Spellbound Studios. All rights reserved.

using System;
using System.Buffers.Binary;
using System.Globalization;
using System.Text;
using Spellbound.Core.Hashing;
using Unity.Collections;
using Unity.Collections.LowLevel.Unsafe;

namespace Spellbound.Core.Testing {
    public readonly struct GoldenHash {
        private readonly ulong _state;
        private readonly bool _begun;

        private GoldenHash(ulong state) {
            _state = state;
            _begun = true;
        }

        public static GoldenHash Start() {
            return new GoldenHash(StableHash.Fnv1A64Offset);
        }

        public ulong Value => _begun ? _state : StableHash.Fnv1A64Offset;

        public string Hexadecimal => Value.ToString("x16", CultureInfo.InvariantCulture);

        public GoldenHash Append(ReadOnlySpan<byte> bytes) {
            return new GoldenHash(StableHash.Fnv1A64(bytes, Value));
        }

        public GoldenHash Append(byte value) {
            Span<byte> bytes = stackalloc byte[1];
            bytes[0] = value;
            return Append(bytes);
        }

        public GoldenHash Append(int value) {
            return Append(unchecked((uint)value));
        }

        public GoldenHash Append(uint value) {
            Span<byte> bytes = stackalloc byte[sizeof(uint)];
            BinaryPrimitives.WriteUInt32LittleEndian(bytes, value);
            return Append(bytes);
        }

        public GoldenHash Append(long value) {
            return Append(unchecked((ulong)value));
        }

        public GoldenHash Append(ulong value) {
            Span<byte> bytes = stackalloc byte[sizeof(ulong)];
            BinaryPrimitives.WriteUInt64LittleEndian(bytes, value);
            return Append(bytes);
        }

        public GoldenHash Append(float value) {
            return Append(BitConverter.SingleToInt32Bits(value));
        }

        public GoldenHash Append(double value) {
            return Append(BitConverter.DoubleToInt64Bits(value));
        }

        public GoldenHash Append(string value) {
            var bytes = string.IsNullOrEmpty(value) ? Array.Empty<byte>() : Encoding.UTF8.GetBytes(value);
            return Append(bytes.Length).Append(new ReadOnlySpan<byte>(bytes));
        }

        public GoldenHash Append<T>(NativeArray<T> values) where T : unmanaged {
            if (!values.IsCreated || values.Length == 0) {
                return this;
            }

            return Append(values.Reinterpret<byte>(UnsafeUtility.SizeOf<T>()).AsReadOnlySpan());
        }

        public override string ToString() {
            return Hexadecimal;
        }
    }
}
