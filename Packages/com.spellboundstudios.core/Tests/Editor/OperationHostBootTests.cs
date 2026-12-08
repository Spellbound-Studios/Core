// Copyright (c) Spellbound Studios. All rights reserved.

using System.Linq;
using System.Reflection;
using NUnit.Framework;
using Spellbound.Core.Observations;
using Spellbound.Core.Operations;
using Spellbound.Core.Editor.Tests.OperationFixture;
using UnityEditor;
using UnityEngine;

namespace Spellbound.Core.Editor.Tests {
    public class OperationHostBootTests {
        private const BindingFlags StaticMembers = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;

        [Test]
        public void TheHostIsBuiltAtBootBeforeAnyRead() {
            var field = typeof(CoreKit).GetFields(StaticMembers)
                .Single(member => member.FieldType == typeof(OperationHost));
            var bootMethods = typeof(CoreKit).GetMethods(StaticMembers)
                .Where(method => method.GetCustomAttribute<RuntimeInitializeOnLoadMethodAttribute>() != null).ToList();
            Assert.IsNotEmpty(bootMethods);
            var live = field.GetValue(null);

            try {
                field.SetValue(null, null);

                foreach (var method in bootMethods) {
                    method.Invoke(null, null);
                }

                Assert.IsNotNull(field.GetValue(null));
                Assert.AreSame(field.GetValue(null), CoreKit.Operations);
                Assert.IsTrue(bootMethods.Any(method =>
                    method.GetCustomAttribute<InitializeOnLoadMethodAttribute>() != null));
            }
            finally {
                field.SetValue(null, live);
            }
        }

        [Test]
        public void TwoHostsEachRegisterAnInstanceOfOneTypeAndBothRunIt() {
            var first = new OperationHost(new OperationCatalog(() => new[] { typeof(FixtureOperations).Assembly }),
                () => ScriptableObject.CreateInstance<OperationSettings>());
            var second = new OperationHost(new OperationCatalog(() => new[] { typeof(FixtureOperations).Assembly }),
                () => ScriptableObject.CreateInstance<OperationSettings>());
            var firstCounter = new FixtureLiveCounter();
            var secondCounter = new FixtureLiveCounter();
            var developer = OperationCaller.Development();

            Assert.AreEqual(1, first.Catalog.Register(firstCounter));
            Assert.AreEqual(1, second.Catalog.Register(secondCounter));

            Assert.AreEqual("succeeded: 2",
                first.Run("fixture count-up 2", developer, ObservationContext.Discard).Result.Text);
            Assert.AreEqual("succeeded: 5",
                second.Run("fixture count-up 5", developer, ObservationContext.Discard).Result.Text);
            Assert.AreEqual(2, firstCounter.Count);
            Assert.AreEqual(5, secondCounter.Count);
        }
    }
}
