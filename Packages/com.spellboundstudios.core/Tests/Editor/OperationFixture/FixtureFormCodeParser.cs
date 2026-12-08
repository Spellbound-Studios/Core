// Copyright (c) Spellbound Studios. All rights reserved.

using Spellbound.Core.Operations;

namespace Spellbound.Core.Editor.Tests.OperationFixture {
    public sealed class FixtureFormCodeParser : IArgumentParser<FixtureFormCode>, IArgumentFormatter {
        public string Expected => "letters-number";

        public bool TryParse(string text, out FixtureFormCode value) {
            value = default;
            var dash = text.IndexOf('-');

            if (dash <= 0 || !int.TryParse(text.Substring(dash + 1), out var number)) {
                return false;
            }

            value = new FixtureFormCode(text.Substring(0, dash), number);
            return true;
        }

        public string Format(object value) {
            var code = (FixtureFormCode)value;
            return code.Letters + "-" + code.Number;
        }
    }
}
