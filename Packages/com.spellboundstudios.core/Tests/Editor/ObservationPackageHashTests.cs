// Copyright (c) Spellbound Studios. All rights reserved.

using System;
using NUnit.Framework;
using Spellbound.Core.Observations;

namespace Spellbound.Core.Editor.Tests {
    public class ObservationPackageHashTests {
        private const string Package = "packagehashtests";
        private const int Writes = 9;

        private static readonly Counter Landed = CoreKit.Observations.Counter(Package + ".body.landed",
            "A body landed on the ground.");

        private ObservationContext _context;

        [SetUp]
        public void CreateContext() {
            _context = CoreKit.Observations.CreateContext(
                "packagehash_" + Guid.NewGuid().ToString("N").Substring(0, 8));
        }

        [TearDown]
        public void DisposeContext() {
            _context.Dispose();
        }

        [Test]
        public void EachWriteAfterThePackagesFirstHashesThePackageNameOnce() {
            Landed.Add(_context);
            var hashesAfterTheFirstWrite = _context.PackageNameHashes;

            for (var write = 0; write < Writes; write++) {
                Landed.Add(_context);
            }

            Assert.AreEqual(Writes, _context.PackageNameHashes - hashesAfterTheFirstWrite);
            Assert.AreEqual((uint)(Writes + 1), _context.PackageVersion(Package));
        }
    }
}
