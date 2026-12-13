// Copyright (c) Spellbound Studios. All rights reserved.

using Spellbound.Core.ReferenceFrames;
using UnityEngine;

namespace Spellbound.Core.Editor.Tests.DocumentationExamples {
    public static class ReferenceFrameExample {
        public static Pose RoundTrip(IReferenceFrame platform, Vector3 position, Quaternion rotation) {
            var onPlatform = ReferenceFramePose.FromWorld(new Pose(position, rotation), platform);
            var inWorld = onPlatform.ToWorld(platform);
            return inWorld;
        }
    }
}
