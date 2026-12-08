// Copyright (c) Spellbound Studios. All rights reserved.

using Spellbound.Core.Settings;

namespace Spellbound.Core.Editor.Tests {
    public sealed class RetryTestSettings : SettingsAsset {
        public int attempts = 3;
        public float delaySeconds = 0.5f;
    }
}
