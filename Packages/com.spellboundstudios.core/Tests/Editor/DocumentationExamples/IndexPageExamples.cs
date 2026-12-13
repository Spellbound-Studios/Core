// Copyright (c) Spellbound Studios. All rights reserved.

using Spellbound.Core.Logging;
using Spellbound.Core.Observations;
using Spellbound.Core.Operations;

namespace Spellbound.Core.Editor.Tests.DocumentationExamples {
    public static class IndexPageExamples {
        public static void ListWhatThePackagesOffer() {
            var run = CoreKit.Operations.Run("core help", OperationCaller.Development(), ObservationContext.Discard);
            Log.Info(run.Result.Text);
        }
    }
}
