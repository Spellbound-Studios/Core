// Copyright (c) Spellbound Studios. All rights reserved.

using System.Text;
using Spellbound.Core.Operations;
using UnityEngine;

[assembly: OperationGroup("core",
    "Gives every package one vocabulary: how to log, pack bytes, identify a thing, roll from a seeded stream, count steps of time, place a pose in a reference frame, measure a cost against a budget, declare an operation, and validate what a designer or an agent authors.",
    BudgetMilliseconds = 1.0)]

namespace Spellbound.Core.Operations {
    public static class CoreOperations {
        public static string Help(OperationContext context, string group, bool all) => Help(context, group, all, 0, 0);

        [Operation("help", "Lists the operation groups, or the operations of one group with their arguments.", OperationEffect.Reads,
            Audience = OperationAudiences.Anyone)]
        public static string Help(OperationContext context,
            [Argument("The group to list; leave it out to list every group.")] string group = null,
            [Argument("True to list every operation of every group, the unlisted groups included.")] bool all = false,
            [Argument(OperationPage.OffsetDescription)] int offset = 0,
            [Argument(OperationPage.LimitDescription)] int limit = 0) {
            var page = OperationPage.Read(offset, limit);
            var catalog = context.Host.Catalog;
            var builder = new StringBuilder();

            if (!string.IsNullOrWhiteSpace(group)) {
                var found = catalog.Group(group);

                if (found == null) {
                    throw new OperationException("no group '" + group + "'", "Run: core help");
                }

                AppendGroup(builder, found, true, context.Host.Parsers, page);
                page.AppendTotal(builder, found.Operations.Count);
                return builder.ToString();
            }

            var groups = 0;
            var operations = 0;

            foreach (var entry in catalog.Groups) {
                if (all || entry.Listed) {
                    groups++;
                    operations += entry.Operations.Count;
                }
            }

            builder.Append(groups).Append(" groups, ").Append(operations).Append(" operations");
            var index = 0;

            foreach (var entry in catalog.Groups) {
                if ((all || entry.Listed) && page.Holds(index++)) {
                    builder.Append('\n');
                    AppendGroup(builder, entry, all, context.Host.Parsers, default);
                }
            }

            if (!all) {
                builder.Append("\nRun: core help --group <name>, or core help --all");
            }

            page.AppendTotal(builder, groups);
            return builder.ToString();
        }

        [Operation("about", "Describes this process: the Unity version and the operation groups it holds.",
            OperationEffect.Reads, Audience = OperationAudiences.Anyone)]
        public static string About(OperationContext context) {
            var builder = new StringBuilder();
            builder.Append("Unity ").Append(Application.unityVersion);
            builder.Append(", ").Append(Application.isEditor ? "editor" : "player");
            builder.Append(Application.isPlaying ? ", playing" : ", not playing");

            foreach (var package in InstalledPackages.All()) {
                builder.Append('\n').Append(package.Line);
            }

            foreach (var group in context.Host.Catalog.Groups) {
                builder.Append('\n').Append(group.Name).Append(": ").Append(group.Operations.Count).Append(" operations in ")
                    .Append(string.Join(", ", group.Assemblies));
            }

            return builder.ToString();
        }

        [Operation("history", "Lists the operation lines this host has run, oldest first, with their status, caller and frame.",
            OperationEffect.Reads)]
        public static OperationTable History(OperationContext context,
            [Argument("How many entries to skip from the start.")] int offset = 0,
            [Argument("How many entries to list.")] int limit = 50) {
            var page = OperationPage.Read(offset, limit);
            var table = new OperationTable("frame", "caller", "status", "line");
            var history = context.Host.History;

            for (var i = page.Offset; i < history.Count && i - page.Offset < page.Limit; i++) {
                var entry = history[i];
                table.AddRow(entry.Frame, entry.Caller, OperationResult.StatusWord(entry.Status), entry.Line);
            }

            table.FirstRow = page.Offset;
            return table;
        }

        [Operation("history-write",
            "Writes the operation lines this host has run to a file, oldest first, one line each as it ran.",
            OperationEffect.Writes)]
        public static string HistoryWrite(OperationContext context,
            [Argument("The file to write; a relative path starts from the working folder, the project in the editor.")]
            string path) {
            if (context.DryRun) {
                return "would write " + context.Host.History.Count + " lines to " + path;
            }

            return "wrote " + context.Host.WriteHistory(path) + " lines to " + path;
        }

        public static OperationTable Statistics(OperationContext context) => Statistics(context, 0, 0);

        [Operation("stats", "Lists each operation this host has run with its calls, failures and durations in milliseconds.",
            OperationEffect.Reads)]
        public static OperationTable Statistics(OperationContext context,
            [Argument(OperationPage.OffsetDescription)] int offset = 0,
            [Argument(OperationPage.LimitDescription)] int limit = 0) {
            var page = OperationPage.Read(offset, limit);
            var table = new OperationTable("operation", "calls", "failures", "total ms", "max ms");

            foreach (var statistic in context.Host.Statistics) {
                table.AddRow(statistic.Line, statistic.Calls, statistic.Failures, statistic.TotalMilliseconds.ToString("F3"),
                    statistic.MaximumMilliseconds.ToString("F3"));
            }

            return page.Slice(table);
        }

        private static void AppendGroup(StringBuilder builder, OperationGroupDescription group, bool withOperations,
            ArgumentParserRegistry parsers, OperationPage page) {
            builder.Append(group.Name);

            if (!string.IsNullOrWhiteSpace(group.Job)) {
                builder.Append(": ").Append(group.Job);
            }

            if (!withOperations) {
                builder.Append(" (").Append(group.Operations.Count).Append(" operations)");
                return;
            }

            for (var index = 0; index < group.Operations.Count; index++) {
                if (!page.Holds(index)) {
                    continue;
                }

                var operation = group.Operations[index];
                builder.Append("\n  ").Append(operation.Usage(parsers));
                builder.Append("\n    ").Append(operation.Summary);
                builder.Append(" [").Append(operation.Effect.ToString().ToLowerInvariant()).Append(", ").Append(operation.Audience);

                if (operation.Availability != OperationAvailability.Anytime) {
                    builder.Append(", ").Append(ArgumentText.KebabCase(operation.Availability.ToString()));
                }

                builder.Append(']');

                foreach (var argument in operation.Arguments) {
                    if (string.IsNullOrWhiteSpace(argument.Summary)) {
                        continue;
                    }

                    builder.Append("\n    --").Append(argument.Name).Append(": ").Append(argument.Summary);
                }

                if (operation.Effect == OperationEffect.Destroys) {
                    builder.Append("\n    --").Append(ArgumentBinder.ConfirmFlag)
                        .Append(": Required to apply it, because it deletes data")
                        .Append(operation.CanPreview
                            ? "; --" + ArgumentBinder.DryRunFlag + " previews it instead."
                            : ".");
                }
            }
        }
    }
}
