// Copyright (c) Spellbound Studios. All rights reserved.

using System.Collections.Generic;
using Spellbound.Core.Authoring;
using UnityEngine;

namespace Spellbound.Core.Editor.Tests.AuthoringFixture {
    public class FixtureUnityValuesDefinition : ScriptableObject, IAuthoredDefinition {
        [System.Serializable]
        public class Row {
            public AnimationCurve first = AnimationCurve.Linear(0, 0, 1, 1);
            public AnimationCurve second = AnimationCurve.Linear(0, 1, 1, 0);
            public AnimationCurve third = AnimationCurve.Linear(0, 1, 1, 1);
            public LayerMask mask = 1;
            public Gradient gradient = new Gradient();
            public Hash128 hash = Hash128.Compute("row");
        }

        public List<Row> rows = new List<Row>();
        public Color32 tint = new Color32(10, 20, 30, 255);
        public Gradient fade = new Gradient();
        public AnimationCurve falloff = AnimationCurve.Linear(0f, 0f, 1f, 1f);
        public Rect area = new Rect(1f, 2f, 3f, 4f);
        public RectInt cells = new RectInt(1, 2, 3, 4);
        public Bounds volume = new Bounds(Vector3.one, Vector3.one);
        public BoundsInt region = new BoundsInt(1, 2, 3, 4, 5, 6);
        public Hash128 version = Hash128.Compute("fixture");
        public Quaternion turn = Quaternion.identity;
        public Vector3Int cell = new Vector3Int(1, 2, 3);
        public LayerMask[] maskedLayers = { 1, 2 };

        public void Validate(ValidationReport report) { }
    }
}
