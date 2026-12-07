// Copyright (c) Spellbound Studios. All rights reserved.

using NUnit.Framework;
using Spellbound.Core.Observations;
using Spellbound.Core.Operations;
using Spellbound.Core.Editor.Tests.OperationFixture;
using UnityEngine;

namespace Spellbound.Core.Editor.Tests {
    public class OperationAuthorityTests {
        private OperationHost _host;
        private FixtureAuthorityOperations _operations;

        [SetUp]
        public void SetUp() {
            _host = new OperationHost(new OperationCatalog(() => new[] { typeof(FixtureOperations).Assembly }),
                () => ScriptableObject.CreateInstance<OperationSettings>());
            _operations = new FixtureAuthorityOperations();
            _host.Catalog.Register(_operations);
        }

        [Test]
        public void ACallerWithoutAuthorityIsRefusedWithTheOperationAndTheCallerNamed() {
            var visitor = new OperationCaller("visitor", OperationAudiences.Developer);
            var result = _host.Run("fixture seize --confirm", visitor, ObservationContext.Discard).Result;

            Assert.AreEqual(OperationStatus.Refused, result.Status);
            StringAssert.Contains("fixture seize", result.Text);
            StringAssert.Contains("'visitor'", result.Text);
            Assert.AreEqual(0, _operations.Seized);
        }

        [Test]
        public void ACallerWithAuthorityRunsTheOperation() {
            var server = new OperationCaller("server", OperationAudiences.Authority);
            var result = _host.Run("fixture seize --confirm", server, ObservationContext.Discard).Result;

            Assert.AreEqual("succeeded: seized", result.Text);
            Assert.AreEqual(1, _operations.Seized);
        }
    }
}
