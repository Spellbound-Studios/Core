// Copyright (c) Spellbound Studios. All rights reserved.

using System;
using Spellbound.Core.Packing;
using Spellbound.Core.Participants;

namespace Spellbound.Core.Intents {
    public struct IntentKey : IEquatable<IntentKey>, IPacker {
        private const int PackedBytes = sizeof(ulong) + sizeof(uint);
        private const int PackedBits = PackedBytes * 8;

        public readonly ParticipantId Participant;
        public readonly uint Sequence;

        public IntentKey(ParticipantId participant, uint sequence) {
            Participant = participant;
            Sequence = sequence;
        }

        public static IntentKey None => default;

        public readonly bool IsNone => Participant.Value == 0 && Sequence == 0;

        public readonly void Pack(ref Span<byte> buffer) {
            Packer.WriteULong(ref buffer, Participant.Value);
            Packer.WriteUInt(ref buffer, Sequence);
        }

        public void Unpack(ref ReadOnlySpan<byte> buffer) {
            var participant = Packer.ReadULong(ref buffer);
            this = new IntentKey(new ParticipantId(participant), Packer.ReadUInt(ref buffer));
        }

        public static bool TryUnpack(ref ReadOnlySpan<byte> buffer, out IntentKey key) {
            if (buffer.Length < PackedBytes) {
                key = None;
                return false;
            }

            var participant = Packer.ReadULong(ref buffer);
            key = new IntentKey(new ParticipantId(participant), Packer.ReadUInt(ref buffer));
            return true;
        }

        public readonly void Write(ref BitWriter writer) {
            if (writer.BitsRemaining < PackedBits) {
                throw new ArgumentOutOfRangeException(nameof(writer),
                    "The buffer has no room for an intent key's " + PackedBits + " bits.");
            }

            writer.WriteLongBits(Participant.Value, 64);
            writer.WriteBits(Sequence, 32);
        }

        public static bool TryRead(ref BitReader reader, out IntentKey key) {
            if (reader.BitsRemaining < PackedBits) {
                key = None;
                return false;
            }

            reader.TryReadLongBits(64, out var participant);
            reader.TryReadBits(32, out var sequence);
            key = new IntentKey(new ParticipantId(participant), sequence);
            return true;
        }

        public readonly bool Equals(IntentKey other) =>
            Participant.Value == other.Participant.Value && Sequence == other.Sequence;

        public override readonly bool Equals(object obj) => obj is IntentKey other && Equals(other);

        public override readonly int GetHashCode() => HashCode.Combine(Participant.Value, Sequence);

        public static bool operator ==(IntentKey left, IntentKey right) => left.Equals(right);

        public static bool operator !=(IntentKey left, IntentKey right) => !left.Equals(right);

        public override readonly string ToString() => Participant + "#" + Sequence;
    }
}
