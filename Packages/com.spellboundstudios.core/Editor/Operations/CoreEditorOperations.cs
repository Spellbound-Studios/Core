// Copyright (c) Spellbound Studios. All rights reserved.

using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using Spellbound.Core.Operations;
using Spellbound.Core.UnityLedger;

namespace Spellbound.Core.Operations.Editor {
    public static class CoreEditorOperations {
        public static string Context(OperationContext context, string package) => Context(context, package, 0, 0);

        [Operation("context", "Lists the installed Spellbound packages with their front doors and operations, or "
            + "prints one package's agent context with its generated blocks refreshed. Run it first: it names any "
            + "agent instructions Core wrote that are out of date and the line that rewrites them.",
            OperationEffect.Reads, Audience = OperationAudiences.Anyone)]
        public static string Context(OperationContext context,
            [Argument("The operation group or package id to print in full; leave it out to list every package.")]
            string package = null,
            [Argument(OperationPage.OffsetDescription)] int offset = 0,
            [Argument(OperationPage.LimitDescription)] int limit = 0) {
            var page = OperationPage.Read(offset, limit);

            var catalog = context.Host.Catalog;
            var packages = InstalledPackages.All();
            var doors = BridgeDoors.Find();

            if (!string.IsNullOrWhiteSpace(package)) {
                if (!page.IsWhole) {
                    throw new OperationException("--offset and --limit page the list of packages and are left out "
                                                 + "with --package", null, true);
                }

                var onePackage = new StringBuilder(OnePackage(catalog, packages, doors, package.Trim()));
                AppendAgentInstructions(onePackage, catalog);
                return onePackage.ToString();
            }

            var builder = new StringBuilder();
            builder.Append(packages.Count).Append(" Spellbound packages installed");
            var index = 0;

            foreach (var installed in packages) {
                if (page.Holds(index++)) {
                    AppendSummary(builder, catalog, doors, installed, null);
                }
            }

            foreach (var group in catalog.Groups) {
                var owner = PackageOf(group);

                if (owner == null) {
                    if (page.Holds(index++)) {
                        builder.Append('\n').Append("group ").Append(group.Name).Append(": ")
                            .Append(group.Operations.Count).Append(" operations in ")
                            .Append(string.Join(", ", group.Assemblies)).Append(", no package");
                    }
                }
                else if (!Contains(packages, owner) && page.Holds(index++)) {
                    AppendSummary(builder, catalog, doors, owner, " (a package folder under Assets, not installed through the package manager)");
                }
            }

            AppendAgentInstructions(builder, catalog);
            builder.Append("\nRun: core context --package <group>");
            page.AppendTotal(builder, index);
            return builder.ToString();
        }

        private static void AppendAgentInstructions(StringBuilder builder, OperationCatalog catalog) {
            builder.Append('\n').Append(ContextInstaller.Report(ContextInstaller.ProjectRoot(), catalog,
                ContextInstaller.InstalledCoreVersion()));
        }

        private static void AppendSummary(StringBuilder builder, OperationCatalog catalog, IReadOnlyList<BridgeDoor> doors,
            InstalledPackageDescription package, string note) {
            var group = GroupOf(catalog, package);
            var text = AgentContextFile.Read(package.Path);
            var frontDoor = AgentContextFile.FrontDoor(text);
            builder.Append('\n').Append(package.Line).Append(note).Append(": ");
            builder.Append(group != null ? "group " + group.Name + ", " + group.Operations.Count + " operations" : "no operations");
            builder.Append(", front door ").Append(frontDoor != null ? "`" + frontDoor + "`" : "not named");

            foreach (var door in DoorsOf(doors, package)) {
                builder.Append(", bridge door `").Append(door.TypeName).Append('`');
            }

            builder.Append(", context ").Append(text != null ? AgentContextFile.PathFor(package.Path) : "none");
        }

        private static bool Contains(IReadOnlyList<InstalledPackageDescription> packages, InstalledPackageDescription package) {
            foreach (var candidate in packages) {
                if (string.Equals(candidate.Name, package.Name, StringComparison.Ordinal)) {
                    return true;
                }
            }

            return false;
        }

