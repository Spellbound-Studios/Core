// Copyright (c) Spellbound Studios. All rights reserved.

using System;
using System.Collections.Generic;
using System.IO;
using Spellbound.Core.Operations;
using UnityEngine;

namespace Spellbound.Core.Operations.Editor {
    public static class ContextInstaller {
        public const string BlockName = "context";
        public const string AgentsFileName = "AGENTS.md";
        public const string ClaudeFileName = "CLAUDE.md";

        private const string UnknownVersion = "not checked, the installed Core version is unknown";
        private const string EarlierCore = "stamped by an earlier Core, installed ";

        public static readonly string SkillRelativePath = Path.Combine(".claude", "skills", AgentContextStub.SkillName, "SKILL.md");

        private static readonly ContextInstallTarget[] Targets = {
            ContextInstallTarget.Agents, ContextInstallTarget.Claude, ContextInstallTarget.Skill
        };

        public static string ProjectRoot() {
            return Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
        }

        public static string RelativePath(ContextInstallTarget target) {
            switch (target) {
                case ContextInstallTarget.Skill:
                    return SkillRelativePath;
                case ContextInstallTarget.Agents:
                    return AgentsFileName;
                case ContextInstallTarget.Claude:
                    return ClaudeFileName;
                default:
                    throw new ArgumentOutOfRangeException(nameof(target), target, null);
            }
        }

        public static string PathFor(ContextInstallTarget target, string projectRoot) {
            return Path.Combine(projectRoot, RelativePath(target));
        }

        public static string InstalledCoreVersion() {
            try {
                return VersionInPackageFolder(EditorInstalledPackages.ForAssembly(typeof(CoreKit).Assembly)?.Path);
            }
            catch (Exception exception) when (IsUnreadable(exception)) {
                return null;
            }
        }

        internal static string VersionInPackageFolder(string folder) {
            if (string.IsNullOrWhiteSpace(folder)) {
                return null;
            }

            try {
                var manifest = Path.Combine(folder, EditorInstalledPackages.ManifestFileName);

                if (!File.Exists(manifest)) {
                    return null;
                }

                var version = EditorInstalledPackages.DescribeManifest(File.ReadAllText(manifest), folder)?.Version;
                return string.IsNullOrWhiteSpace(version) || version.IndexOf(' ') >= 0 ? null : version;
            }
            catch (Exception exception) when (IsUnreadable(exception)) {
                return null;
            }
        }

        private static bool IsUnreadable(Exception exception) {
            return exception is IOException || exception is UnauthorizedAccessException
                   || exception is ArgumentException || exception is NotSupportedException;
        }

        public static string Install(ContextInstallTarget target, string projectRoot, out bool created) {
            return Install(target, projectRoot, CoreKit.Operations.Catalog, InstalledCoreVersion(), out created);
        }

        internal static string Install(ContextInstallTarget target, string projectRoot, OperationCatalog catalog,
            string coreVersion, out bool created) {
            var path = PathFor(target, projectRoot);
            created = !File.Exists(path);
            var directory = Path.GetDirectoryName(path);

            if (!string.IsNullOrEmpty(directory)) {
                Directory.CreateDirectory(directory);
            }

            var existing = created ? string.Empty : File.ReadAllText(path);
            File.WriteAllText(path, Render(target, existing, catalog, coreVersion));
            return path;
        }

        internal static string Render(ContextInstallTarget target, string existing, OperationCatalog catalog,
            string coreVersion) {
            if (catalog == null) {
                throw new ArgumentNullException(nameof(catalog));
            }

            if (string.IsNullOrWhiteSpace(coreVersion)) {
                throw new OperationException("the installed Core version is unknown: no package.json beside Core's"
                                             + " assembly definition");
            }

            if (coreVersion.IndexOf(' ') >= 0) {
                throw new ArgumentException("The Core version is one word, such as 2.0.0.", nameof(coreVersion));
            }

            if (target == ContextInstallTarget.Skill) {
                var block = GeneratedBlock.Render(BlockName, AgentContextStub.SkillBody(catalog));
                return AgentContextStub.SkillFrontmatter + Stamp(block, coreVersion) + "\n";
            }

            return Stamp(GeneratedBlock.Replace(existing, BlockName, AgentContextStub.BlockBody(catalog)), coreVersion);
        }

