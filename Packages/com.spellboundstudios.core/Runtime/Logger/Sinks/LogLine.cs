// Copyright (c) Spellbound Studios. All rights reserved.

using System;

namespace Spellbound.Core.Logging {
    internal struct LogLine {
        public LogLevel Level;
        public string World;
        public string Source;
        public string Message;
        public string Member;
        public int Line;
        public DateTime Timestamp;
    }
}
