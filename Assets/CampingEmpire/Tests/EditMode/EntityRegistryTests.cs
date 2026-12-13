using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using CampingEmpire.Core;
using NUnit.Framework;

namespace CampingEmpire.Tests
{
    public sealed class EntityRegistryTests
    {
        private static ContentCatalog Catalog() => new ContentCatalog(1, new[]
        {
            new ContentDefinition("base:tap", 1, Array.Empty<string>())
        });

        [Test]
        public void RestoreKeepsIdHighWaterMarkAndReturnsEntriesInNumericOrder()
        {
            var registry = new EntityRegistry(Catalog(), 8, new[]
            {
                new EntityEntry(5, "base:tap"), new EntityEntry(2, "base:tap")
            });
            var before = registry.CaptureEntries();

            Assert.That(registry.Create("base:tap").Id, Is.EqualTo(9));
            Assert.That(registry.Remove(9), Is.True);
            Assert.That(registry.TryGet(9, out _), Is.False);
            Assert.That(registry.Create("base:tap").Id, Is.EqualTo(10));
            Assert.That(registry.TryGet(10, out EntityEntry current), Is.True);
            Assert.That(current.DefinitionId, Is.EqualTo("base:tap"));
            Assert.That(before.Select(entry => entry.Id), Is.EqualTo(new long[] { 2, 5 }));
            Assert.That(registry.CaptureEntries().Select(entry => entry.Id), Is.EqualTo(new long[] { 2, 5, 10 }));
        }

        [Test]
        public void RestoreRejectsDuplicateIdsAndMissingDefinitions()
        {
            ContentCatalog catalog = Catalog();
            var existing = new EntityEntry(1, "base:tap");
            Assert.That(Assert.Throws<InvalidDataException>(() => new EntityRegistry(catalog, 1, new[] { existing, existing })).Message,
                Does.Contain("Duplicate entity ID 1"));
            Assert.That(Assert.Throws<InvalidDataException>(() => new EntityRegistry(catalog, 1, new[] { new EntityEntry(1, "base:missing") })).Message,
                Does.Contain("definition present"));
        }

        [TestCase(0)]
        [TestCase(3)]
        public void RestoreRejectsIdsOutsideSavedRange(long id) => Assert.Throws<InvalidDataException>(() =>
            new EntityRegistry(Catalog(), 2, new[] { new EntityEntry(id, "base:tap") }));

        [Test]
        public void UnknownDefinitionDoesNotConsumeAnId()
        {
            var registry = new EntityRegistry(Catalog());

            Assert.Throws<InvalidDataException>(() => registry.Create("base:missing"));

            Assert.That(registry.CaptureEntries(), Is.Empty);
            Assert.That(registry.LastIssuedId, Is.Zero);
            Assert.That(registry.Create("base:tap").Id, Is.EqualTo(1));
        }

        [Test]
        public void RepeatedLookupReturnsAllStableIds()
        {
            const int count = 1000;
            const int passes = 10;
            var registry = new EntityRegistry(Catalog());
            for (int i = 0; i < count; i++) registry.Create("base:tap");

            long total = 0;
            var timer = Stopwatch.StartNew();
            for (int pass = 0; pass < passes; pass++)
            {
                for (int id = 1; id <= count; id++)
                {
                    if (registry.TryGet(id, out EntityEntry entry)) total += entry.Id;
                }
            }
            timer.Stop();

            Assert.That(total, Is.EqualTo(passes * (long)count * (count + 1) / 2));
            TestContext.WriteLine(FormattableString.Invariant($"P01-03: {count * passes} registry lookups in {timer.Elapsed.TotalMilliseconds:F3} ms"));
        }
    }
}
