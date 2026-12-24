using Spellbound.Core.Authoring;
using Spellbound.Core.Registries;
using Spellbound.Core.StableIds;

namespace Spellbound.Core.Editor.Tests.AuthoringFixture {
    public sealed class FixturePart : StableIdAsset, IAuthoredDefinition {
        public StableId parent;
        public FixturePart related;
        public FixtureDefinition external;
        public StableId row;
        public StableId selectedRow;
        public bool invalid;
        public int threshold;

        public void Validate(ValidationReport report) {
#if UNITY_EDITOR
            if (threshold == 736) {
                if (!UnityEditor.EditorUtility.IsPersistent(this))
                    report.Error("fixture.parent", "Save the part first", nameof(parent));
                else if (parent == Id)
                    report.Error("fixture.parent", "Invalid parent identity", nameof(parent));
                return;
            }
            if (threshold == 735) {
                if (!UnityEditor.EditorUtility.IsPersistent(this))
                    report.Error("fixture.link", "Save the part first", nameof(related));
                else if (related == this)
                    report.Error("fixture.link", "Invalid self-link", nameof(related));
                return;
            }
            if (threshold == 733 && !UnityEditor.EditorUtility.IsPersistent(this))
                report.Error("fixture.unsaved", "Part must be persistent");
#endif
            if (threshold == int.MaxValue)
                report.Warning("fixture.limit", "Threshold at limit", nameof(threshold));
            if (threshold < 0)
                report.Error("fixture.threshold", "Negative threshold", nameof(threshold));
            if (related == this)
                report.Error("fixture.self-link", "Part links to itself");
            if (invalid)
                report.Error("fixture.invalid-part", "Invalid part " + name);
        }

        protected override void OnDuplicated() {
            var previous = row;
            row = StableId.Mint();
            if (!previous.IsNone && selectedRow == previous)
                selectedRow = row;
        }
    }
}
