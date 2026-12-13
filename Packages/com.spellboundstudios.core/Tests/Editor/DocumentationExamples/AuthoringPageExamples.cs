// Copyright (c) Spellbound Studios. All rights reserved.

using Spellbound.Core.Authoring;
using Spellbound.Core.Authoring.Editor;
using Spellbound.Core.Logging;
using Spellbound.Core.Observations;
using Spellbound.Core.Operations;

namespace Spellbound.Core.Editor.Tests.DocumentationExamples {
    [RegisteredDefinitionCheck("mygame.palette-size")]
    public sealed class PaletteSizeCheck : IDefinitionCheck<ColorPalette> {
        public void Check(ColorPalette definition, ValidationReport report) {
            if (definition.colors.Length > 16) {
                report.Warning("mygame.palette-size", "A palette holds at most 16 colours.", "colors");
            }
        }
    }

    public static class AuthoringPageExamples {
        public static void ReadAReport(ColorPalette palette) {
            var report = new ValidationReport(palette.name);
            palette.Validate(report);

            if (report.HasErrors) {
                Log.Error(report.ToText(), palette);
            }
        }

        public static void ValidateMany() {
            var validation = CoreKit.Operations.Run("core validate --path Assets/Palettes",
                OperationCaller.Development(), ObservationContext.Discard);
        }

        public static void ApproveADraft() {
            var lead = new OperationCaller("art lead", OperationAudiences.Developer, OperationAudiences.Approver);
            var approval = CoreKit.Operations.Run("core approve --target asset:Warm --to Assets/Palettes", lead,
                ObservationContext.Discard);
        }
    }
}
