// Copyright (c) Spellbound Studios. All rights reserved.

using System;
using System.Globalization;
using System.Security.Cryptography;
using UnityEngine;

namespace Spellbound.Core.StableIds {
    [Serializable]
    public struct StableId : IEquatable<StableId>, IComparable<StableId> {
        internal const string ValueFieldName = nameof(value);
        private const int DigitCount = 16;

        public static readonly StableId None;

        [SerializeField] private ulong value;

        public StableId(ulong value) {
            this.value = value;
        }

        public readonly ulong Value => value;

        public readonly bool IsNone => value == 0;

        public static StableId Mint() {
            Span<byte> bytes = stackalloc byte[sizeof(ulong)];
            ulong drawn;

            do {
                RandomNumberGenerator.Fill(bytes);
                drawn = BitConverter.ToUInt64(bytes);
            } while (drawn == 0);

            return new StableId(drawn);
        }

        public static bool TryParse(string text, out StableId id) {
            id = None;

            if (text == null || text.Length != DigitCount) {
                return false;
            }

            ulong parsed = 0;

            foreach (var character in text) {
                int digit;

                if (character >= '0' && character <= '9') {
                    digit = character - '0';
                }
                else if (character >= 'A' && character <= 'F') {
                    digit = character - 'A' + 10;
                }
                else if (character >= 'a' && character <= 'f') {
                    digit = character - 'a' + 10;
                }
                else {
                    return false;
                }

                parsed = (parsed << 4) | (uint)digit;
            }

            id = new StableId(parsed);
            return true;
        }

        public readonly override string ToString() => value.ToString("X16", CultureInfo.InvariantCulture);

        public readonly bool Equals(StableId other) => value == other.value;

        public readonly override bool Equals(object obj) => obj is StableId other && Equals(other);

        public readonly override int GetHashCode() => value.GetHashCode();

        public readonly int CompareTo(StableId other) => value.CompareTo(other.value);

        public static bool operator ==(StableId left, StableId right) => left.value == right.value;

        public static bool operator !=(StableId left, StableId right) => left.value != right.value;
    }
}