        [Operation("context-install", "Writes the stub that tells an agent how to reach the installed packages: a skill file, or a block in the project's AGENTS.md or CLAUDE.md.",
            OperationEffect.Writes)]
        public static string ContextInstall(OperationContext context, [Argument("Skill writes .claude/skills/spellbound/SKILL.md; Agents and Claude write one delimited block into AGENTS.md or CLAUDE.md at the project root.")] ContextInstallTarget target) {
            var projectRoot = ContextInstaller.ProjectRoot();

            if (context.DryRun) {
                var planned = ContextInstaller.PathFor(target, projectRoot);
                return (File.Exists(planned) ? "would update " : "would write ") + planned;
            }

            var path = ContextInstaller.Install(target, projectRoot, context.Host.Catalog,
                ContextInstaller.InstalledCoreVersion(), out var created);
            return (created ? "wrote " : "updated ") + path;
        }

        [Operation("context-write", "Writes one package's AGENTS.md with its generated blocks refreshed from the "
                                    + "live catalog; the text outside the blocks keeps every byte.",
            OperationEffect.Writes)]
        public static string ContextWrite(OperationContext context,
            [Argument("The operation group or package id whose AGENTS.md to write.")] string package) {
            var catalog = context.Host.Catalog;
            var group = Resolve(catalog, package.Trim(), out var owner);

            if (owner == null) {
                throw new OperationException("no package holds the group " + group.Name, "Run: core context");
            }

            var path = AgentContextFile.PathFor(owner.Path);

            if (path == null || !File.Exists(path)) {
                throw new OperationException("no " + AgentContextFile.FileName + " at " + path,
                    "Write its headings first: " + string.Join(", ", AgentContextFile.Headings) + ".");
            }

            if (!RefreshFile(path, group, owner, DoorsOf(BridgeDoors.Find(), owner), context.DryRun)) {
                return path + " is current";
            }

            return (context.DryRun ? "would write " : "wrote ") + path;
        }

        public static OperationTable Ledger() => Ledger(0, 0);

        [Operation("ledger", "Lists every installed Spellbound package's Ledger rows: the Unity types it builds on and what moved out of it.",
            OperationEffect.Reads, Audience = OperationAudiences.Anyone)]
        public static OperationTable Ledger([Argument(OperationPage.OffsetDescription)] int offset = 0,
            [Argument(OperationPage.LimitDescription)] int limit = 0) {
            var page = OperationPage.Read(offset, limit);

            var table = new OperationTable("package", "row");

            foreach (var installed in InstalledPackages.All()) {
                var text = AgentContextFile.Read(installed.Path);

                if (text == null) {
                    table.AddRow(installed.Name, "no " + AgentContextFile.FileName);
                    continue;
                }

                var rows = LedgerSources.RowsIn(text);

                if (rows == null) {
                    table.AddRow(installed.Name, "no " + AgentContextFile.LedgerHeading + " heading");
                    continue;
                }

                if (rows.Count == 0) {
                    table.AddRow(installed.Name, "no rows");
                }

                foreach (var row in rows) {
                    table.AddRow(installed.Name, row);
                }
            }

            return page.Slice(table);
        }

        public static string Refresh(string text, OperationGroupDescription group, InstalledPackageDescription package, IReadOnlyList<BridgeDoor> doors) {
            var refreshed = text ?? string.Empty;

            if (group != null) {
                refreshed = GeneratedBlock.InsertUnderHeading(refreshed, AgentContextFile.FrontDoorHeading, AgentContextBlocks.OperationsBlock,
                    AgentContextBlocks.Operations(group, package?.Name));
            }

            if (doors != null && doors.Count > 0) {
                refreshed = GeneratedBlock.InsertUnderHeading(refreshed, AgentContextFile.FrontDoorHeading, AgentContextBlocks.DoorsBlock,
                    AgentContextBlocks.Doors(doors));
            }

            return refreshed;
        }

