// Copyright (c) Spellbound Studios. All rights reserved.

using NUnit.Framework;
using Spellbound.Core.Intents;
using Spellbound.Core.Packing;
using Spellbound.Core.Participants;

namespace Spellbound.Core.Editor.Tests {
    public class PayloadLimitRuntimeTypeTests {
        private static readonly PackingLimits Limits = new(4, 4, 8);

        [Test]
        public void AValuePackedThroughItsInterfaceIsRefusedByItsOwnType() {
            IPacker boxed = new IntentKey(new ParticipantId(5), 3);

            var exception = Assert.Throws<PayloadLimitException>(() => Packer.ToBytes(boxed, Limits));

            Assert.AreEqual(typeof(IntentKey), exception.PayloadType);
            StringAssert.StartsWith("IntentKey is over", exception.Message);
        }

        [Test]
        public void AValuePackedByItsOwnTypeIsRefusedByItsOwnType() {
            var key = new IntentKey(new ParticipantId(5), 3);

            var exception = Assert.Throws<PayloadLimitException>(() => Packer.ToBytes(key, Limits));

            Assert.AreEqual(typeof(IntentKey), exception.PayloadType);
        }
    }
}
