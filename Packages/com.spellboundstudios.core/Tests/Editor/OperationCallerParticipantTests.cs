// Copyright (c) Spellbound Studios. All rights reserved.

using NUnit.Framework;
using Spellbound.Core.Operations;
using Spellbound.Core.Participants;

namespace Spellbound.Core.Editor.Tests {
    public class OperationCallerParticipantTests {
        [Test]
        public void ACallerMadeWithoutAParticipantCarriesNone() {
            Assert.AreEqual(ParticipantId.None, new OperationCaller("visitor").Participant);
            Assert.AreEqual(ParticipantId.None,
                new OperationCaller("server", OperationAudiences.Authority).Participant);
            Assert.AreEqual(ParticipantId.None, OperationCaller.Development().Participant);
        }

        [Test]
        public void ACallerMadeWithAParticipantCarriesThatParticipant() {
            var caller = new OperationCaller("ada", new ParticipantId(6), OperationAudiences.Developer);

            Assert.AreEqual(new ParticipantId(6), caller.Participant);
            Assert.AreEqual("ada", caller.Name);
            Assert.IsTrue(caller.Holds(OperationAudiences.Developer));
            Assert.IsFalse(caller.Holds(OperationAudiences.Authority));
        }

        [Test]
        public void ACallerMadeWithAParticipantAndNoAudienceHoldsOnlyAnyone() {
            var caller = new OperationCaller("ada", new ParticipantId(6));

            Assert.AreEqual(new ParticipantId(6), caller.Participant);
            Assert.AreEqual(0, caller.Audiences.Count);
            Assert.IsTrue(caller.Holds(OperationAudiences.Anyone));
        }
    }
}
