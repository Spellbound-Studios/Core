// Copyright (c) Spellbound Studios. All rights reserved.

using System;

namespace Spellbound.Core.Packing {
    public interface IPacker {
        public void Pack(ref Span<byte> buffer);
        public void Unpack(ref ReadOnlySpan<byte> buffer);
    }
}