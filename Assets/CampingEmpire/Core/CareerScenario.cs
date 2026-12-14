using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Security.Cryptography;

namespace CampingEmpire.Core
{
    public enum OpeningKind
    {
        Bank = 1,
        Parcel = 2,
        Supply = 3
    }

    public sealed class Lease
    {
        public string MunicipalityId { get; }
        public long AreaSquareMeters { get; }
        public long MonthlyRentCents { get; }

        public Lease(string municipalityId, long areaSquareMeters, long monthlyRentCents)
        {
            if (!ModIdentity.IsValidId(municipalityId))
                throw new InvalidDataException("The municipality id must use lowercase letters, digits, '.', '_' or '-'.");
            if (areaSquareMeters <= 0)
                throw new InvalidDataException("The leased area must be positive.");
            if (monthlyRentCents < 0)
                throw new InvalidDataException("Monthly rent cannot be negative.");

            MunicipalityId = municipalityId;
            AreaSquareMeters = areaSquareMeters;
            MonthlyRentCents = monthlyRentCents;
        }
    }

    public sealed class SeasonBasisPoints
    {
        public int Winter { get; }
        public int Spring { get; }
        public int Summer { get; }
        public int Autumn { get; }

        public SeasonBasisPoints(int winter, int spring, int summer, int autumn)
        {
            if (winter < 0 || spring < 0 || summer < 0 || autumn < 0)
                throw new InvalidDataException("Season basis points cannot be negative.");

            Winter = winter;
            Spring = spring;
            Summer = summer;
            Autumn = autumn;
        }
    }

    public sealed class StandardTariff
    {
        public long PitchNightCents { get; }
        public long AdultCents { get; }
        public long DogCents { get; }
        public long PowerCentsPerKwh { get; }
        public long WaterCentsPerCubicMeter { get; }
        public SeasonBasisPoints Season { get; }

        public StandardTariff(long pitchNightCents, long adultCents, long dogCents, long powerCentsPerKwh,
            long waterCentsPerCubicMeter, SeasonBasisPoints season)
        {
            if (season == null)
                throw new ArgumentNullException(nameof(season));
            if (pitchNightCents < 0 || adultCents < 0 || dogCents < 0 || powerCentsPerKwh < 0 || waterCentsPerCubicMeter < 0)
                throw new InvalidDataException("Tariff amounts cannot be negative.");

            PitchNightCents = pitchNightCents;
            AdultCents = adultCents;
            DogCents = dogCents;
            PowerCentsPerKwh = powerCentsPerKwh;
            WaterCentsPerCubicMeter = waterCentsPerCubicMeter;
            Season = season;
        }
    }

    public sealed class ScenarioParcel
    {
        public long Id { get; }
        public string DefinitionId { get; }

        public ScenarioParcel(long id, string definitionId)
        {
            if (id <= 0)
                throw new InvalidDataException("Parcel ids must be positive.");
            if (!ContentDefinition.IsValidId(definitionId))
                throw new InvalidDataException("Parcel definition ids must use lowercase 'namespace:name' syntax.");

            Id = id;
            DefinitionId = definitionId;
        }
    }

    public sealed class ScenarioSupply
    {
        public long Id { get; }
        public string DefinitionId { get; }

        public ScenarioSupply(long id, string definitionId)
        {
            if (id <= 0)
                throw new InvalidDataException("Supply ids must be positive.");
            if (!ContentDefinition.IsValidId(definitionId))
                throw new InvalidDataException("Supply definition ids must use lowercase 'namespace:name' syntax.");

            Id = id;
            DefinitionId = definitionId;
        }
    }

    public sealed class OpeningEntry
    {
        public long Id { get; }
        public OpeningKind Kind { get; }
        public long TargetId { get; }
        public long AmountCents { get; }

        public OpeningEntry(long id, OpeningKind kind, long targetId, long amountCents)
        {
            if (id <= 0)
                throw new InvalidDataException("Opening entry ids must be positive.");
            if (kind == OpeningKind.Bank)
            {
                if (targetId != 0 || amountCents <= 0)
                    throw new InvalidDataException("Bank opening entry must target 0 and carry a positive amount.");
            }
            else if (kind == OpeningKind.Parcel || kind == OpeningKind.Supply)
            {
                if (targetId <= 0 || amountCents != 0)
                    throw new InvalidDataException("Asset opening entries must target a positive id and carry a zero amount.");
            }
            else
            {
                throw new InvalidDataException("Unknown opening entry kind.");
            }

            Id = id;
            Kind = kind;
            TargetId = targetId;
            AmountCents = amountCents;
        }
    }

