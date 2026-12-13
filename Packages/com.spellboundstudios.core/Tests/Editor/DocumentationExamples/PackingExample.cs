// Copyright (c) Spellbound Studios. All rights reserved.

using System.IO;

namespace Spellbound.Core.Editor.Tests.DocumentationExamples {
    public static class PackingExample {
        public static ulong SaveTheHighScore(HighScore best, Stream saveFile) {
            using (var pooled = CoreKit.Packing.PackPooled(in best)) {
                saveFile.Write(pooled.Bytes);
            }

            var layout = CoreKit.Packing.Fingerprint(typeof(HighScore));
            return layout;
        }
    }
}
