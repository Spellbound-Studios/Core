// Copyright (c) Spellbound Studios. All rights reserved.

using System;
using System.Globalization;

namespace Spellbound.Core.Viewpoints {
    public readonly struct ViewpointId : IEquatable<ViewpointId> {
        public readonly uint Value;

        public ViewpointId(uint value) {
            Value = value;
        }

        public static ViewpointId None => default;

        public bool IsNone => Value == 0;

        public bool Equals(ViewpointId other) => Value == other.Value;

        public override bool Equals(object obj) => obj is ViewpointId other && Equals(other);

        public override int GetHashCode() => Value.GetHashCode();

        public static bool operator ==(ViewpointId left, ViewpointId right) => left.Equals(right);

        public static bool operator !=(ViewpointId left, ViewpointId right) => !left.Equals(right);

        public override string ToString() => IsNone ? "none" : Value.ToString(CultureInfo.InvariantCulture);
    }
}
