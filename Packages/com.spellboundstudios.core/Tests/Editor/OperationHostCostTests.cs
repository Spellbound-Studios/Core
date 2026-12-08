// Copyright (c) Spellbound Studios. All rights reserved.

using System.Diagnostics;
using NUnit.Framework;
using Spellbound.Core.Observations;
using Spellbound.Core.Operations;
using Spellbound.Core.Editor.Tests.OperationFixture;
using UnityEngine;

namespace Spellbound.Core.Editor.Tests {
    public class OperationHostCostTests {
        private const int Calls = 1000;
        private const double MaximumMillisecondsPerCall = 0.1;

        [Test]
        public void ACallStaysWithinTheMeasuredCost() {
            var assemblies = new[] { typeof(FixtureOperations).Assembly, typeof(OperationHost).Assembly };
            var host = new OperationHost(new OperationCatalog(() => assemblies),
                () => ScriptableObject.CreateInstance<OperationSettings>());
            var developer = OperationCaller.Development();
            host.Run("fixture add 1 2", developer, ObservationContext.Discard);
            var watch = Stopwatch.StartNew();

            for (var call = 0; call < Calls; call++) {
                host.Run("fixture add 1 2", developer, ObservationContext.Discard);
            }

            var perCall = watch.Elapsed.TotalMilliseconds / Calls;
            Assert.Less(perCall, MaximumMillisecondsPerCall,
                "'fixture add 1 2' cost " + perCall.ToString("F4") + " ms per call over " + Calls + " calls.");
        }
    }
}
