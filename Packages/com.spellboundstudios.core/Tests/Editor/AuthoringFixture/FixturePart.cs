using Spellbound.Core.Registries;
using Spellbound.Core.StableIds;

namespace Spellbound.Core.Editor.Tests.AuthoringFixture {
    public sealed class FixturePart : StableIdAsset {
        public StableId parent;
        public FixturePart related;
    }
}
