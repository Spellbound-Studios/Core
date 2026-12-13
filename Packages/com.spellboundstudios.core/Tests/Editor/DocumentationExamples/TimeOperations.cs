// Copyright (c) Spellbound Studios. All rights reserved.

using Spellbound.Core.Operations;
using UnityEngine;

[assembly: OperationGroup("mygame", "Commands for development builds of my game.")]

namespace Spellbound.Core.Editor.Tests.DocumentationExamples {
    public static class TimeOperations {
        [Operation("time-scale", "Sets how fast game time runs.", OperationEffect.Writes)]
        public static string TimeScale(OperationContext context,
            [Argument("The new scale; 1 is normal speed.")] float scale) {
            if (context.DryRun) {
                return "Would set the time scale to " + scale + ".";
            }

            Time.timeScale = scale;
            return "Set the time scale to " + scale + ".";
        }
    }
}
