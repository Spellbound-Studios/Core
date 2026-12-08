// Copyright (c) Spellbound Studios. All rights reserved.

using System;
using NUnit.Framework;
using Spellbound.Core.Intents;
using Spellbound.Core.Observations;
using Spellbound.Core.Participants;
using Spellbound.Core.Simulation;

namespace Spellbound.Core.Editor.Tests {
    public class IntentLedgerRejoinTests {
        private static readonly ParticipantId Ada = new ParticipantId(1);
        private static readonly ParticipantId Other = new ParticipantId(2);
        private static readonly ObservationReason Granted = CoreKit.Observations.Reason("intentrejointests.granted");

        private ObservationContext _context;

        [SetUp]
        public void CreateContext() {
            _context = CoreKit.Observations.CreateContext("rejoins_" + Guid.NewGuid().ToString("N").Substring(0, 8));
        }

        [TearDown]
        public void DisposeContext() {
            _context.Dispose();
        }

        private IntentLedger Ledger(int windowSize, ulong graceTicks) =>
            new IntentLedger(windowSize, new TickSpan(graceTicks), _context);

        private static void RecordUpTo(IntentLedger ledger, ParticipantId participant, uint last) {
            for (uint sequence = 1; sequence <= last; sequence++) {
                var receipt = new IntentReceipt(Granted, sequence);
                Assert.IsTrue(ledger.Record(new IntentKey(participant, sequence), receipt));
            }
        }

        private double Stale() =>
            _context.TryRead(CoreObservations.IntentStale.Key, out var reading) ? reading.Value : 0;

        private double Repeats() =>
            _context.TryRead(CoreObservations.IntentRepeats.Key, out var reading) ? reading.Value : 0;

        [Test]
        public void AParticipantReturningInsideTheGraceIsToldTheSequenceAfterItsLastApplied() {
            var ledger = Ledger(32, 100);
            RecordUpTo(ledger, Ada, 6);
            ledger.Depart(Ada, new Tick(10));

            Assert.AreEqual(0, ledger.Expire(new Tick(50)));
            ledger.Return(Ada);

            Assert.AreEqual(7u, ledger.NextSequence(Ada));
            var resumed = new IntentSequence(Ada, ledger.NextSequence(Ada)).Next();
            Assert.AreEqual(IntentLedgerCheck.Unseen, ledger.Check(resumed, out _));
            Assert.IsTrue(ledger.Record(resumed, new IntentReceipt(Granted, 7)));
            Assert.AreEqual(8u, ledger.NextSequence(Ada));
        }

        [Test]
        public void TheNextSequenceFollowsTheHighestAppliedWhenIntentsArriveOutOfOrder() {
            var ledger = Ledger(32, 100);
            ledger.Record(new IntentKey(Ada, 2), new IntentReceipt(Granted, 1));
            ledger.Record(new IntentKey(Ada, 5), new IntentReceipt(Granted, 1));
            ledger.Record(new IntentKey(Ada, 3), new IntentReceipt(Granted, 1));
            ledger.Depart(Ada, new Tick(0));

            Assert.AreEqual(6u, ledger.NextSequence(Ada));
            Assert.AreEqual(1u, ledger.NextSequence(Other));
        }

        [Test]
        public void AKeyAtTheLastSequenceIsRefusedAndTheNextSequenceIsUnchanged() {
            var ledger = Ledger(32, 100);

            Assert.IsFalse(ledger.Record(new IntentKey(Ada, uint.MaxValue), new IntentReceipt(Granted, 1)));
            Assert.AreEqual(0, ledger.ParticipantCount);
            Assert.AreEqual(1u, ledger.NextSequence(Ada));

            RecordUpTo(ledger, Ada, 6);
            Assert.IsFalse(ledger.Record(new IntentKey(Ada, uint.MaxValue), new IntentReceipt(Granted, 1)));
            Assert.AreEqual(7u, ledger.NextSequence(Ada));
        }

        [Test]
        public void AParticipantRejoiningAtSequenceOneInsideTheGraceIsNeitherStaleNorApplied() {
            var ledger = Ledger(32, 100);
            RecordUpTo(ledger, Ada, 6);
            ledger.Depart(Ada, new Tick(10));
            ledger.Return(Ada);
            ledger.Rejoin(Ada);
            var stale = Stale();
            var repeats = Repeats();

            Assert.AreEqual(IntentLedgerCheck.Unseen, ledger.Check(new IntentKey(Ada, 1), out var receipt));
            Assert.AreEqual(IntentReceipt.None, receipt);
            Assert.IsTrue(ledger.Record(new IntentKey(Ada, 1), new IntentReceipt(Granted, 100)));
            Assert.AreEqual(IntentLedgerCheck.Unseen, ledger.Check(new IntentKey(Ada, 2), out _));
            Assert.IsTrue(ledger.Record(new IntentKey(Ada, 2), new IntentReceipt(Granted, 101)));
            Assert.AreEqual(IntentLedgerCheck.Applied, ledger.Check(new IntentKey(Ada, 1), out receipt));
            Assert.AreEqual(new IntentReceipt(Granted, 100), receipt);
            Assert.AreEqual(3u, ledger.NextSequence(Ada));
            Assert.AreEqual(stale, Stale());
            Assert.AreEqual(repeats + 1, Repeats());
            Assert.AreEqual(1, ledger.ParticipantCount);
        }

