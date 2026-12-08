// Copyright (c) Spellbound Studios. All rights reserved.

namespace Spellbound.Core.Logging {
    [System.Serializable]
    public struct SinkEntry {
        public string qualifiedTypeName;
        public string displayName;
        public bool enabled;
        public LogLevel filterLevel;
    }
}