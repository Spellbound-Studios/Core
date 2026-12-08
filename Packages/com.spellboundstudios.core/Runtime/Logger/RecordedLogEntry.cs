// Copyright (c) Spellbound Studios. All rights reserved.

using UnityEngine;

namespace Spellbound.Core.Logging {
    public readonly struct RecordedLogEntry {
        public readonly LogLevel Level;
        public readonly string World;
        public readonly string Source;
        public readonly string Message;
        public readonly string Member;
        public readonly int Line;
        public readonly Object Context;

        public RecordedLogEntry(LogLevel level, string world, string source, string message, string member, int line,
            Object context) {
            Level = level;
            World = world;
            Source = source;
            Message = message;
            Member = member;
            Line = line;
            Context = context;
        }

        public override string ToString() => $"[{World}] [{Level}] [{Source}.{Member}:{Line}] {Message}";
    }
}
