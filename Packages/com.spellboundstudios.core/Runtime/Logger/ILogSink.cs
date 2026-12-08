// Copyright (c) Spellbound Studios. All rights reserved.

using UnityEngine;

namespace Spellbound.Core.Logging {
    public interface ILogSink {
        string DisplayName { get; }
        void Initialize(LogConfig config);
        void Emit(LogLevel level, string world, string source, string message, string member, int line,
            Object context);
    }
}
