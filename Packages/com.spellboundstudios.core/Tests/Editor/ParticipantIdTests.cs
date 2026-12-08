// Copyright (c) Spellbound Studios. All rights reserved.

using System;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using Spellbound.Core.Participants;

namespace Spellbound.Core.Editor.Tests {
    public class ParticipantIdTests {
        [Test]
        public void NoneIsTheDefaultAndReadsAsNone() {
            Assert.AreEqual(0UL, ParticipantId.None.Value);
            Assert.AreEqual(ParticipantId.None, default(ParticipantId));
            Assert.AreEqual("none", ParticipantId.None.ToString());
            Assert.AreEqual("42", new ParticipantId(42).ToString());
        }

        [Test]
        public void OnlyNoneIsNone() {
            Assert.IsTrue(ParticipantId.None.IsNone);
            Assert.IsTrue(default(ParticipantId).IsNone);
            Assert.IsFalse(new ParticipantId(1).IsNone);
            Assert.IsFalse(new ParticipantId(ulong.MaxValue).IsNone);
        }

        [Test]
        public void ParticipantsCompareByValue() {
            Assert.AreEqual(new ParticipantId(7), new ParticipantId(7));
            Assert.IsTrue(new ParticipantId(7) == new ParticipantId(7));
            Assert.IsTrue(new ParticipantId(7) != new ParticipantId(8));
            Assert.IsFalse(new ParticipantId(7).Equals((object)7UL));
            Assert.AreEqual(new ParticipantId(7).GetHashCode(), new ParticipantId(7).GetHashCode());
        }

        [Test]
        public void TheIdIsAReadonlyStructOverOneUnsignedLong() {
            var type = typeof(ParticipantId);
            var fields = type.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);

            Assert.IsTrue(type.IsValueType);
            Assert.IsTrue(type.CustomAttributes.Any(
                attribute => attribute.AttributeType.Name == "IsReadOnlyAttribute"));
            Assert.AreEqual(1, fields.Length);
            Assert.AreEqual(typeof(ulong), fields[0].FieldType);
            Assert.IsTrue(fields[0].IsInitOnly);
        }

        [Test]
        public void TheIdNamesNoConnectionOrPlatformType() {
            var type = typeof(ParticipantId);
            var named = type.GetMembers(BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public
                                        | BindingFlags.NonPublic | BindingFlags.DeclaredOnly)
                .SelectMany(TypesNamedBy)
                .Where(named => named != type)
                .Distinct()
                .ToArray();

            Assert.That(named, Is.SubsetOf(new[] {
                typeof(ulong), typeof(bool), typeof(int), typeof(string), typeof(object), typeof(void)
            }));
            Assert.AreEqual(type.Assembly, typeof(CoreKit).Assembly);
        }

        private static Type[] TypesNamedBy(MemberInfo member) {
            switch (member) {
                case FieldInfo field:
                    return new[] { field.FieldType };
                case PropertyInfo property:
                    return new[] { property.PropertyType };
                case MethodBase method:
                    var parameters = method.GetParameters().Select(parameter => parameter.ParameterType);
                    return method is MethodInfo returning
                        ? parameters.Append(returning.ReturnType).ToArray()
                        : parameters.ToArray();
                default:
                    return Array.Empty<Type>();
            }
        }
    }
}
