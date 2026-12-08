// Copyright (c) Spellbound Studios. All rights reserved.

using System.Text.RegularExpressions;
using NUnit.Framework;
using Spellbound.Core.Observations;
using Spellbound.Core.Simulation;
using UnityEngine;
using UnityEngine.TestTools;

namespace Spellbound.Core.Editor.Tests {
    public class ObservationClosedWorldTests {
        private static readonly Counter Reports = CoreKit.Observations.Counter("closedworldtests.server.reports",
            "A report the closed world tests count.");

        private static readonly Occurrence Landed = CoreKit.Observations.Occurrence("closedworldtests.server.landed",
            "An occurrence the closed world tests record.");

        private static readonly Guard Footing = CoreKit.Observations.Guard("closedworldtests.server.footing",
            "A guard the closed world tests check.");

        private static readonly Regex RefusalLine = new Regex("The world 'server'.*not counted");

        private ObservationContext _server;

        [SetUp]
        public void CreateServer() {
            _server = CoreKit.Observations.CreateContext("server");
        }

        [TearDown]
        public void DisposeServer() {
            _server.Dispose();
        }

        private double Reading(ObservationKey key) => _server.TryRead(key, out var reading) ? reading.Value : 0;

        [Test]
        public void ACounterAddToAClosedWorldIsRefusedAndLogsOneLine() {
            Reports.Add(_server);
            _server.Dispose();
            LogAssert.Expect(LogType.Error, RefusalLine);

            Assert.AreEqual(ObservationReport.WorldClosed, Reports.Add(_server));
            Assert.AreEqual(1, Reading(Reports.Key));
            LogAssert.NoUnexpectedReceived();
        }

        [Test]
        public void AnOccurrenceRecordedInAClosedWorldIsRefusedAndLogsOneLine() {
            _server.Dispose();
            LogAssert.Expect(LogType.Error, RefusalLine);

            Assert.AreEqual(ObservationReport.WorldClosed, Landed.Record(_server, new Tick(1), 7UL));
            Assert.AreEqual(0, Reading(Landed.Key));
            Assert.AreEqual(0, _server.RecordCount);
            LogAssert.NoUnexpectedReceived();
        }

        [Test]
        public void ReportsToAClosedWorldThrowNothing() {
            _server.Dispose();
            LogAssert.Expect(LogType.Error, RefusalLine);

            Assert.DoesNotThrow(() => Reports.Add(_server));
            Assert.DoesNotThrow(() => Landed.Record(_server, new Tick(2), 7UL));
        }

        [Test]
        public void OnlyTheFirstReportAfterClosingLogs() {
            _server.Dispose();
            LogAssert.Expect(LogType.Error, RefusalLine);
            Assert.AreEqual(ObservationReport.WorldClosed, Reports.Add(_server));

            for (var i = 0; i < 10; i++) {
                Assert.AreEqual(ObservationReport.WorldClosed, Reports.Add(_server));
            }

            Assert.AreEqual(0, Reading(Reports.Key));
            LogAssert.NoUnexpectedReceived();
        }

        [Test]
        public void AGuardCheckedInAClosedWorldHoldsWritesNoStateAndLogsOneLine() {
            _server.Dispose();
            LogAssert.Expect(LogType.Error, RefusalLine);

            Assert.AreEqual(GuardVerdict.Hold, Footing.Check(_server, false, 7UL, new Tick(1)));
            Assert.AreEqual(GuardVerdict.Hold, Footing.Check(_server, true, 7UL, new Tick(2)));
            Assert.AreEqual(GuardVerdict.Hold, Footing.Check(_server, false, 8UL, new Tick(3)));
            Assert.AreEqual(0, _server.GuardEntryCount);
            Assert.AreEqual(0, Reading(Footing.Key));
            LogAssert.NoUnexpectedReceived();
        }

        [Test]
        public void AClosedEditorContextNamesItselfAsAnEditorContext() {
            var editor = ObservationContexts.CreateEditorContext("closedworldtests.editor");
            editor.Dispose();
            LogAssert.Expect(LogType.Error, new Regex("The editor context 'closedworldtests.editor' is closed"));

            Assert.AreEqual(ObservationReport.WorldClosed, Reports.Add(editor));
            LogAssert.NoUnexpectedReceived();
        }

        [Test]
        public void ADrainIntoAClosedWorldCountsNoEntryAsApplied() {
            var drained = CoreKit.Observations.Counter("closedworldtests.server.drained",
                "A count the closed world tests drain from a native queue.");
            var arrived = CoreKit.Observations.Occurrence("closedworldtests.server.arrived",
                "An occurrence the closed world tests drain from a native queue.");

            using (var queue = _server.CreateQueue(8)) {
                queue.Writer.Count(drained.Key.Hash, 1);
                queue.Writer.Count(drained.Key.Hash, 2);
                queue.Writer.Record(arrived.Key.Hash, new Tick(1), 7UL);
                _server.Dispose();
                LogAssert.Expect(LogType.Error, RefusalLine);

                Assert.AreEqual(0, queue.Drain());
                Assert.AreEqual(0, Reading(drained.Key));
                Assert.AreEqual(0, _server.RecordCount);
                LogAssert.NoUnexpectedReceived();
            }
        }

        [Test]
        public void AnUndeclaredEntryDrainedIntoAClosedWorldIsRefusedAsClosed() {
            const uint undeclared = 0x0C105EDu;

            using (var queue = _server.CreateQueue(8)) {
                queue.Writer.Count(undeclared, 1);
                queue.Writer.Count(undeclared, 1);
                _server.Dispose();
                LogAssert.Expect(LogType.Error, RefusalLine);

                Assert.AreEqual(0, queue.Drain());
                LogAssert.NoUnexpectedReceived();
            }
        }

        [Test]
        public void ACounterAddToALiveWorldIsAcceptedAndLogsNothing() {
            Assert.AreEqual(ObservationReport.Accepted, Reports.Add(_server));
            Assert.AreEqual(1, Reading(Reports.Key));
            LogAssert.NoUnexpectedReceived();
        }
    }
}
