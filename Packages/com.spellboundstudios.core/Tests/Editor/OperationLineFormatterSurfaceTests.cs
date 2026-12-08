// Copyright (c) Spellbound Studios. All rights reserved.

using System.Linq;
using System.Reflection;
using NUnit.Framework;
using Spellbound.Core.Operations;

namespace Spellbound.Core.Editor.Tests {
    public class OperationLineFormatterSurfaceTests {
        [Test]
        public void NoPublicMethodFormatsOneValue() {
            var publicNames = typeof(OperationLineFormatter)
                .GetMethods(BindingFlags.Public | BindingFlags.Static)
                .Select(method => method.Name);

            CollectionAssert.DoesNotContain(publicNames, "FormatValue");
        }
    }
}
