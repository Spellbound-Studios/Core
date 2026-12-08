// Copyright (c) Spellbound Studios. All rights reserved.

using NUnit.Framework;
using Spellbound.Core.Editor.Tests.OperationFixture;
using Spellbound.Core.Observations;
using Spellbound.Core.Operations;
using UnityEngine;

namespace Spellbound.Core.Editor.Tests {
    public class OperationInvocationRefusalTests {
        private OperationHost _host;
        private OperationSettings _settings;
        private OperationCaller _developer;

        [SetUp]
        public void SetUp() {
            _settings = ScriptableObject.CreateInstance<OperationSettings>();
            _host = new OperationHost(new OperationCatalog(() => new[] {
                typeof(FixtureOperations).Assembly, typeof(OperationHost).Assembly
            }), () => _settings);
            _developer = OperationCaller.Development();
            FixtureOperations.Reset();
        }

        [TearDown]
        public void TearDown() {
            Object.DestroyImmediate(_settings);
        }

        private OperationInvocation Stamp(string line = "fixture stamp") {
            return new OperationInvocation(OperationDescription.ComputeIdentifier("fixture", "stamp"),
                new object[0], line);
        }

        [Test]
        public void AnInvocationInASwitchedOffGroupIsRefusedAndDoesNotRun() {
            _settings.disabledGroups = new[] { "fixture" };

            var result = _host.Run(Stamp(), _developer, ObservationContext.Discard).Result;

            Assert.AreEqual(OperationStatus.Refused, result.Status);
            Assert.AreEqual(0, FixtureOperations.StampCount);
        }

        [Test]
        public void TheTypedLineInASwitchedOffGroupGetsTheInvocationsRefusalText() {
            _settings.disabledGroups = new[] { "Fixture" };

            var invoked = _host.Run(Stamp(), _developer, ObservationContext.Discard).Result;
            var typed = _host.Run("fixture stamp", _developer, ObservationContext.Discard).Result;

            Assert.AreEqual(typed.Status, invoked.Status);
            Assert.AreEqual(typed.Text, invoked.Text);
            Assert.AreEqual(0, FixtureOperations.StampCount);
        }

        [Test]
        public void AnInvocationWithoutALineInASwitchedOffGroupIsRefusedToo() {
            _settings.disabledGroups = new[] { "fixture" };

            var result = _host.Run(Stamp(null), _developer, ObservationContext.Discard).Result;

            Assert.AreEqual("refused: the group 'fixture' is disabled in OperationSettings", result.Text);
            Assert.AreEqual(0, FixtureOperations.StampCount);
        }

        [Test]
        public void AnInvocationRunsOnceItsGroupIsSwitchedBackOn() {
            _settings.disabledGroups = new[] { "fixture" };
            _host.Run(Stamp(), _developer, ObservationContext.Discard);
            _settings.disabledGroups = new string[0];

            var result = _host.Run(Stamp(), _developer, ObservationContext.Discard).Result;

            Assert.AreEqual("succeeded: stamped 1", result.Text);
            Assert.AreEqual(1, FixtureOperations.StampCount);
        }

        [Test]
        public void AnInvocationWhoseLineIsTooLongGetsTheTypedLinesRefusal() {
            _settings.maximumLineLength = 12;
            var line = "fixture stamp --confirm";

            var invoked = _host.Run(Stamp(line), _developer, ObservationContext.Discard).Result;
            var typed = _host.Run(line, _developer, ObservationContext.Discard).Result;

            Assert.AreEqual(typed.Status, invoked.Status);
            Assert.AreEqual(typed.Text, invoked.Text);
            StringAssert.StartsWith("invalid: the line is 23 characters", invoked.Text);
            Assert.AreEqual(0, FixtureOperations.StampCount);
        }
    }
}
