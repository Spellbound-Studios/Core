// Copyright (c) Spellbound Studios. All rights reserved.

using System.Threading.Tasks;
using Spellbound.Core.Observations;
using Spellbound.Core.Operations;

namespace Spellbound.Core.Editor.Tests.DocumentationExamples {
    public static class OperationsExample {
        public static async Task<OperationResult> AwaitTheAboutLine() {
            var about = await CoreKit.Operations.Run("core about", OperationCaller.Development(),
                ObservationContext.Discard).AsTask();
            return about;
        }
    }
}
