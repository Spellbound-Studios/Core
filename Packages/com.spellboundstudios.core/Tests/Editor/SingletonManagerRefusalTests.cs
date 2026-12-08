// Copyright (c) Spellbound Studios. All rights reserved.

using NUnit.Framework;
using Spellbound.Core.Logging;
using Spellbound.Core.Tooling;

namespace Spellbound.Core.Editor.Tests {
    public class SingletonManagerRefusalTests {
        private sealed class Service {
            private readonly string _name;

            public Service(string name) {
                _name = name;
            }

            public override string ToString() {
                return _name;
            }
        }

        private RecordingLogSink _recording;
        private Log.SinkSuspension _suspension;

        [SetUp]
        public void SetUp() {
            _suspension = Log.SuspendSinks();
            _recording = new RecordingLogSink(LogLevel.Verbose);
            Log.AddSink(_recording, null, LogLevel.Verbose);
        }

        [TearDown]
        public void TearDown() {
            SingletonManager.UnregisterSingleton<Service>();
            Log.RemoveSink(_recording);
            _suspension.Dispose();
        }

        [Test]
        public void ASecondRegistrationOfOneTypeIsRefusedWithBothNamesAndTheFirstStays() {
            var registered = new Service("harbour service");
            var newcomer = new Service("tavern service");

            SingletonManager.RegisterSingleton(registered);
            SingletonManager.RegisterSingleton(newcomer);

            Assert.AreSame(registered, SingletonManager.GetSingletonInstance<Service>());
            Assert.AreEqual(1, _recording.CountOf(LogLevel.Error));
            StringAssert.Contains("harbour service", _recording.Entries[0].Message);
            StringAssert.Contains("tavern service", _recording.Entries[0].Message);
        }
    }
}
