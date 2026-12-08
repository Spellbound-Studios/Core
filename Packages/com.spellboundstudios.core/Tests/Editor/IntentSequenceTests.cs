// Copyright (c) Spellbound Studios. All rights reserved.

using System;
using NUnit.Framework;
using Spellbound.Core.Intents;
using Spellbound.Core.Participants;

namespace Spellbound.Core.Editor.Tests {
    public class IntentSequenceTests {
        private static readonly ParticipantId Participant = new ParticipantId(11);

        [Test]
        public void TheFirstKeyIsSequenceOne() {
            var sequence = CoreKit.Intents.Sequence(Participant);
            Assert.AreEqual(Participant, sequence.Participant);
            Assert.AreEqual(1u, sequence.NextSequence);
            Assert.AreEqual(new IntentKey(Participant, 1), sequence.Next());
            Assert.AreEqual(2u, sequence.NextSequence);
        }

        [Test]
        public void KeysAreIssuedInOrder() {
            var sequence = new IntentSequence(Participant);

            for (uint expected = 1; expected <= 100; expected++) {
                var key = sequence.Next();
                Assert.AreEqual(Participant, key.Participant);
                Assert.AreEqual(expected, key.Sequence);
            }
        }

        [Test]
        public void ASequenceStartsWhereItIsTold() {
            var sequence = new IntentSequence(Participant, 500);
            Assert.AreEqual(500u, sequence.NextSequence);
            Assert.AreEqual(500u, sequence.Next().Sequence);
            Assert.AreEqual(501u, sequence.Next().Sequence);
        }

        [Test]
        public void ASequenceNeedsAnParticipant() {
            Assert.Throws<ArgumentException>(() => new IntentSequence(ParticipantId.None));
            Assert.Throws<ArgumentException>(() => new IntentSequence(ParticipantId.None, 5));
        }

        [Test]
        public void SequenceZeroIsNeverIssued() {
            Assert.Throws<ArgumentOutOfRangeException>(() => new IntentSequence(Participant, 0));
        }

        [Test]
        public void ASequenceAtTheLastValueThrowsRatherThanWrapping() {
            var sequence = new IntentSequence(Participant, uint.MaxValue - 1);
            Assert.AreEqual(uint.MaxValue - 1, sequence.Next().Sequence);
            Assert.Throws<InvalidOperationException>(() => sequence.Next());
            Assert.AreEqual(uint.MaxValue, sequence.NextSequence);
            Assert.Throws<InvalidOperationException>(() => sequence.Next());
        }
    }
}
