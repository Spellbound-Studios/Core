// Copyright (c) Spellbound Studios. All rights reserved.

using System;

namespace Spellbound.Core.Hashing {
    public static class StableHash {
        public const ulong Fnv1A64Offset = 14695981039346656037UL;
        public const ulong Fnv1A64Prime = 1099511628211UL;

        private const uint Fnv1A32Offset = 2166136261u;
        private const uint Fnv1A32Prime = 16777619u;
        private const int ReplacementCharacter = 0xFFFD;
        private const int LongestUtf8Sequence = 4;

        public static uint Fnv1A32(string value) {
            if (string.IsNullOrEmpty(value)) {
                return 0u;
            }

            var hash = Fnv1A32Offset;
            Span<byte> encoded = stackalloc byte[LongestUtf8Sequence];

            for (var index = 0; index < value.Length; index++) {
                var length = EncodeUtf8(value, ref index, encoded);
                hash = Fnv1A32(encoded.Slice(0, length), hash);
            }

            return hash;
        }

        public static uint Fnv1A32(ReadOnlySpan<byte> bytes) {
            return Fnv1A32(bytes, Fnv1A32Offset);
        }

        public static ulong Fnv1A64(string value) {
            if (string.IsNullOrEmpty(value)) {
                return 0UL;
            }

            var hash = Fnv1A64Offset;
            Span<byte> encoded = stackalloc byte[LongestUtf8Sequence];

            for (var index = 0; index < value.Length; index++) {
                var length = EncodeUtf8(value, ref index, encoded);
                hash = Fnv1A64(encoded.Slice(0, length), hash);
            }

            return hash;
        }

        public static ulong Fnv1A64(ReadOnlySpan<byte> bytes) {
            return Fnv1A64(bytes, Fnv1A64Offset);
        }

        public static ulong Fnv1A64(ReadOnlySpan<byte> bytes, ulong hash) {
            for (var index = 0; index < bytes.Length; index++) {
                hash ^= bytes[index];
                hash *= Fnv1A64Prime;
            }

            return hash;
        }

        private static uint Fnv1A32(ReadOnlySpan<byte> bytes, uint hash) {
            for (var index = 0; index < bytes.Length; index++) {
                hash ^= bytes[index];
                hash *= Fnv1A32Prime;
            }

            return hash;
        }

        private static int EncodeUtf8(string value, ref int index, Span<byte> encoded) {
            int codePoint = value[index];

            if (char.IsHighSurrogate(value[index]) && index + 1 < value.Length
                && char.IsLowSurrogate(value[index + 1])) {
                codePoint = char.ConvertToUtf32(value[index], value[index + 1]);
                index++;
            }
            else if (char.IsSurrogate(value[index])) {
                codePoint = ReplacementCharacter;
            }

            if (codePoint < 0x80) {
                encoded[0] = (byte)codePoint;
                return 1;
            }

            if (codePoint < 0x800) {
                encoded[0] = (byte)(0xC0 | (codePoint >> 6));
                encoded[1] = (byte)(0x80 | (codePoint & 0x3F));
                return 2;
            }

            if (codePoint < 0x10000) {
                encoded[0] = (byte)(0xE0 | (codePoint >> 12));
                encoded[1] = (byte)(0x80 | ((codePoint >> 6) & 0x3F));
                encoded[2] = (byte)(0x80 | (codePoint & 0x3F));
                return 3;
            }

            encoded[0] = (byte)(0xF0 | (codePoint >> 18));
            encoded[1] = (byte)(0x80 | ((codePoint >> 12) & 0x3F));
            encoded[2] = (byte)(0x80 | ((codePoint >> 6) & 0x3F));
            encoded[3] = (byte)(0x80 | (codePoint & 0x3F));
            return 4;
        }
    }
}
