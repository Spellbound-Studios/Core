// Copyright (c) Spellbound Studios. All rights reserved.

using Spellbound.Core.Logging;
using Spellbound.Core.Observations;
using Spellbound.Core.Operations;
using Spellbound.Core.Packing;
using UnityEngine;

namespace Spellbound.Core.Editor.Tests.DocumentationExamples {
    public static class FirstFiveMinutes {
        public static void LogOneLine() {
            Log.Info("The game started.");
        }

        public static void RunTheOperation() {
            var run = CoreKit.Operations.Run("mygame time-scale 0.5", OperationCaller.Development(),
                ObservationContext.Discard);
            Log.Info(run.Result.Text);
        }

        public static void ReadTheSoundSettings(AudioSource music) {
            var sound = CoreKit.Settings.Get<SoundSettings>();
            music.volume = sound.musicVolume;
        }

        public static void PackTheHighScore() {
            var best = new HighScore { name = "Ada", points = 4200 };
            var bytes = Packer.ToBytes(in best);

            if (CoreKit.Packing.TryUnpack(bytes, out HighScore loaded)) {
                Log.Info(loaded.name + " scored " + loaded.points + ".");
            }
        }
    }
}
