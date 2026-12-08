// Copyright (c) Spellbound Studios. All rights reserved.

using Spellbound.Core.Operations;

namespace Spellbound.Core.Editor.Tests.OperationFixture {
    public sealed class FixtureShapeParser : IArgumentParser<FixtureShape>, IArgumentFormatter {
        private const string Prefix = "shape:";

        public string Expected => "shape:name";

        public bool TryParse(string text, out FixtureShape value) {
            value = null;

            if (!text.StartsWith(Prefix) || text.Length == Prefix.Length) {
                return false;
            }

            value = new FixtureSquare(text.Substring(Prefix.Length));
            return true;
        }

        public string Format(object value) {
            return Prefix + ((FixtureShape)value).Name;
        }
    }
}
