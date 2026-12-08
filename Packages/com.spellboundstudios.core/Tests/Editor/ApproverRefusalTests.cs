// Copyright (c) Spellbound Studios. All rights reserved.

using NUnit.Framework;
using Spellbound.Core.Observations;
using Spellbound.Core.Operations;
using Spellbound.Core.Operations.Editor;
using UnityEngine;

namespace Spellbound.Core.Editor.Tests {
    public class ApproverRefusalTests {
        private AuthoringTestFolder _folder;
        private OperationHost _host;

        [SetUp]
        public void SetUp() {
            _folder = new AuthoringTestFolder();
            var settings = ScriptableObject.CreateInstance<OperationSettings>();
            settings.draftsFolder = _folder.Path;
            _host = new OperationHost(new OperationCatalog(() => new[] {
                typeof(OperationHost).Assembly, typeof(CoreEditorOperations).Assembly
            }), () => settings);
        }

        [TearDown]
        public void TearDown() {
            _folder.Dispose();
        }

        [Test]
        public void ARefusedApproveSaysThatAPersonApprovesTheDraft() {
            var draft = _folder.Create("Unapproved", "Unapproved", 1);
            var caller = new OperationCaller("pipeline", OperationAudiences.Developer);
            var text = _host.Run("core approve --target asset:" + _folder.Path + "/" + draft.name + ".asset --to "
                                 + _folder.Path, caller, ObservationContext.Discard).Result.Text;

            Assert.AreEqual("refused: core approve needs audience 'approver'; the caller 'pipeline' holds 'developer'\n"
                            + "A person runs: core approve\n"
                            + "A person approves drafts: report the validation and the preview, and ask a person to"
                            + " approve it.", text);
        }
    }
}
