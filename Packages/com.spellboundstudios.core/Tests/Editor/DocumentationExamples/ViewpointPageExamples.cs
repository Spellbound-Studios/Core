// Copyright (c) Spellbound Studios. All rights reserved.

using Spellbound.Core.Logging;
using Spellbound.Core.Viewpoints;
using UnityEngine;

namespace Spellbound.Core.Editor.Tests.DocumentationExamples {
    public static class ViewpointPageExamples {
        public static void MoveResizeAndRemove(ViewpointRegistry viewpoints, ViewpointId camera) {
            if (!viewpoints.Update(camera, new Vector3(0f, 2f, 10f), 1f, 200f)) {
                Log.Warn("The camera's viewpoint is no longer in this world.");
            }

            viewpoints.Remove(camera);
        }

        public static void ReadEveryViewpoint(ViewpointRegistry viewpoints, Vector3 chunkCentre) {
            foreach (var viewpoint in viewpoints.All) {
                if (Vector3.Distance(viewpoint.Position, chunkCentre) <= viewpoint.DetailRadius) {
                    BuildDetail(chunkCentre);
                }
            }
        }

        public static void FollowWhatChanged(ViewpointRegistry viewpoints) {
            viewpoints.Added += (in Viewpoint viewpoint) => Wake(viewpoint.Position, viewpoint.DetailRadius);
            viewpoints.Removed += (in Viewpoint viewpoint) => Log.Info("Viewpoint " + viewpoint.Id + " left.");
        }

        public static void MoveToAnotherWorld(ViewpointRegistry oldWorld, ViewpointRegistry newWorld,
            ViewpointId camera, Vector3 position) {
            oldWorld.Remove(camera);
            var arrived = newWorld.Add(position, 1f, 120f);
        }

        private static void BuildDetail(Vector3 centre) { }

        private static void Wake(Vector3 position, float radius) { }
    }
}
