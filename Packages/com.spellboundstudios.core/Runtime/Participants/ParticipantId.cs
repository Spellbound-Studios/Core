// Copyright (c) Spellbound Studios. All rights reserved.

using System;
using System.Globalization;

namespace Spellbound.Core.Participants {
    public readonly struct ParticipantId : IEquatable<ParticipantId> {
        public readonly ulong Value;

        public ParticipantId(ulong value) {
            Value = value;
        }

        public static ParticipantId None => default;

        public bool IsNone => Value == 0;

        public bool Equals(ParticipantId other) => Value == other.Value;

        public override bool Equals(object obj) => obj is ParticipantId other && Equals(other);

        public override int GetHashCode() => Value.GetHashCode();

        public static bool operator ==(ParticipantId left, ParticipantId right) => left.Value == right.Value;

        public static bool operator !=(ParticipantId left, ParticipantId right) => left.Value != right.Value;

        public override string ToString() => Value == 0 ? "none" : Value.ToString(CultureInfo.InvariantCulture);
    }
}
