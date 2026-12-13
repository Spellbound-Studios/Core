// Copyright (c) Spellbound Studios. All rights reserved.

using System.Collections.Generic;
using Spellbound.Core.Intents;
using Spellbound.Core.Logging;
using Spellbound.Core.Observations;
using Spellbound.Core.Participants;
using Spellbound.Core.Simulation;

namespace Spellbound.Core.Editor.Tests.DocumentationExamples {
    public static class MatchObservations {
        public static readonly Counter Goals = CoreKit.Observations.Counter("mygame.match.goals",
            "Goals scored in the match.");

        public static readonly Gauge Players = CoreKit.Observations.Gauge("mygame.match.players",
            "Players in the match.", ObservationUnit.Count);
    }

    public static class ObservationPageExamples {
        public static void GiveTheWorldAContext() {
            var world = CoreKit.Observations.CreateContext("match");
            MatchObservations.Goals.Add(world);
            MatchObservations.Players.Set(world, 8);
            world.Dispose();
        }

        public static void ReadTheReadings(ObservationContext world) {
            var readings = new List<ObservationReading>();
            world.Read("mygame", readings);

            foreach (var reading in readings) {
                if (reading.OverBudget) {
                    Log.Warn(world, reading.Key + " is over its budget of " + reading.Budget + ".");
                }
            }
        }

        public static void ChangeABudget(ObservationContext world) {
            world.SetBudget(PaletteObservations.Blend.Key, 1.0);
        }

        public static void ApplyAnIntentOnce(ObservationContext world) {
            var ledger = CoreKit.Intents.CreateLedger(TickRate.PerSecond(30), world);
            var sequence = CoreKit.Intents.Sequence(new ParticipantId(7));
            var key = sequence.Next();

            if (ledger.Check(in key, out var receipt) == IntentLedgerCheck.Unseen) {
                ledger.Record(in key, new IntentReceipt(CoreKit.Observations.Reason("mygame.goal-scored"), 1));
            }
        }
    }
}
