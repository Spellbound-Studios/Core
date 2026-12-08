// Copyright (c) Spellbound Studios. All rights reserved.

using System;
using Spellbound.Core.Participants;

namespace Spellbound.Core.Intents {
    public sealed class IntentSequence {
        public IntentSequence(ParticipantId participant) : this(participant, 1) { }

        public IntentSequence(ParticipantId participant, uint nextSequence) {
            if (participant == ParticipantId.None) {
                throw new ArgumentException("An intent sequence needs a participant; ParticipantId.None is no one.",
                    nameof(participant));
            }

            if (nextSequence == 0) {
                throw new ArgumentOutOfRangeException(nameof(nextSequence), nextSequence,
                    "Sequence zero is never issued; the first sequence is at least 1.");
            }

            Participant = participant;
            NextSequence = nextSequence;
        }

        public ParticipantId Participant { get; }

        public uint NextSequence { get; private set; }

        public IntentKey Next() {
            if (NextSequence == uint.MaxValue) {
                throw new InvalidOperationException("The intent sequence of participant " + Participant + " reached "
                                                    + uint.MaxValue + " and does not wrap.");
            }

            var key = new IntentKey(Participant, NextSequence);
            NextSequence++;
            return key;
        }
    }
}
