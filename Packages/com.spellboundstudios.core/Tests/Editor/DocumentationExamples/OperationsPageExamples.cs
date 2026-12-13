// Copyright (c) Spellbound Studios. All rights reserved.

using System;
using System.Globalization;
using Spellbound.Core.Logging;
using Spellbound.Core.Observations;
using Spellbound.Core.Operations;

namespace Spellbound.Core.Editor.Tests.DocumentationExamples {
    public static class OperationsPageExamples {
        public static void RunALine() {
            var run = CoreKit.Operations.Run("mygame time-scale --scale 2", OperationCaller.Development(),
                ObservationContext.Discard);
            run.WhenDone(result => Log.Info(result.Text));
        }

        public static void PreviewBeforeWriting() {
            var preview = CoreKit.Operations.Run("mygame time-scale 0.5 --dry-run", OperationCaller.Development(),
                ObservationContext.Discard);

            if (preview.Result.Status == OperationStatus.Previewed) {
                Log.Info(preview.Result.Text);
            }
        }

        public static void FailWithAReason(int slot) {
            throw new OperationException("The save slot " + slot + " is empty.", "Save the game first, then load it.");
        }

        public static void ReadAPage() {
            var page = CoreKit.Operations.Run("core history --offset 50 --limit 25", OperationCaller.Development(),
                ObservationContext.Discard);
        }

        public static void RegisterTheParser() {
            CoreKit.Operations.Parsers.Register(new DurationParser());
        }
    }

    public sealed class DurationParser : IArgumentParser<TimeSpan> {
        public string Expected => "a duration, as 00:01:30";

        public bool TryParse(string text, out TimeSpan value) {
            return TimeSpan.TryParse(text, CultureInfo.InvariantCulture, out value);
        }
    }
}
