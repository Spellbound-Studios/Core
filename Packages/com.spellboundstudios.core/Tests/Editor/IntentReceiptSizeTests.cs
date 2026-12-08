// Copyright (c) Spellbound Studios. All rights reserved.

using System;
using System.Reflection;
using NUnit.Framework;
using Spellbound.Core.Intents;
using Spellbound.Core.Observations;
using Spellbound.Core.Operations;
using Spellbound.Core.Participants;
using Spellbound.Core.Simulation;
using Unity.Collections.LowLevel.Unsafe;
using UnityEngine;

namespace Spellbound.Core.Editor.Tests {
    public class IntentReceiptSizeTests {
        private const int WindowSize = 16;
        private static readonly ObservationReason Granted =
            CoreKit.Observations.Reason("intentreceiptsizetests.granted");

        private ObservationContext _context;

        [SetUp]
        public void CreateContext() {
            _context = CoreKit.Observations.CreateContext("receipts_" + Guid.NewGuid().ToString("N").Substring(0, 8));
        }

        [TearDown]
        public void DisposeContext() {
            _context.Dispose();
        }

        private static long WindowArrayBytes(int windows) {
            return (long)windows * WindowSize * (sizeof(uint) + UnsafeUtility.SizeOf<IntentReceipt>());
        }

        private IntentLedger LedgerOfThreeParticipants() {
            var ledger = new IntentLedger(WindowSize, new TickSpan(10), _context);

            for (ulong participant = 1; participant <= 3; participant++) {
                var key = new IntentKey(new ParticipantId(participant), 1);
                Assert.IsTrue(ledger.Record(key, new IntentReceipt(Granted, 1)));
            }

            return ledger;
        }

        [Test]
        public void AReceiptIsEightBytes() {
            Assert.AreEqual(8, UnsafeUtility.SizeOf<IntentReceipt>());
        }

        [Test]
        public void AReceiptKeepsItsReasonIdAndCountAndComparesByThem() {
            var receipt = new IntentReceipt(Granted, 7);

            Assert.AreEqual(Granted.Id, receipt.ReasonId);
            Assert.AreEqual(7u, receipt.Count);
            Assert.AreEqual(Granted, receipt.Reason);
            Assert.AreEqual(new IntentReceipt(Granted, 7), receipt);
            Assert.IsTrue(new IntentReceipt(Granted, 7) == receipt);
            Assert.AreNotEqual(new IntentReceipt(Granted, 8), receipt);
        }

        [Test]
        public void BytesAreTheBytesTheWindowsArraysHold() {
            var ledger = LedgerOfThreeParticipants();

            Assert.AreEqual(sizeof(uint) + UnsafeUtility.SizeOf<IntentReceipt>(), IntentLedger.EntryBytes);
            Assert.AreEqual(WindowArrayBytes(3), ledger.Bytes);
        }

        [Test]
        public void AReceiptFromAStaticReasonKeepsItsNameAfterAPlaySessionStarts() {
            var receipt = new IntentReceipt(Granted, 1);

            var reasons = typeof(ObservationReason).Assembly.GetType("Spellbound.Core.Observations.ObservationReasons");

            foreach (var method in reasons.GetMethods(BindingFlags.Static | BindingFlags.NonPublic)) {
                if (method.GetCustomAttribute<RuntimeInitializeOnLoadMethodAttribute>() != null) {
                    method.Invoke(null, null);
                }
            }

            Assert.AreEqual("intentreceiptsizetests.granted", receipt.Reason.Name);
            StringAssert.StartsWith("intentreceiptsizetests.granted x1", receipt.ToString());
        }

        [Test]
        public void TheEntrySizeIsMeasuredFromTheWindowArraysElementTypes() {
            var window = new IntentWindow(WindowSize);
            var measured = UnsafeUtility.SizeOf(window.Sequences.GetType().GetElementType())
                           + UnsafeUtility.SizeOf(window.Receipts.GetType().GetElementType());

            Assert.AreEqual(measured, IntentLedger.EntryBytes);
        }

        [Test]
        public void TheGaugeStillCountsTheFreeWindowsAfterTheParticipantsDeparted() {
            var ledger = LedgerOfThreeParticipants();

            for (ulong participant = 1; participant <= 3; participant++) {
                ledger.Depart(new ParticipantId(participant), new Tick(1));
            }

            Assert.AreEqual(3, ledger.Expire(new Tick(100)));
            Assert.AreEqual(0, ledger.ParticipantCount);
            Assert.IsTrue(_context.TryRead(CoreObservations.IntentLedgerBytes.Key, out var reading));
            Assert.AreEqual(WindowArrayBytes(3), reading.Value);
            Assert.AreEqual(WindowArrayBytes(3), ledger.Bytes);
        }

        [Test]
        public void TheGaugeDescriptionSaysTheBytesTheWindowsArraysHold() {
            var description = CoreObservations.IntentLedgerBytes.Declaration.Description;
            var text = new OperationHost().Run("core observation core.intent.ledger_bytes --world " + _context.Name,
                OperationCaller.Development(), ObservationContext.Discard).Result.Text;

            StringAssert.Contains("the bytes the intent windows' arrays hold", description.ToLowerInvariant());
            StringAssert.DoesNotContain("twelve", description);
            StringAssert.Contains(description, text);
        }
    }
}
