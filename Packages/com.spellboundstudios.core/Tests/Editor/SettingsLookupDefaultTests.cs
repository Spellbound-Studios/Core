// Copyright (c) Spellbound Studios. All rights reserved.

using NUnit.Framework;

namespace Spellbound.Core.Editor.Tests {
    public class SettingsLookupDefaultTests {
        private SettingsLookupState _state;

        [TearDown]
        public void ForgetTheDefault() {
            _state.Dispose();
        }

        [TestCase(true)]
        [TestCase(false)]
        public void AskingTwiceReturnsTheSameDefault(bool readsStoredAssets) {
            _state = new SettingsLookupState(readsStoredAssets);

            var first = CoreKit.Settings.Get<RetryTestSettings>();
            var second = CoreKit.Settings.Get<RetryTestSettings>();

            Assert.IsNotNull(first, "No default was created.");
            Assert.AreSame(first, second, "Asking twice created two defaults.");
        }

        [TestCase(true)]
        [TestCase(false)]
        public void TheDefaultHoldsTheClassValues(bool readsStoredAssets) {
            _state = new SettingsLookupState(readsStoredAssets);

            var settings = CoreKit.Settings.Get<RetryTestSettings>();

            Assert.IsNotNull(settings, "No default was created.");
            Assert.AreEqual(3, settings.attempts);
            Assert.AreEqual(0.5f, settings.delaySeconds);
        }

        [TestCase(true)]
        [TestCase(false)]
        public void TryGetReturnsFalseForTheDefault(bool readsStoredAssets) {
            _state = new SettingsLookupState(readsStoredAssets);
            Assert.IsNotNull(CoreKit.Settings.Get<RetryTestSettings>(), "No default was created.");

            var found = CoreKit.Settings.TryGet(out RetryTestSettings settings);

            Assert.IsFalse(found, "TryGet answered true for the kept default.");
            Assert.IsNull(settings);
        }

        [Test]
        public void KeepingTheDefaultRaisesNoChange() {
            _state = new SettingsLookupState(false);

            var kept = CoreKit.Settings.Get<RetryTestSettings>();

            Assert.IsNotNull(kept, "No default was created.");
            Assert.IsEmpty(_state.Changes, "Creating the default raised Changed.");
            Assert.IsFalse(CoreKit.Settings.TryGet(out RetryTestSettings _),
                "The kept default counted as an assigned asset.");
        }
    }
}
