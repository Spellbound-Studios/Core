// Copyright (c) Spellbound Studios. All rights reserved.

using NUnit.Framework;
using Spellbound.Core.Observations;
using Spellbound.Core.Operations;
using UnityEditor;

namespace Spellbound.Core.Editor.Tests {
    public class OperationsPageLiveHistoryTests {
        private OperationsPageFixture _fixture;

        [SetUp]
        public void SetUp() {
            _fixture = new OperationsPageFixture();
        }

        [TearDown]
        public void TearDown() {
            _fixture.Dispose();
        }

        private static void Console(OperationHost host, string line) {
            host.Run(line, OperationCaller.Development(), ObservationContext.Discard);
        }

        private string NewestLine() {
            return ((OperationHistoryEntry)_fixture.HistoryRows()[0].userData).Line;
        }

        [Test]
        public void ARunThroughTheHostAppearsWhileThePageIsShown() {
            var page = _fixture.Open();
            page.Shown();

            Console(_fixture.Host, "fixture echo hello");

            Assert.AreEqual(1, _fixture.HistoryRows().Count);
            Assert.AreEqual("fixture echo hello", NewestLine());
            page.Hidden();
        }

        [Test]
        public void ARunAfterThePageIsHiddenDoesNotReachIt() {
            var page = _fixture.Open();
            page.Shown();
            page.Hidden();

            Console(_fixture.Host, "fixture echo hello");

            Assert.AreEqual(0, _fixture.HistoryRows().Count);
        }

        [Test]
        public void AfterAPlayModeChangeThePageFollowsTheNewHostsHistory() {
            var current = _fixture.Host;
            var page = _fixture.Open(() => current);
            page.Shown();
            var previous = current;
            current = _fixture.CreateHost(new OperationFixture.FixtureFormOperations());
            page.OnPlayModeStateChanged(PlayModeStateChange.EnteredPlayMode);

            Console(current, "fixture echo playing");
            Console(previous, "fixture echo stopped");

            Assert.AreEqual(1, _fixture.HistoryRows().Count);
            Assert.AreEqual("fixture echo playing", NewestLine());
            page.Hidden();
        }
    }
}