        internal static bool RefreshFile(string path, OperationGroupDescription group,
            InstalledPackageDescription package, IReadOnlyList<BridgeDoor> doors, bool dryRun) {
            var bytes = File.ReadAllBytes(path);
            var preamble = Encoding.UTF8.GetPreamble();
            var marked = StartsWith(bytes, preamble);
            var encoding = new UTF8Encoding(marked, true);
            var offset = marked ? preamble.Length : 0;
            string text;

            try {
                text = encoding.GetString(bytes, offset, bytes.Length - offset);
            }
            catch (DecoderFallbackException) {
                throw new OperationException(path + " is not UTF-8", "Save it as UTF-8 and run again.");
            }

            var refreshed = Refresh(text, group, package, doors);

            if (string.Equals(text, refreshed, StringComparison.Ordinal)) {
                return false;
            }

            if (!dryRun) {
                File.WriteAllText(path, refreshed, encoding);
            }

            return true;
        }

        private static bool StartsWith(byte[] bytes, byte[] prefix) {
            if (bytes.Length < prefix.Length) {
                return false;
            }

            for (var index = 0; index < prefix.Length; index++) {
                if (bytes[index] != prefix[index]) {
                    return false;
                }
            }

            return true;
        }

        private static string OnePackage(OperationCatalog catalog, IReadOnlyList<InstalledPackageDescription> packages, IReadOnlyList<BridgeDoor> doors,
            string wanted) {
            var group = Resolve(catalog, wanted, out var package);
            var packageDoors = package != null ? DoorsOf(doors, package) : new List<BridgeDoor>();

            if (package == null) {
                return "no package holds the group " + group.Name + "\n" + Refresh(string.Empty, group, null, packageDoors);
            }

            var path = AgentContextFile.PathFor(package.Path);
            var text = AgentContextFile.Read(package.Path);

            if (text == null) {
                return "no " + AgentContextFile.FileName + " at " + path + "\n" + Refresh(string.Empty, group, package, packageDoors);
            }

            return path + "\n" + Refresh(text, group, package, packageDoors).TrimEnd('\r', '\n');
        }

        private static OperationGroupDescription Resolve(OperationCatalog catalog, string wanted,
            out InstalledPackageDescription package) {
            var group = catalog.Group(wanted);
            package = group != null
                ? PackageOf(group)
                : InstalledPackages.Find(wanted) ?? FolderPackageNamed(catalog, wanted);

            if (group == null && package == null) {
                throw new OperationException("no group or package '" + wanted + "'", "Run: core context");
            }

            return group ?? GroupOf(catalog, package);
        }

        private static InstalledPackageDescription FolderPackageNamed(OperationCatalog catalog, string wanted) {
            foreach (var group in catalog.Groups) {
                var owner = PackageOf(group);

                if (owner != null && (string.Equals(owner.Name, wanted, StringComparison.OrdinalIgnoreCase)
                                      || string.Equals(owner.DisplayName, wanted, StringComparison.OrdinalIgnoreCase))) {
                    return owner;
                }
            }

            return null;
        }

        private static OperationGroupDescription GroupOf(OperationCatalog catalog, InstalledPackageDescription package) {
            if (package == null) {
                return null;
            }

            foreach (var group in catalog.Groups) {
                var owner = PackageOf(group);

                if (owner != null && string.Equals(owner.Name, package.Name, StringComparison.Ordinal)) {
                    return group;
                }
            }

            return null;
        }

        private static InstalledPackageDescription PackageOf(OperationGroupDescription group) {
            foreach (var assemblyName in group.Assemblies) {
                var package = EditorInstalledPackages.ForAssemblyName(assemblyName);

                if (package != null) {
                    return package;
                }
            }

            return null;
        }

        private static List<BridgeDoor> DoorsOf(IReadOnlyList<BridgeDoor> doors, InstalledPackageDescription package) {
            var owned = new List<BridgeDoor>();

            foreach (var door in doors) {
                var owner = EditorInstalledPackages.ForAssemblyName(door.AssemblyName);

                if (owner != null && string.Equals(owner.Name, package.Name, StringComparison.Ordinal)) {
                    owned.Add(door);
                }
            }

            return owned;
        }
    }
}