        public static IReadOnlyList<string> Review(string projectRoot) {
            return Review(projectRoot, CoreKit.Operations.Catalog, InstalledCoreVersion());
        }

        internal static IReadOnlyList<string> Review(string projectRoot, OperationCatalog catalog, string coreVersion) {
            var lines = new List<string>();

            foreach (var target in Targets) {
                var path = PathFor(target, projectRoot);

                if (!File.Exists(path)) {
                    continue;
                }

                var text = File.ReadAllText(path);
                var fields = GeneratedBlock.MarkerFields(text, BlockName);

                if (fields == null && !(target == ContextInstallTarget.Skill && NamesTheSkill(text))) {
                    continue;
                }

                var name = RelativePath(target).Replace('\\', '/');

                if (string.IsNullOrWhiteSpace(coreVersion)) {
                    lines.Add(name + ": " + UnknownVersion);
                    continue;
                }

                var reason = fields == null
                    ? EarlierCore + coreVersion
                    : Staleness(target, text, fields, catalog, coreVersion);
                lines.Add(reason == null
                    ? name + ": current"
                    : name + ": out of date, " + reason + "; Run: core context-install --target " + target);
            }

            return lines;
        }

        internal static string Report(string projectRoot, OperationCatalog catalog, string coreVersion) {
            var lines = Review(projectRoot, catalog, coreVersion);

            if (lines.Count == 0) {
                return "Agent instructions: none written by Core; Run: core context-install --target "
                       + ContextInstallTarget.Skill;
            }

            return "Agent instructions Core wrote in this project:\n" + string.Join("\n", lines);
        }

        private static string Staleness(ContextInstallTarget target, string text, string[] fields,
            OperationCatalog catalog, string coreVersion) {
            var stampedVersion = fields.Length == 3 && fields[1] == GeneratedBlock.Generator ? fields[2] : null;

            if (stampedVersion == null || stampedVersion == GeneratedBlock.Format) {
                return EarlierCore + coreVersion;
            }

            if (!string.Equals(stampedVersion, coreVersion, StringComparison.Ordinal)) {
                return "stamped core " + stampedVersion + ", installed " + coreVersion;
            }

            if (!GeneratedBlock.IsCurrent(text, BlockName, coreVersion)) {
                return "its text was edited";
            }

            var body = GeneratedBlock.Body(text, BlockName);
            var expected = GeneratedBlock.Body(Render(target, string.Empty, catalog, coreVersion), BlockName);
            return string.Equals(body, expected, StringComparison.Ordinal) ? null : "the installed operations changed";
        }

        private static bool NamesTheSkill(string text) {
            var lines = text.Replace("\r\n", "\n").Split('\n');

            if (lines.Length == 0 || lines[0].Trim() != "---") {
                return false;
            }

            for (var index = 1; index < lines.Length && lines[index].Trim() != "---"; index++) {
                if (lines[index].Trim() == "name: " + AgentContextStub.SkillName) {
                    return true;
                }
            }

            return false;
        }

        private static string Stamp(string text, string coreVersion) {
            GeneratedBlock.TryFind(text, BlockName, out var start, out _);
            var hash = GeneratedBlock.StoredHash(text, BlockName);
            var plain = GeneratedBlock.Marker(BlockName, hash, GeneratedBlock.Format);
            return text.Substring(0, start) + GeneratedBlock.Marker(BlockName, hash, coreVersion)
                   + text.Substring(start + plain.Length);
        }
    }
}
