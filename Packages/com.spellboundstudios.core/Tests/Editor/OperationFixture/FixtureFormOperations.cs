// Copyright (c) Spellbound Studios. All rights reserved.

using Spellbound.Core.Operations;
using UnityEngine;

namespace Spellbound.Core.Editor.Tests.OperationFixture {
    public sealed class FixtureFormOperations {
        public object[] Received { get; private set; }
        public OperationCaller LastCaller { get; private set; }
        public int Total { get; private set; }

        [Operation("form", "Takes one argument of every kind a form draws.", OperationEffect.Reads)]
        public string Form([Argument("The text.")] string text, [Argument("The count.")] int count,
            [Argument("The ratio.")] float ratio, [Argument("The switch.")] bool enabled,
            [Argument("The tier.")] FixtureTier tier, [Argument("The values.")] int[] values,
            [Argument("The flat point.")] Vector2 flat, [Argument("The point.")] Vector3 point,
            [Argument("The four numbers.")] Vector4 four, [Argument("The cell.")] Vector2Int cell,
            [Argument("The block.")] Vector3Int block, [Argument("The turn.")] Quaternion turn,
            [Argument("The colour.")] Color colour, [Argument("The scene object.")] GameObject holder,
            [Argument("The asset.")] TextAsset document, [Argument("The code.")] FixtureFormCode code,
            [Argument("The instance the form describes.", Target = true)] int instance,
            [Argument("A note that defaults to none.")] string note = null,
            [Argument("A size that defaults to three.")] int size = 3) {
            Received = new object[] {
                text, count, ratio, enabled, tier, values, flat, point, four, cell, block, turn, colour, holder,
                document, code, instance, note, size
            };
            return "filled";
        }

        [Operation("note", "Takes one optional note.", OperationEffect.Reads)]
        public string Note([Argument("A note that defaults to none.")] string note = null,
            [Argument("A size that defaults to three.")] int size = 3) {
            Received = new object[] { note, size };
            return (note ?? "no note") + " " + size;
        }

        [Operation("caller", "Remembers the caller that ran it.", OperationEffect.Reads)]
        public string Caller(OperationContext context) {
            LastCaller = context.Caller;
            return context.Caller.Name;
        }

        [Operation("tally", "Adds to the tally, or says what it would add.", OperationEffect.Writes)]
        public string Tally(OperationContext context, [Argument("How much to add.")] int amount = 1) {
            if (context.DryRun) {
                return "would add " + amount;
            }

            Total += amount;
            return "added " + amount;
        }

        [Operation("scrap", "Deletes the tally after a confirmation.", OperationEffect.Destroys)]
        public string Scrap() {
            Total = 0;
            return "scrapped";
        }

        [Operation("fruits", "Returns a sentence with a table of fruits.", OperationEffect.Reads)]
        public OperationResult Fruits() {
            return OperationResult.Success("two fruits",
                new OperationTable("name", "count").AddRow("apples", 3).AddRow("pears", 12));
        }

        [Operation("pick", "Reads an asset by name.", OperationEffect.Reads)]
        public string Pick([Argument("The asset.")] TextAsset document) {
            return document.name;
        }

        [Operation("shape", "Names the shape it was given.", OperationEffect.Reads)]
        public string Shape([Argument("The shape.")] FixtureShape shape) {
            return shape.Name;
        }

        [Operation("nudge", "Reports how far it would move.", OperationEffect.Reads)]
        public string Nudge([Argument("How far to move.")] Vector3 offset = default) {
            Received = new object[] { offset };
            return "moved by " + offset.x + "," + offset.y + "," + offset.z;
        }

        [Operation("grade", "Names a tier that defaults to rare.", OperationEffect.Reads)]
        public string Grade([Argument("The tier.")] FixtureTier tier = FixtureTier.Rare) {
            Received = new object[] { tier };
            return tier.ToString();
        }

        [Operation("shred", "Deletes part of the tally after a confirmation.", OperationEffect.Destroys)]
        public string Shred([Argument("How much to delete.")] int amount = 1) {
            Total -= amount;
            return "shredded " + amount;
        }
    }
}
