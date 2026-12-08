// Copyright (c) Spellbound Studios. All rights reserved.

using System;
using Spellbound.Core.Tooling;

namespace Spellbound.Core.Packing {
    public sealed class PayloadLimitException : InvalidOperationException {
        public PayloadLimitException(Type payloadType, int maximumPayloadBytes)
            : base((payloadType == null ? "A payload" : TypeNames.Readable(payloadType))
                   + " is over the largest allowed payload of " + maximumPayloadBytes + " bytes") {
            PayloadType = payloadType;
            MaximumPayloadBytes = maximumPayloadBytes;
        }

        public Type PayloadType { get; }

        public int MaximumPayloadBytes { get; }
    }
}
