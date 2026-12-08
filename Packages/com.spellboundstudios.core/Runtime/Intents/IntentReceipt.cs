// Copyright (c) Spellbound Studios. All rights reserved.

using System;
using System.Globalization;
using Spellbound.Core.Observations;

namespace Spellbound.Core.Intents {
    public readonly struct IntentReceipt : IEquatable<IntentReceipt> {
        public readonly uint ReasonId;
        public readonly uint Count;

        public IntentReceipt(ObservationReason reason, uint count) {
            ReasonId = reason.Id;
            Count = count;
        }

        public static IntentReceipt None => default;

        public ObservationReason Reason => ReasonId == 0
            ? ObservationReason.None
            : new ObservationReason(ReasonId, ObservationReasons.Name(ReasonId));

        public bool Equals(IntentReceipt other) => ReasonId == other.ReasonId && Count == other.Count;

        public override bool Equals(object obj) => obj is IntentReceipt other && Equals(other);

        public override int GetHashCode() => HashCode.Combine(ReasonId, Count);

        public static bool operator ==(IntentReceipt left, IntentReceipt right) => left.Equals(right);

        public static bool operator !=(IntentReceipt left, IntentReceipt right) => !left.Equals(right);

        public override string ToString() => Reason + " x" + Count.ToString(CultureInfo.InvariantCulture);
    }
}
