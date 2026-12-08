// Copyright (c) Spellbound Studios. All rights reserved.

using System;
using NUnit.Framework;
using Spellbound.Core.Observations;
using Spellbound.Core.Simulation;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Spellbound.Core.Editor.Tests {
    public class TickClockSceneTests {
        private const string AdvanceStepTypeName = "TickClockAdvanceStep";
        private const string AnchorSceneName = "Anchor.unity";

        private SceneSetup[] _sceneSetup;
        private AuthoringTestFolder _folder;

        [SetUp]
        public void OpenASavedAnchorScene() {
            for (var index = 0; index < SceneManager.sceneCount; index++) {
                if (SceneManager.GetSceneAt(index).isDirty) {
                    Assert.Ignore("An open scene has unsaved changes; save it before running this test.");
                }
            }

            _sceneSetup = EditorSceneManager.GetSceneManagerSetup();
            _folder = new AuthoringTestFolder();
            var anchor = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            EditorSceneManager.SaveScene(anchor, _folder.Path + "/" + AnchorSceneName);
        }

        [TearDown]
        public void RestoreTheScenes() {
            if (_folder == null) {
                return;
            }

            if (_sceneSetup.Length > 0) {
                EditorSceneManager.RestoreSceneManagerSetup(_sceneSetup);
            }
            else {
                EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            }

            _folder.Dispose();
            _folder = null;
        }

        [Test]
        public void ClosingTheWorldSceneDestroysItsClockDriver() {
            var world = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            var clock = CoreKit.Time.StartClock(TickRate.PerSecond(20), world, ObservationContext.Discard);

            try {
                var host = Host();
                Assert.IsNotNull(host);
                Assert.AreEqual(world, host.scene);

                EditorSceneManager.CloseScene(world, true);

                Assert.IsTrue(host == null);
                Assert.IsNull(Host());
            }
            finally {
                CoreKit.Time.StopClock(clock);
            }
        }

        [Test]
        public void AClockNeedsALoadedScene() {
            Assert.Throws<ArgumentException>(() =>
                CoreKit.Time.StartClock(TickRate.PerSecond(20), default(Scene), ObservationContext.Discard));
            Assert.IsNull(Host());
        }

        private static GameObject Host() {
            foreach (var behaviour in Resources.FindObjectsOfTypeAll<MonoBehaviour>()) {
                if (behaviour != null && behaviour.GetType().Name == AdvanceStepTypeName) {
                    return behaviour.gameObject;
                }
            }

            return null;
        }
    }
}
