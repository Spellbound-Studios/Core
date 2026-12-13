// Copyright (c) Spellbound Studios. All rights reserved.

using System;
using Spellbound.Core.Packing;

namespace Spellbound.Core.Editor.Tests.DocumentationExamples {
    public struct HighScore : IPacker {
        public string name;
        public int points;

        public void Pack(ref Span<byte> buffer) {
            Packer.WriteString(ref buffer, name);
            Packer.WriteInt(ref buffer, points);
        }

        public void Unpack(ref ReadOnlySpan<byte> buffer) {
            name = Packer.ReadString(ref buffer);
            points = Packer.ReadInt(ref buffer);
        }
    }
}
