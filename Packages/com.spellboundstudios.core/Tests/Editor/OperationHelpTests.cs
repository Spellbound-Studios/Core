// Copyright (c) Spellbound Studios. All rights reserved.

using System;
using System.Collections.Generic;
using NUnit.Framework;
using Spellbound.Core.Observations;
using Spellbound.Core.Operations;
using Spellbound.Core.Operations.Editor;
using Spellbound.Core.Editor.Tests.OperationFixture;
using UnityEngine;

namespace Spellbound.Core.Editor.Tests {
    public class OperationHelpTests {
        private const string NewLine = "\n";

        private OperationHost _host;

        [SetUp]
        public void SetUp() {
            var assemblies = new[] {
                typeof(FixtureOperations).Assembly, typeof(OperationHost).Assembly,
                typeof(CoreEditorOperations).Assembly
            };
            _host = new OperationHost(new OperationCatalog(() => assemblies),
                () => ScriptableObject.CreateInstance<OperationSettings>());
        }

        private string Help() {
            return _host.Run("core help --all", OperationCaller.Development(), ObservationContext.Discard).Result.Text;
        }

        [Test]
        public void HelpNamesNoArgumentByItsTypeName() {
            var lines = Help().Split('\n');

            foreach (var argument in Arguments()) {
                foreach (var typeName in TypeNames(argument.Type)) {
                    foreach (var line in lines) {
                        Assert.IsFalse(line.Contains(typeName),
                            "The help line '" + line + "' names the type " + typeName + ".");
                    }
                }
            }
        }

        [Test]
        public void EveryDestroyingOperationShowsTheConfirmLine() {
            var help = Help();
            var destroying = 0;

            foreach (var group in _host.Catalog.Groups) {
                foreach (var operation in group.Operations) {
                    if (operation.Effect != OperationEffect.Destroys) {
                        continue;
                    }

                    destroying++;
                    StringAssert.Contains("\n    --confirm: ", Section(help, operation),
                        operation.Line + " shows no --confirm line.");
                }
            }

            Assert.Greater(destroying, 0);
        }

        [Test]
        public void EveryHelpArgumentWordIsADeclaredKind() {
            var help = Help();

            foreach (var argument in Arguments()) {
                var word = ArgumentKinds.Word(argument.Type);
                var described = ArgumentKinds.Describe(argument.Type, _host.Parsers);
                CollectionAssert.Contains(ArgumentKinds.All, word);

                if (word == ArgumentKinds.Value && _host.Parsers.TryDeclaredExpected(argument.Type, out var declared)) {
                    Assert.AreEqual(declared, described);
                }

                StringAssert.Contains(" <" + described + ">", help);
            }

            StringAssert.Contains("fixture coordinate --at <column:row>", help);
        }

        private IEnumerable<ArgumentDescription> Arguments() {
            foreach (var group in _host.Catalog.Groups) {
                foreach (var operation in group.Operations) {
                    foreach (var argument in operation.Arguments) {
                        yield return argument;
                    }
                }
            }
        }

        private static IEnumerable<string> TypeNames(Type type) {
            var underlying = Nullable.GetUnderlyingType(type) ?? type;
            yield return underlying.Name;
            yield return ArgumentText.KebabCase(underlying.Name);
        }

        private string Section(string help, OperationDescription operation) {
            var usage = NewLine + "  " + operation.Usage(_host.Parsers) + NewLine;
            var start = help.IndexOf(usage, StringComparison.Ordinal);
            Assert.GreaterOrEqual(start, 0, operation.Line + " is not in the help.");
            var stop = help.IndexOf(NewLine, start + 1, StringComparison.Ordinal);

            while (stop >= 0 && string.CompareOrdinal(help, stop + 1, "    ", 0, 4) == 0) {
                stop = help.IndexOf(NewLine, stop + 1, StringComparison.Ordinal);
            }

            return stop < 0 ? help.Substring(start) : help.Substring(start, stop - start);
        }
    }
}
