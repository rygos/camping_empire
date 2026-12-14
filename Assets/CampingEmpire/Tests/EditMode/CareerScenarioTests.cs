using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using CampingEmpire.Core;
using CampingEmpire.Infrastructure;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace CampingEmpire.Tests
{
    public sealed class CareerScenarioTests
    {
        private const string ReferencePath = "Assets/CampingEmpire/Content/CareerScenario.json";
        private const string ReferenceHash = "d01a22eef74c3d0e720fa028867b88405dfd12f5a0f7618e753707bbaa39483c";
        private const string OneHundredCentScenario =
            "{\"schemaVersion\":1,\"difficulty\":\"career\",\"epoch\":\"0001-04-01T00:00:00\"," +
            "\"lease\":{\"municipalityId\":\"meadow-county\",\"areaSquareMeters\":1,\"monthlyRentCents\":0}," +
            "\"tariffs\":{\"pitchNightCents\":0,\"adultCents\":0,\"dogCents\":0,\"powerCentsPerKwh\":0,\"waterCentsPerCubicMeter\":0," +
            "\"seasonBasisPoints\":{\"winter\":0,\"spring\":0,\"summer\":0,\"autumn\":0}}," +
            "\"parcels\":[{\"id\":1,\"definitionId\":\"base:pitch\"}],\"supply\":[]," +
            "\"openingEntries\":[{\"id\":1,\"kind\":\"bank\",\"targetId\":0,\"amountCents\":100}," +
            "{\"id\":2,\"kind\":\"parcel\",\"targetId\":1,\"amountCents\":0}]}";

        private static readonly DateTime Epoch = new DateTime(1, 4, 1);
        private static readonly string[] SupplyDefinitions =
        {
            "base:reception",
            "base:sanitary",
            "base:power-grid",
            "base:water-grid",
            "base:wastewater-grid",
            "base:hand-mower",
            "base:basic-tools"
        };

        [Test]
        public void ReferenceFixtureMatchesTheCareerProfile()
        {
            CareerScenario scenario = LoadReference();
            OpenedCareer opened = scenario.Open(417, ReferenceCatalog());
            OpeningEntry bank = scenario.OpeningEntries.Single(entry => entry.Kind == OpeningKind.Bank);

            Assert.That(scenario.SchemaVersion, Is.EqualTo(1));
            Assert.That(scenario.Difficulty, Is.EqualTo(CareerScenario.CareerProfile));
            Assert.That(scenario.Epoch, Is.EqualTo(Epoch));
            Assert.That(scenario.Epoch.Kind, Is.EqualTo(DateTimeKind.Unspecified));
            Assert.That(scenario.Lease.MunicipalityId, Is.EqualTo("meadow-county"));
            Assert.That(scenario.Lease.AreaSquareMeters, Is.EqualTo(10_000));
            Assert.That(scenario.Lease.MonthlyRentCents, Is.EqualTo(60_000));
            Assert.That(scenario.Tariffs.PitchNightCents, Is.EqualTo(2_800));
            Assert.That(scenario.Tariffs.AdultCents, Is.EqualTo(500));
            Assert.That(scenario.Tariffs.DogCents, Is.EqualTo(300));
            Assert.That(scenario.Tariffs.PowerCentsPerKwh, Is.EqualTo(32));
            Assert.That(scenario.Tariffs.WaterCentsPerCubicMeter, Is.EqualTo(500));
            Assert.That(scenario.Tariffs.Season.Winter, Is.EqualTo(1_500));
            Assert.That(scenario.Tariffs.Season.Spring, Is.EqualTo(6_500));
            Assert.That(scenario.Tariffs.Season.Summer, Is.EqualTo(13_000));
            Assert.That(scenario.Tariffs.Season.Autumn, Is.EqualTo(5_500));
            Assert.That(scenario.Parcels.Select(parcel => parcel.Id), Is.EqualTo(Longs(1, 8)));
            Assert.That(scenario.Parcels.Select(parcel => parcel.DefinitionId), Is.All.EqualTo("base:pitch"));
            Assert.That(scenario.Supply.Select(item => item.Id), Is.EqualTo(Longs(9, 15)));
            Assert.That(scenario.Supply.Select(item => item.DefinitionId), Is.EqualTo(SupplyDefinitions));
            Assert.That(scenario.OpeningEntries.Select(entry => entry.Id), Is.EqualTo(Longs(1, 16)));
            Assert.That(bank.TargetId, Is.EqualTo(0));
            Assert.That(bank.AmountCents, Is.EqualTo(2_500_000));
            Assert.That(opened.BankCents, Is.EqualTo(bank.AmountCents));
            Assert.That(scenario.OpeningEntries.Where(entry => entry.Kind != OpeningKind.Bank).Select(entry => entry.AmountCents), Is.All.EqualTo(0));
            Assert.That(scenario.OpeningEntries.Count(entry => entry.AmountCents != 0), Is.EqualTo(1));
            Assert.That(opened.Hash, Is.EqualTo(ReferenceHash));
            Assert.That(opened.CatalogHash, Is.EqualTo(ReferenceCatalog().Hash));
            TestContext.WriteLine($"P02-01 career hash seed 417: {opened.Hash}");
        }

        [Test]
        public void SameSeedProducesIdenticalStartData()
        {
            ContentCatalog catalog = ReferenceCatalog();
            CareerScenario first = LoadReference();
            CareerScenario second = LoadReference();
            OpenedCareer opened = first.Open(417, catalog);
            OpenedCareer repeated = first.Open(417, catalog);
            OpenedCareer decodedAgain = second.Open(417, catalog);
            OpenedCareer constructed = ReferenceScenario().Open(417, catalog);
            OpenedCareer otherSeed = first.Open(418, catalog);
            ContentCatalog extra = new ContentCatalog(1, catalog.Definitions.Concat(new[] { new ContentDefinition("base:marker", 1, Array.Empty<string>()) }));
            OpenedCareer otherCatalog = first.Open(417, extra);

            Assert.That(repeated.Hash, Is.EqualTo(opened.Hash));
            Assert.That(decodedAgain.Hash, Is.EqualTo(opened.Hash));
            Assert.That(constructed.Hash, Is.EqualTo(opened.Hash));
            Assert.That(repeated.BankCents, Is.EqualTo(opened.BankCents));
            Assert.That(otherSeed.Hash, Is.Not.EqualTo(opened.Hash));
            Assert.That(otherSeed.BankCents, Is.EqualTo(opened.BankCents));
            Assert.That(otherSeed.Scenario.Parcels, Has.Count.EqualTo(8));
            Assert.That(otherSeed.Scenario.Lease.MonthlyRentCents, Is.EqualTo(60_000));
            Assert.That(otherCatalog.Hash, Is.Not.EqualTo(opened.Hash));
            Assert.That(otherCatalog.BankCents, Is.EqualTo(opened.BankCents));
            Assert.That(otherCatalog.CatalogHash, Is.EqualTo(extra.Hash));
        }

        [Test]
        public void CashAndAssetsComeOnlyFromOpeningEntries()
        {
            ContentCatalog catalog = PitchCatalog();
            CareerScenario decoded = Decode(OneHundredCentScenario);
            CareerScenario built = new CareerScenario(1, "career", Epoch, SmallLease(), ZeroTariff(),
                new[] { new ScenarioParcel(1, "base:pitch") }, Array.Empty<ScenarioSupply>(),
                new[] { Bank(100), new OpeningEntry(2, OpeningKind.Parcel, 1, 0) });

            OpenedCareer first = decoded.Open(417, catalog);
            OpenedCareer second = decoded.Open(417, catalog);

            Assert.That(first.BankCents, Is.EqualTo(100));
            Assert.That(second.BankCents, Is.EqualTo(100));
            Assert.That(first.Hash, Is.EqualTo(second.Hash));
            Assert.That(built.Open(417, catalog).BankCents, Is.EqualTo(100));
            Assert.That(built.Open(417, catalog).Hash, Is.EqualTo(first.Hash));
            Assert.That(decoded.OpeningEntries.Single(entry => entry.Kind == OpeningKind.Bank).AmountCents, Is.EqualTo(100));
        }

        [Test]
        public void InvalidScenarioDataIsRejected()
        {
            Assert.That(Reject("{").Message, Does.Contain("Incomplete"));
            Assert.That(Reject(OneHundredCentScenario.Replace("\"schemaVersion\":1", "\"schemaVersion\":2")).Message, Does.Contain("schema version 2"));
            Assert.That(Reject(OneHundredCentScenario.Replace("\"difficulty\":\"career\"", "\"difficulty\":\"career\",\"extra\":1")).Message, Does.Contain("Unexpected or repeated"));
            Assert.That(Reject(OneHundredCentScenario.Replace("\"schemaVersion\":1,", "\"schemaVersion\":1,\"schemaVersion\":1,")).Message, Does.Contain("Unexpected or repeated"));
            Assert.That(Reject(OneHundredCentScenario.Replace("\"pitchNightCents\":0", "\"pitchNightCents\":1.5")).Message, Does.Contain("canonical"));
            Assert.That(Reject(OneHundredCentScenario.Replace("\"monthlyRentCents\":0", "\"monthlyRentCents\":-1")).Message, Does.Contain("canonical"));
            Assert.That(Reject(OneHundredCentScenario.Replace("\"areaSquareMeters\":1", "\"areaSquareMeters\":01")).Message, Does.Contain("canonical").Or.Contain("Malformed"));
            Assert.That(Reject(OneHundredCentScenario.Replace("0001-04-01T00:00:00", "0001-04-01T00:00:00Z")).Message, Does.Contain("calendar minute"));
            Assert.That(Reject(OneHundredCentScenario.Replace("0001-04-01T00:00:00", "0001-04-01T00:00:30")).Message, Does.Contain("calendar minute"));
            Assert.That(Reject(OneHundredCentScenario.Replace("\"difficulty\":\"career\"", "\"difficulty\":\"sandbox\"")).Message, Does.Contain("career"));
            Assert.That(Reject(OneHundredCentScenario.Replace("\"kind\":\"parcel\"", "\"kind\":\"cash\"")).Message, Does.Contain("Unknown opening entry kind"));
            Assert.That(Reject(OneHundredCentScenario.Replace("\"amountCents\":0", "\"amountCents\":5")).Message, Does.Contain("zero amount"));
            Assert.That(Reject(OneHundredCentScenario.Replace("{\"id\":1,\"kind\":\"bank\",\"targetId\":0,\"amountCents\":100},", "")).Message, Does.Contain("exactly one bank"));
            Assert.That(Reject(OneHundredCentScenario.Replace("\"amountCents\":0}]}", "\"amountCents\":0},{\"id\":3,\"kind\":\"bank\",\"targetId\":0,\"amountCents\":50}]}")).Message, Does.Contain("exactly one bank"));
            Assert.That(Reject(OneHundredCentScenario.Replace(",{\"id\":2,\"kind\":\"parcel\",\"targetId\":1,\"amountCents\":0}", "")).Message, Does.Contain("no matching opening entry"));
            Assert.That(Reject(OneHundredCentScenario.Replace("\"parcels\":[{\"id\":1,\"definitionId\":\"base:pitch\"}]", "\"parcels\":[{\"id\":1,\"definitionId\":\"base:pitch\"},{\"id\":1,\"definitionId\":\"base:pitch\"}]")).Message, Does.Contain("strictly increasing"));
            Assert.That(Reject(OneHundredCentScenario.Replace("\"supply\":[]", "\"supply\":[{\"id\":1,\"definitionId\":\"base:pitch\"}]")).Message, Does.Contain("collides"));
            Assert.That(Reject(OneHundredCentScenario.Replace("\"targetId\":1", "\"targetId\":4")).Message, Does.Contain("unknown parcel"));
            Assert.That(Assert.Throws<InvalidDataException>(() => new Lease("meadow-county", 10, -1)).Message, Does.Contain("negative"));

            CareerScenario missing = Decode(OneHundredCentScenario.Replace("base:pitch", "base:missing"));
            Assert.That(Assert.Throws<InvalidDataException>(() => missing.Open(417, PitchCatalog())).Message, Does.Contain("missing definition 'base:missing'"));
        }

        [Test]
        public void ParcelAndSupplyLimitsAreEnforced()
        {
            ScenarioParcel[] parcels = Enumerable.Range(1, 64).Select(id => new ScenarioParcel(id, "base:pitch")).ToArray();
            var entries = new List<OpeningEntry> { Bank(100) };
            for (int i = 0; i < parcels.Length; i++)
                entries.Add(new OpeningEntry(i + 2, OpeningKind.Parcel, parcels[i].Id, 0));

            CareerScenario accepted = new CareerScenario(1, "career", Epoch, SmallLease(), ZeroTariff(), parcels, Array.Empty<ScenarioSupply>(), entries);
            Assert.That(accepted.Open(1, PitchCatalog()).BankCents, Is.EqualTo(100));
            ScenarioParcel[] tooManyParcels = parcels.Concat(new[] { new ScenarioParcel(65, "base:pitch") }).ToArray();
            Assert.That(Assert.Throws<InvalidDataException>(() => new CareerScenario(1, "career", Epoch, SmallLease(), ZeroTariff(), tooManyParcels, Array.Empty<ScenarioSupply>(), entries)).Message, Does.Contain("parcel limit"));

            ScenarioSupply[] supply = Enumerable.Range(1, 32).Select(id => new ScenarioSupply(id, "base:pitch")).ToArray();
            var supplyEntries = new List<OpeningEntry> { Bank(100) };
            for (int i = 0; i < supply.Length; i++)
                supplyEntries.Add(new OpeningEntry(i + 2, OpeningKind.Supply, supply[i].Id, 0));
            CareerScenario acceptedSupply = new CareerScenario(1, "career", Epoch, SmallLease(), ZeroTariff(), Array.Empty<ScenarioParcel>(), supply, supplyEntries);
            Assert.That(acceptedSupply.Open(1, PitchCatalog()).BankCents, Is.EqualTo(100));
            ScenarioSupply[] tooMuchSupply = supply.Concat(new[] { new ScenarioSupply(33, "base:pitch") }).ToArray();
            Assert.That(Assert.Throws<InvalidDataException>(() => new CareerScenario(1, "career", Epoch, SmallLease(), ZeroTariff(), Array.Empty<ScenarioParcel>(), tooMuchSupply, supplyEntries)).Message, Does.Contain("supply limit"));
        }

        [Test]
        public void NullArgumentsAndOversizedDocumentsAreRejected()
        {
            Assert.Throws<ArgumentNullException>(() => CareerScenarioJson.Decode(null));
            Assert.Throws<InvalidDataException>(() => CareerScenarioJson.Decode(Array.Empty<byte>()));
            var oversize = new byte[CareerScenario.MaximumDocumentBytes + 1];
            oversize[0] = (byte)'{';
            Assert.That(Assert.Throws<InvalidDataException>(() => CareerScenarioJson.Decode(oversize)).Message, Does.Contain("document size"));
            Assert.Throws<ArgumentNullException>(() => new CareerScenario(1, "career", Epoch, null, ZeroTariff(), Array.Empty<ScenarioParcel>(), Array.Empty<ScenarioSupply>(), new[] { Bank(100) }));
            Assert.Throws<ArgumentNullException>(() => new CareerScenario(1, "career", Epoch, SmallLease(), ZeroTariff(), null, Array.Empty<ScenarioSupply>(), new[] { Bank(100) }));
            Assert.Throws<ArgumentNullException>(() => Decode(OneHundredCentScenario).Open(417, null));
        }

        [Test]
        public void WhitespaceDoesNotChangeTheOpenedHash()
        {
            byte[] padded = new byte[] { 0xEF, 0xBB, 0xBF }.Concat(Encoding.UTF8.GetBytes("\n" + OneHundredCentScenario + "\n")).ToArray();
            string expected = Decode(OneHundredCentScenario).Open(417, PitchCatalog()).Hash;

            Assert.That(CareerScenarioJson.Decode(padded).Open(417, PitchCatalog()).Hash, Is.EqualTo(expected));
        }

        private static CareerScenario LoadReference()
        {
            TextAsset fixture = AssetDatabase.LoadAssetAtPath<TextAsset>(ReferencePath);
            Assert.That(fixture, Is.Not.Null);
            return CareerScenarioJson.Decode(fixture.bytes);
        }

        private static CareerScenario ReferenceScenario()
        {
            var parcels = new ScenarioParcel[8];
            var entries = new List<OpeningEntry> { new OpeningEntry(1, OpeningKind.Bank, 0, 2_500_000) };
            for (int i = 1; i <= 8; i++)
            {
                parcels[i - 1] = new ScenarioParcel(i, "base:pitch");
                entries.Add(new OpeningEntry(i + 1, OpeningKind.Parcel, i, 0));
            }

            var supply = new ScenarioSupply[SupplyDefinitions.Length];
            for (int i = 0; i < SupplyDefinitions.Length; i++)
            {
                supply[i] = new ScenarioSupply(9 + i, SupplyDefinitions[i]);
                entries.Add(new OpeningEntry(10 + i, OpeningKind.Supply, 9 + i, 0));
            }

            return new CareerScenario(1, "career", Epoch, new Lease("meadow-county", 10_000, 60_000),
                new StandardTariff(2_800, 500, 300, 32, 500, new SeasonBasisPoints(1_500, 6_500, 13_000, 5_500)),
                parcels, supply, entries);
        }

        private static ContentCatalog ReferenceCatalog() =>
            new ContentCatalog(1, new[] { "base:pitch" }.Concat(SupplyDefinitions).Select(id => new ContentDefinition(id, 1, Array.Empty<string>())));

        private static ContentCatalog PitchCatalog() =>
            new ContentCatalog(1, new[] { new ContentDefinition("base:pitch", 1, Array.Empty<string>()) });

        private static Lease SmallLease() => new Lease("meadow-county", 1, 0);

        private static StandardTariff ZeroTariff() => new StandardTariff(0, 0, 0, 0, 0, new SeasonBasisPoints(0, 0, 0, 0));

        private static OpeningEntry Bank(long amount) => new OpeningEntry(1, OpeningKind.Bank, 0, amount);

        private static IEnumerable<long> Longs(int first, int last) => Enumerable.Range(first, last - first + 1).Select(value => (long)value);

        private static CareerScenario Decode(string json) => CareerScenarioJson.Decode(Encoding.UTF8.GetBytes(json));

        private static InvalidDataException Reject(string json) => Assert.Throws<InvalidDataException>(() => Decode(json));
    }
}
