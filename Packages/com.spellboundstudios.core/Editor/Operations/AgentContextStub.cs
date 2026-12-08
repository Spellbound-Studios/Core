// Copyright (c) Spellbound Studios. All rights reserved.

using System.Text;

namespace Spellbound.Core.Operations.Editor {
    public static class AgentContextStub {
        public const string SkillName = "spellbound";
        public const string Title = "Spellbound packages in this project";

        public const string SkillFrontmatter =
            "---\n" +
            "name: " + SkillName + "\n" +
            "description: Use when a Unity project has Spellbound packages installed and the task touches them: find out what they offer, author or change their content, test it. Not for editing the packages.\n" +
            "---\n";

        private static readonly AgentRule[] Rules = {
            new AgentRule("Run `{0}` first; it names any of these instructions that are out of date and the line"
                          + " that rewrites them.", "context"),
            new AgentRule("{0} lists the installed groups and what each is for.", "help"),
            new AgentRule("{0} --package <group> prints that package's rules, front door and operations for the"
                          + " installed version. Read it before using the package.", "context"),
            new AgentRule("Make content as assets in the drafts folder, then run {0} --drafts and {1}. To change"
                          + " content a person already approved, run {2} on it and edit the revision. When {0}"
                          + " reports core.unknown-key, copy the stored value it shows into the new field first and"
                          + " save nothing else on that asset before it. create_asset and set_serialized_field write"
                          + " plain fields only; a definition that holds a list of references to different types is"
                          + " made with run_script or the package front door.", "validate", "preview", "revise"),
            new AgentRule("Never edit files inside a package. If a package cannot do the task, say what is missing and"
                          + " stop."),
            new AgentRule("You cannot approve drafts: {0} needs a person. Report the validation, the preview and the"
                          + " test, and ask a person.", "approve"),
            new AgentRule("To read a running build, ask a person first: the build's server is off by default, needs a"
                          + " development player for a standalone target, and answers this machine only.")
        };

        public static string Body() {
            return Body(CoreKit.Operations.Catalog);
        }

        public static string SkillBody() {
            return SkillBody(CoreKit.Operations.Catalog);
        }

        public static string BlockBody() {
            return BlockBody(CoreKit.Operations.Catalog);
        }

        internal static string Body(OperationCatalog catalog) {
            var builder = new StringBuilder();
            builder.Append("Everything the installed packages can do is an operation. Run one with the Unity CLI:\n\n");
            builder.Append("    unity command --query spellbound\n\n");
            builder.Append("The command it finds takes one operation line. If the search finds nothing, read the");
            builder.Append(" console with: unity command console --level warning\n");
            builder.Append("Core says there why the Spellbound command is off.\n\n");
            builder.Append("Rules:\n");
            var number = 1;

            foreach (var rule in Rules) {
                var text = rule.Render(catalog);

                if (text != null) {
                    builder.Append('\n').Append(number++).Append(". ").Append(text);
                }
            }

            builder.Append("\n\nOperation lines installed here (give each to that command):\n");

            foreach (var group in catalog.Groups) {
                if (!group.Listed) {
                    continue;
                }

                builder.Append("\n`").Append(group.Name).Append('`');

                if (!string.IsNullOrWhiteSpace(group.Job)) {
                    builder.Append(": ").Append(group.Job.Trim());
                }

                foreach (var operation in group.Operations) {
                    builder.Append("\n- `").Append(operation.Usage()).Append("`: ").Append(operation.Summary);
                    builder.Append(" [").Append(operation.Effect.ToString().ToLowerInvariant()).Append(", ")
                        .Append(operation.Audience).Append(']');
                }
            }

            return builder.ToString();
        }

        internal static string SkillBody(OperationCatalog catalog) {
            return "# " + Title + "\n\n" + Body(catalog);
        }

        internal static string BlockBody(OperationCatalog catalog) {
            return "## " + Title + "\n\n" + Body(catalog);
        }

        private sealed class AgentRule {
            private const string CoreGroup = "core";

            private readonly string _text;
            private readonly string[] _operations;

            public AgentRule(string text, params string[] operations) {
                _text = text;
                _operations = operations;
            }

            public string Render(OperationCatalog catalog) {
                var lines = new object[_operations.Length];

                for (var index = 0; index < _operations.Length; index++) {
                    var operation = catalog.Describe(CoreGroup, _operations[index]);

                    if (operation == null) {
                        return null;
                    }

                    lines[index] = operation.Line;
                }

                return string.Format(_text, lines);
            }
        }
    }
}
