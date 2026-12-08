// Copyright (c) Spellbound Studios. All rights reserved.

using System;
using System.Collections.Generic;
using System.Globalization;
using Spellbound.Core.Authoring;
using UnityEngine;

namespace Spellbound.Core.Editor.Tests.AuthoringFixture {
    public class FixtureWeightedDefinition : ScriptableObject, IAuthoredDefinition {
        public const string WeightNegativeCode = "fixture.weight-negative";

        public List<FixtureWeightedEntry> entries = new List<FixtureWeightedEntry>();

        public void Validate(ValidationReport report) {
            for (var index = 0; index < entries.Count; index++) {
                if (entries[index].weight < 0) {
                    report.Error(WeightNegativeCode, "the weight is below zero",
                        "entries[" + index.ToString(CultureInfo.InvariantCulture) + "].weight");
                }
            }
        }
    }

    [Serializable]
    public class FixtureWeightedEntry {
        public string label;
        public int weight;
    }
}
