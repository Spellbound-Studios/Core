// Copyright (c) Spellbound Studios. All rights reserved.

using System;
using System.Collections.Generic;
using System.IO;
using Spellbound.Core.Observations;
using Spellbound.Core.Operations;
using Spellbound.Core.UnityLedger;
using UnityEngine;

namespace Spellbound.Core.Editor.Tests {
    internal sealed class LedgerFixture : IDisposable {
        public const string Header = "| Id | Ours | Ours (type) | Unity item | Verdict | Judged at | Reason "
                                     + "| Evidence | Watch packages | Watch words |";

        public const string Separator = "|---|---|---|---|---|---|---|---|---|---|";

        private readonly Func<IReadOnlyList<InstalledPackageDescription>> _installedBefore;
        private readonly List<InstalledPackageDescription> _installed = new List<InstalledPackageDescription>();
        private readonly OperationSettings _settings;

        public LedgerFixture(bool keepInstalledPackages) {
            Folder = Path.Combine(Path.GetTempPath(), "SpellboundLedgerFixture" + Guid.NewGuid().ToString("N"));
            ProjectFolder = Path.Combine(Folder, "ProjectLedger");
            Directory.CreateDirectory(ProjectFolder);
            _settings = ScriptableObject.CreateInstance<OperationSettings>();
            _settings.ledgerFolder = ProjectFolder;
            _installedBefore = InstalledPackages.Source;

            if (keepInstalledPackages) {
                _installed.AddRange(InstalledPackages.All());
            }

            InstalledPackages.Source = () => _installed;
            Host = new OperationHost { Settings = _settings };
        }

        public string Folder { get; }

        public string ProjectFolder { get; }

        public OperationHost Host { get; }

        public static string EditorVersion => LedgerStaleness.EditorMajorMinor(Application.unityVersion);

        public static string Row(string id, string type, string verdict, string evidence = "evidence") {
            return "| " + id + " | Core " + id + " | " + type + " | Unity item | " + verdict + " | " + EditorVersion
                   + " | reason | " + evidence + " | | |";
        }

        public string WriteProjectLedger(string fileName, string text) {
            var path = Path.Combine(ProjectFolder, fileName);
            File.WriteAllText(path, text);
            return path;
        }

        public string AddPackage(string name, string ledgerSection) {
            var path = Path.Combine(Folder, name);
            Directory.CreateDirectory(path);
            File.WriteAllText(Path.Combine(path, AgentContextFile.FileName),
                "# " + name + "\n\n## Purpose\n\nA fixture.\n\n## " + AgentContextFile.LedgerHeading + "\n\n"
                + ledgerSection + "\n");
            _installed.Add(new InstalledPackageDescription(name, name, "1.0.0", path));
            return Path.Combine(path, AgentContextFile.FileName);
        }

        public void AddPackageWithoutLedger(string name) {
            var path = Path.Combine(Folder, name);
            Directory.CreateDirectory(path);
            File.WriteAllText(Path.Combine(path, AgentContextFile.FileName),
                "# " + name + "\n\n## Purpose\n\nA fixture with no ledger.\n");
            _installed.Add(new InstalledPackageDescription(name, name, "1.0.0", path));
        }

        public string Run(string line) {
            return Host.Run(line, OperationCaller.Development(), ObservationContext.Discard).Result.Text;
        }

        public void Dispose() {
            InstalledPackages.Source = _installedBefore;
            UnityEngine.Object.DestroyImmediate(_settings);

            if (Directory.Exists(Folder)) {
                Directory.Delete(Folder, true);
            }
        }
    }
}