    /// <summary>Career start data. Cash and assets exist only as opening entries.</summary>
    public sealed class CareerScenario
    {
        public const int CurrentSchemaVersion = 1;
        public const string CareerProfile = "career";
        public const int MaximumParcels = 64;
        public const int MaximumSupply = 32;
        public const int MaximumOpeningEntries = MaximumParcels + MaximumSupply + 1;
        public const int MaximumDocumentBytes = 256 * 1024;

        public int SchemaVersion { get; }
        public string Difficulty { get; }
        public DateTime Epoch { get; }
        public Lease Lease { get; }
        public StandardTariff Tariffs { get; }
        public IReadOnlyList<ScenarioParcel> Parcels { get; }
        public IReadOnlyList<ScenarioSupply> Supply { get; }
        public IReadOnlyList<OpeningEntry> OpeningEntries { get; }

        public CareerScenario(int schemaVersion, string difficulty, DateTime epoch, Lease lease, StandardTariff tariffs,
            IEnumerable<ScenarioParcel> parcels, IEnumerable<ScenarioSupply> supply, IEnumerable<OpeningEntry> openingEntries)
        {
            if (schemaVersion != CurrentSchemaVersion)
                throw new InvalidDataException($"Unsupported career scenario schema version {schemaVersion}.");
            if (lease == null)
                throw new ArgumentNullException(nameof(lease));
            if (tariffs == null)
                throw new ArgumentNullException(nameof(tariffs));
            if (parcels == null)
                throw new ArgumentNullException(nameof(parcels));
            if (supply == null)
                throw new ArgumentNullException(nameof(supply));
            if (openingEntries == null)
                throw new ArgumentNullException(nameof(openingEntries));
            if (!string.Equals(difficulty, CareerProfile, StringComparison.Ordinal))
                throw new InvalidDataException("Career scenario accepts only the 'career' profile.");

            try
            {
                _ = new SimClock(epoch);
            }
            catch (ArgumentException error)
            {
                throw new InvalidDataException("Scenario epoch must be a calendar minute without a time zone.", error);
            }

            var parcelCopy = new List<ScenarioParcel>();
            var parcelIds = new HashSet<long>();
            long previousParcel = 0;
            foreach (ScenarioParcel parcel in parcels)
            {
                if (parcel == null)
                    throw new InvalidDataException("A career scenario cannot contain an empty parcel.");
                if (parcelCopy.Count == MaximumParcels)
                    throw new InvalidDataException("Career scenario exceeds the parcel limit.");
                if (parcel.Id <= previousParcel)
                    throw new InvalidDataException("Parcel ids must be strictly increasing.");

                parcelCopy.Add(parcel);
                parcelIds.Add(parcel.Id);
                previousParcel = parcel.Id;
            }

            var supplyCopy = new List<ScenarioSupply>();
            var supplyIds = new HashSet<long>();
            long previousSupply = 0;
            foreach (ScenarioSupply item in supply)
            {
                if (item == null)
                    throw new InvalidDataException("A career scenario cannot contain an empty supply item.");
                if (supplyCopy.Count == MaximumSupply)
                    throw new InvalidDataException("Career scenario exceeds the supply limit.");
                if (item.Id <= previousSupply)
                    throw new InvalidDataException("Supply ids must be strictly increasing.");
                if (parcelIds.Contains(item.Id))
                    throw new InvalidDataException($"Supply id {IdText(item.Id)} collides with a parcel id.");

                supplyCopy.Add(item);
                supplyIds.Add(item.Id);
                previousSupply = item.Id;
            }

            var entryCopy = new List<OpeningEntry>();
            long previousEntry = 0;
            foreach (OpeningEntry entry in openingEntries)
            {
                if (entry == null)
                    throw new InvalidDataException("A career scenario cannot contain an empty opening entry.");
                if (entryCopy.Count == MaximumOpeningEntries)
                    throw new InvalidDataException("Career scenario exceeds the opening entry limit.");
                if (entry.Id <= previousEntry)
                    throw new InvalidDataException("Opening entry ids must be strictly increasing.");

                entryCopy.Add(entry);
                previousEntry = entry.Id;
            }

            int banks = 0;
            var remainingParcels = new HashSet<long>(parcelIds);
            var remainingSupply = new HashSet<long>(supplyIds);
            foreach (OpeningEntry entry in entryCopy)
            {
                if (entry.Kind == OpeningKind.Bank)
                {
                    banks++;
                    continue;
                }

                if (entry.Kind == OpeningKind.Parcel)
                    Claim(entry, parcelIds, remainingParcels, "Parcel");
                else
                    Claim(entry, supplyIds, remainingSupply, "Supply");
            }

            if (banks != 1)
                throw new InvalidDataException("Opening entries must contain exactly one bank entry.");
            foreach (long id in remainingParcels)
                throw new InvalidDataException($"Parcel {IdText(id)} has no matching opening entry.");
            foreach (long id in remainingSupply)
                throw new InvalidDataException($"Supply {IdText(id)} has no matching opening entry.");

            SchemaVersion = schemaVersion;
            Difficulty = difficulty;
            Epoch = epoch;
            Lease = lease;
            Tariffs = tariffs;
            Parcels = Array.AsReadOnly(parcelCopy.ToArray());
            Supply = Array.AsReadOnly(supplyCopy.ToArray());
            OpeningEntries = Array.AsReadOnly(entryCopy.ToArray());
        }