        [Test]
        public void AParticipantRejoiningAtSequenceOnePastTheWindowIsNotRefusedAsStale() {
            var ledger = Ledger(4, 100);
            RecordUpTo(ledger, Ada, 10);
            ledger.Depart(Ada, new Tick(10));
            ledger.Return(Ada);
            ledger.Rejoin(Ada);

            Assert.AreEqual(IntentLedgerCheck.Unseen, ledger.Check(new IntentKey(Ada, 1), out _));
            Assert.IsTrue(ledger.Record(new IntentKey(Ada, 1), new IntentReceipt(Granted, 1)));
            Assert.AreEqual(IntentLedgerCheck.Unseen, ledger.Check(new IntentKey(Ada, 2), out _));
            Assert.AreEqual(0, Stale());
        }

        [Test]
        public void ARejoinedParticipantsSequenceTwoArrivingBeforeOneIsNeitherSwallowedNorRefused() {
            var ledger = Ledger(32, 100);
            RecordUpTo(ledger, Ada, 6);
            ledger.Depart(Ada, new Tick(10));
            ledger.Return(Ada);
            ledger.Rejoin(Ada);

            Assert.AreEqual(IntentLedgerCheck.Unseen, ledger.Check(new IntentKey(Ada, 2), out _));
            Assert.IsTrue(ledger.Record(new IntentKey(Ada, 2), new IntentReceipt(Granted, 200)));
            Assert.AreEqual(IntentLedgerCheck.Unseen, ledger.Check(new IntentKey(Ada, 1), out _));
            Assert.IsTrue(ledger.Record(new IntentKey(Ada, 1), new IntentReceipt(Granted, 100)));
            Assert.AreEqual(IntentLedgerCheck.Applied, ledger.Check(new IntentKey(Ada, 2), out var receipt));
            Assert.AreEqual(new IntentReceipt(Granted, 200), receipt);
            Assert.AreEqual(3u, ledger.NextSequence(Ada));
            Assert.AreEqual(0, Stale());
        }

        [Test]
        public void AStrayOldSequenceOneAfterADepartureWithoutRejoinIsApplied() {
            var ledger = Ledger(32, 100);
            RecordUpTo(ledger, Ada, 6);
            ledger.Depart(Ada, new Tick(10));

            Assert.AreEqual(IntentLedgerCheck.Applied, ledger.Check(new IntentKey(Ada, 1), out var receipt));
            Assert.AreEqual(new IntentReceipt(Granted, 1), receipt);
            Assert.IsFalse(ledger.Record(new IntentKey(Ada, 1), new IntentReceipt(Granted, 100)));
            Assert.AreEqual(7u, ledger.NextSequence(Ada));

            ledger.Return(Ada);
            Assert.AreEqual(IntentLedgerCheck.Applied, ledger.Check(new IntentKey(Ada, 1), out _));
            Assert.AreEqual(7u, ledger.NextSequence(Ada));
        }

        [Test]
        public void ARejoinEndsTheDeparture() {
            var ledger = Ledger(32, 100);
            RecordUpTo(ledger, Ada, 6);
            ledger.Depart(Ada, new Tick(10));
            ledger.Rejoin(Ada);

            Assert.AreEqual(0, ledger.Expire(new Tick(110)));
            Assert.AreEqual(1, ledger.ParticipantCount);
            Assert.AreEqual(IntentLedgerCheck.Unseen, ledger.Check(new IntentKey(Ada, 1), out _));
            Assert.IsTrue(ledger.Record(new IntentKey(Ada, 1), new IntentReceipt(Granted, 1)));
            Assert.AreEqual(2u, ledger.NextSequence(Ada));
            Assert.AreEqual(0, ledger.Expire(new Tick(1000)));
            Assert.AreEqual(1, ledger.ParticipantCount);
        }

        [Test]
        public void ASecondRejoinBeforeAnyKeyChangesNothing() {
            var ledger = Ledger(32, 100);
            RecordUpTo(ledger, Ada, 6);
            ledger.Depart(Ada, new Tick(10));
            ledger.Rejoin(Ada);
            ledger.Rejoin(Ada);

            Assert.AreEqual(7u, ledger.NextSequence(Ada));
            Assert.AreEqual(IntentLedgerCheck.Unseen, ledger.Check(new IntentKey(Ada, 2), out _));
            Assert.IsTrue(ledger.Record(new IntentKey(Ada, 2), new IntentReceipt(Granted, 2)));
            Assert.AreEqual(IntentLedgerCheck.Unseen, ledger.Check(new IntentKey(Ada, 1), out _));
            Assert.IsTrue(ledger.Record(new IntentKey(Ada, 1), new IntentReceipt(Granted, 1)));
            Assert.AreEqual(IntentLedgerCheck.Applied, ledger.Check(new IntentKey(Ada, 2), out _));
            Assert.AreEqual(3u, ledger.NextSequence(Ada));
            Assert.AreEqual(0, ledger.Expire(new Tick(1000)));
        }

