// Copyright (c) Spellbound Studios. All rights reserved.

using System;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using NUnit.Framework;
using Spellbound.Core.Logging;
using Spellbound.Core.Operations;
using Spellbound.Core.Editor.Tests.OperationFixture;

namespace Spellbound.Core.Editor.Tests {
    public class OperationIdentifierTests {
        private const string UnmarkedAssemblyName = "Spellbound.Core.Tests.UnmarkedOperations";

        private static readonly Assembly Fixture = typeof(FixtureOperations).Assembly;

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
            Log.RemoveSink(_recording);
            _suspension.Dispose();
        }

        [Test]
        public void TwoNamesWhoseIdentifiersCollideAreRefusedWithBothNames() {
            var identifier = OperationDescription.ComputeIdentifier("fixture", "nqgywjog");
            Assert.AreEqual(identifier, OperationDescription.ComputeIdentifier("fixture", "gslhttku"));
            var catalog = new OperationCatalog(() => new[] { Fixture });
            Assert.IsNotNull(catalog.Group("fixture"));
            var errorsBefore = _recording.CountOf(LogLevel.Error);

            var added = catalog.Register(new FixtureCollidingOperations());

            Assert.AreEqual(1, added);
            var errors = _recording.Entries.Where(entry => entry.Level == LogLevel.Error).Skip(errorsBefore).ToList();
            Assert.AreEqual(1, errors.Count);
            StringAssert.Contains("fixture nqgywjog", errors[0].Message);
            StringAssert.Contains("fixture gslhttku", errors[0].Message);
            Assert.AreEqual("nqgywjog", catalog.Describe(identifier).Name);
            Assert.IsNull(catalog.Describe("fixture", "gslhttku"));
        }

        [Test]
        public void AnAssemblyThatDeclaresOperationsWithoutAGroupIsNamedInOneLine() {
            var unmarked = EmitUnmarkedAssembly();
            var catalog = new OperationCatalog(() => new[] {
                Fixture, typeof(OperationIdentifierTests).Assembly, unmarked
            });

            Assert.IsNotNull(catalog.Group("fixture"));

            var errors = _recording.Entries.Where(entry => entry.Level == LogLevel.Error).ToList();
            Assert.AreEqual(1, errors.Count);
            StringAssert.Contains(UnmarkedAssemblyName, errors[0].Message);
            Assert.IsEmpty(catalog.FindByName("ping"));
        }

        private static Assembly EmitUnmarkedAssembly() {
            var name = new AssemblyName(UnmarkedAssemblyName);
            var assembly = AssemblyBuilder.DefineDynamicAssembly(name, AssemblyBuilderAccess.Run);
            var module = assembly.DefineDynamicModule(UnmarkedAssemblyName);
            var type = module.DefineType("UnmarkedOperations",
                TypeAttributes.Public | TypeAttributes.Abstract | TypeAttributes.Sealed);
            var method = type.DefineMethod("Ping", MethodAttributes.Public | MethodAttributes.Static, typeof(string),
                Type.EmptyTypes);
            var instructions = method.GetILGenerator();
            instructions.Emit(OpCodes.Ldstr, "pong");
            instructions.Emit(OpCodes.Ret);
            var constructor = typeof(OperationAttribute).GetConstructor(new[] {
                typeof(string), typeof(string), typeof(OperationEffect)
            });
            method.SetCustomAttribute(new CustomAttributeBuilder(constructor,
                new object[] { "ping", "Answers pong.", OperationEffect.Reads }));
            type.CreateType();
            return assembly;
        }
    }
}