        public OpenedCareer Open(ulong seed, ContentCatalog catalog)
        {
            if (catalog == null)
                throw new ArgumentNullException(nameof(catalog));

            foreach (ScenarioParcel parcel in Parcels)
                RequireDefined(catalog, parcel.DefinitionId);
            foreach (ScenarioSupply item in Supply)
                RequireDefined(catalog, item.DefinitionId);

            long bankCents = 0;
            foreach (OpeningEntry entry in OpeningEntries)
            {
                if (entry.Kind != OpeningKind.Bank)
                    continue;
                bankCents = entry.AmountCents;
                break;
            }

            return new OpenedCareer(seed, this, catalog.Hash, bankCents, ComputeHash(seed, catalog.Hash));
        }

        private string ComputeHash(ulong seed, string catalogHash)
        {
            using var data = new MemoryStream();
            using var writer = new BinaryWriter(data);
            writer.Write("CampingEmpire.Scenario");
            writer.Write(seed);
            writer.Write(SchemaVersion);
            writer.Write(Difficulty);
            writer.Write(Epoch.Ticks);
            writer.Write(Lease.MunicipalityId);
            writer.Write(Lease.AreaSquareMeters);
            writer.Write(Lease.MonthlyRentCents);
            writer.Write(Tariffs.PitchNightCents);
            writer.Write(Tariffs.AdultCents);
            writer.Write(Tariffs.DogCents);
            writer.Write(Tariffs.PowerCentsPerKwh);
            writer.Write(Tariffs.WaterCentsPerCubicMeter);
            writer.Write(Tariffs.Season.Winter);
            writer.Write(Tariffs.Season.Spring);
            writer.Write(Tariffs.Season.Summer);
            writer.Write(Tariffs.Season.Autumn);
            writer.Write(Parcels.Count);
            foreach (ScenarioParcel parcel in Parcels)
            {
                writer.Write(parcel.Id);
                writer.Write(parcel.DefinitionId);
            }

            writer.Write(Supply.Count);
            foreach (ScenarioSupply item in Supply)
            {
                writer.Write(item.Id);
                writer.Write(item.DefinitionId);
            }

            writer.Write(OpeningEntries.Count);
            foreach (OpeningEntry entry in OpeningEntries)
            {
                writer.Write(entry.Id);
                writer.Write((int)entry.Kind);
                writer.Write(entry.TargetId);
                writer.Write(entry.AmountCents);
            }

            writer.Write(catalogHash);
            writer.Flush();
            data.Position = 0;
            using var sha256 = SHA256.Create();
            return BitConverter.ToString(sha256.ComputeHash(data)).Replace("-", string.Empty).ToLowerInvariant();
        }

        private static void Claim(OpeningEntry entry, HashSet<long> known, HashSet<long> remaining, string label)
        {
            string target = IdText(entry.TargetId);
            if (!known.Contains(entry.TargetId))
                throw new InvalidDataException($"Opening entry {IdText(entry.Id)} targets an unknown {label.ToLowerInvariant()}.");
            if (!remaining.Remove(entry.TargetId))
                throw new InvalidDataException($"{label} {target} is opened more than once.");
        }

        private static void RequireDefined(ContentCatalog catalog, string definitionId)
        {
            if (!catalog.TryGetDefinition(definitionId, out _))
                throw new InvalidDataException($"The active catalog is missing definition '{definitionId}'.");
        }

        private static string IdText(long id) => id.ToString(CultureInfo.InvariantCulture);
    }

    public sealed class OpenedCareer
    {
        public ulong Seed { get; }
        public CareerScenario Scenario { get; }
        public string CatalogHash { get; }
        public long BankCents { get; }
        public string Hash { get; }

        internal OpenedCareer(ulong seed, CareerScenario scenario, string catalogHash, long bankCents, string hash)
        {
            Seed = seed;
            Scenario = scenario;
            CatalogHash = catalogHash;
            BankCents = bankCents;
            Hash = hash;
        }
    }
}