        [Test]
        public void TheRejoinMarkEndsWithTheFirstRecord() {
            var ledger = Ledger(32, 100);
            RecordUpTo(ledger, Ada, 6);
            ledger.Rejoin(Ada);
            Assert.IsTrue(ledger.Record(new IntentKey(Ada, 7), new IntentReceipt(Granted, 7)));

            Assert.AreEqual(IntentLedgerCheck.Unseen, ledger.Check(new IntentKey(Ada, 1), out _));
            Assert.AreEqual(IntentLedgerCheck.Applied, ledger.Check(new IntentKey(Ada, 7), out var receipt));
            Assert.AreEqual(new IntentReceipt(Granted, 7), receipt);
            Assert.IsFalse(ledger.Record(new IntentKey(Ada, 7), new IntentReceipt(Granted, 100)));
            Assert.AreEqual(8u, ledger.NextSequence(Ada));
        }

        [Test]
        public void TheRejoinMarkEndsWhenExpireDropsTheWindow() {
            var ledger = Ledger(32, 100);
            RecordUpTo(ledger, Ada, 6);
            ledger.Rejoin(Ada);
            ledger.Depart(Ada, new Tick(10));

            Assert.AreEqual(1, ledger.Expire(new Tick(110)));
            RecordUpTo(ledger, Other, 3);
            Assert.AreEqual(IntentLedgerCheck.Applied, ledger.Check(new IntentKey(Other, 1), out _));
            Assert.IsFalse(ledger.Record(new IntentKey(Other, 2), new IntentReceipt(Granted, 100)));
            Assert.AreEqual(4u, ledger.NextSequence(Other));
        }

        [Test]
        public void RejoiningAnUnknownParticipantChangesNothing() {
            var ledger = Ledger(32, 100);
            ledger.Rejoin(Ada);

            Assert.AreEqual(0, ledger.ParticipantCount);
            Assert.AreEqual(1u, ledger.NextSequence(Ada));
        }

        [Test]
        public void AParticipantThatNeverDepartedRepeatsSequenceOneAsBefore() {
            var ledger = Ledger(32, 100);
            RecordUpTo(ledger, Ada, 6);

            Assert.AreEqual(IntentLedgerCheck.Applied, ledger.Check(new IntentKey(Ada, 1), out var receipt));
            Assert.AreEqual(new IntentReceipt(Granted, 1), receipt);
            Assert.IsFalse(ledger.Record(new IntentKey(Ada, 1), new IntentReceipt(Granted, 100)));
        }

        [Test]
        public void AParticipantReturningAfterTheGraceStartsANewWindow() {
            var ledger = Ledger(32, 100);
            RecordUpTo(ledger, Ada, 6);
            ledger.Depart(Ada, new Tick(10));

            Assert.AreEqual(1, ledger.Expire(new Tick(110)));
            ledger.Return(Ada);
            ledger.Rejoin(Ada);

            Assert.AreEqual(0, ledger.ParticipantCount);
            Assert.AreEqual(1u, ledger.NextSequence(Ada));
            Assert.AreEqual(IntentLedgerCheck.Unseen, ledger.Check(new IntentKey(Ada, 1), out _));
            Assert.IsTrue(ledger.Record(new IntentKey(Ada, 1), new IntentReceipt(Granted, 1)));
            Assert.AreEqual(1, ledger.ParticipantCount);
            Assert.AreEqual(2u, ledger.NextSequence(Ada));
            Assert.AreEqual(IntentLedgerCheck.Unseen, ledger.Check(new IntentKey(Ada, 2), out _));
        }

        [Test]
        public void NextSequence_NoAllocation() {
            var ledger = Ledger(32, 100);
            RecordUpTo(ledger, Ada, 6);
            uint answered = 0;

            IntentLedgerTests.AssertNoAllocation(() => answered = ledger.NextSequence(Ada));
            Assert.AreEqual(7u, answered);
        }

        [Test]
        public void Rejoin_NoAllocation() {
            var ledger = Ledger(32, 100);
            ulong now = 0;
            TestDelegate action = () => {
                for (uint sequence = 1; sequence <= 6; sequence++) {
                    ledger.Record(new IntentKey(Ada, sequence), new IntentReceipt(Granted, sequence));
                }

                ledger.Depart(Ada, new Tick(now));
                ledger.Return(Ada);
                ledger.Rejoin(Ada);
                ledger.Check(new IntentKey(Ada, 1), out _);
                ledger.Record(new IntentKey(Ada, 1), new IntentReceipt(Granted, 1));
                ledger.Depart(Ada, new Tick(now));
                ledger.Expire(new Tick(now + 100));
                now += 200;
            };

            IntentLedgerTests.AssertNoAllocation(action);
        }
    }
}
