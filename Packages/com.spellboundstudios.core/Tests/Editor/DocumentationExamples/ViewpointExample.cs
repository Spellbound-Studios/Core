// Copyright (c) Spellbound Studios. All rights reserved.

using Spellbound.Core.Viewpoints;
using UnityEngine;

namespace Spellbound.Core.Editor.Tests.DocumentationExamples {
    public static class ViewpointExample {
        public static ViewpointRegistry FollowTheCamera() {
            var viewpoints = new ViewpointRegistry();
            var camera = viewpoints.Add(Vector3.zero, 1f, 120f);
            viewpoints.Move(camera, new Vector3(0f, 0f, 10f));
            return viewpoints;
        }
    }
}
