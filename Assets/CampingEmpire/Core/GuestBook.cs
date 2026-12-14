using System;
using System.Collections.Generic;
using System.IO;

namespace CampingEmpire.Core
{
    public enum GuestRole
    {
        Adult = 1,
        Child = 2
    }

    /// <summary>One drawn party. The purse is not the ledger, and the stay is not saved.</summary>
    public sealed class GuestProfile
    {
        public string Id { get; }
        public IReadOnlyList<GuestRole> Roles { get; }
        public long BudgetCents { get; }
        public bool Family { get; }
        public bool Quiet { get; }
        public int PartySize => Roles.Count;

        internal GuestProfile(string id, GuestRole[] roles, long budgetCents, bool family, bool quiet)
        {
            if (roles == null || roles.Length < 1 || roles.Length > 10 || budgetCents < 0)
                throw new InvalidDataException("Unknown guest profile.");

            var copy = new GuestRole[roles.Length];
            for (int i = 0; i < roles.Length; i++)
            {
                if (!Enum.IsDefined(typeof(GuestRole), roles[i]))
                    throw new InvalidDataException("Unknown guest profile.");
                copy[i] = roles[i];
            }

            Id = id;
            Roles = copy;
            BudgetCents = budgetCents;
            Family = family;
            Quiet = quiet;
        }
    }

    public sealed class GuestPerson
    {
        public string Id { get; }
        public GuestRole Role { get; }
        public bool Mobility { get; }

        internal GuestPerson(string id, GuestRole role, bool mobility)
        {
            Id = id;
            Role = role;
            Mobility = mobility;
        }
    }

    public sealed class GuestPitch
    {
        public string Id { get; }
        public int Capacity { get; }
        public long PriceCents { get; }
        public bool Family { get; }
        public bool Quiet { get; }
        public bool AllowsDogs { get; }
        public bool Accessible { get; }

        public GuestPitch(string id, int capacity, long priceCents, bool family, bool quiet, bool allowsDogs, bool accessible)
        {
            if (id == null)
                throw new ArgumentNullException(nameof(id));
            if (!ModIdentity.IsValidId(id))
                throw new InvalidDataException("Pitch ids must use lowercase letters, digits, '.', '_' or '-'.");
            if (capacity <= 0)
                throw new InvalidDataException("Pitch capacity must be positive.");
            if (priceCents < 0)
                throw new InvalidDataException("Pitch price cannot be negative.");

            Id = id;
            Capacity = capacity;
            PriceCents = priceCents;
            Family = family;
            Quiet = quiet;
            AllowsDogs = allowsDogs;
            Accessible = accessible;
        }
    }

    public sealed class GuestMemory
    {
        public string HouseholdId { get; }
        public string PitchId { get; }
        public long SpentCents { get; }
        public int DepartureMinute { get; }

        internal GuestMemory(string householdId, string pitchId, long spentCents, int departureMinute)
        {
            HouseholdId = householdId;
            PitchId = pitchId;
            SpentCents = spentCents;
            DepartureMinute = departureMinute;
        }
    }

    public sealed class GuestHousehold
    {
        private readonly GuestPerson[] people;

        public string Id { get; }
        public GuestProfile Profile { get; }
        public IReadOnlyList<GuestPerson> People => people;
        public bool Dog { get; }
        public long BudgetCents { get; }
        public long SpentCents { get; private set; }
        public long RemainingCents => checked(BudgetCents - SpentCents);
        public int ArrivalMinute { get; }
        public int DepartureMinute { get; }
        public bool OnSite { get; private set; }
        public bool CheckedOut { get; private set; }
        public string PitchId { get; private set; }

        public bool NeedsAccess
        {
            get
            {
                for (int i = 0; i < people.Length; i++)
                {
                    if (people[i].Mobility)
                        return true;
                }

                return false;
            }
        }

        internal GuestHousehold(string id, GuestProfile profile, GuestPerson[] people, bool dog, long budgetCents, int arrivalMinute, int departureMinute)
        {
            Id = id;
            Profile = profile;
            this.people = people;
            Dog = dog;
            BudgetCents = budgetCents;
            ArrivalMinute = arrivalMinute;
            DepartureMinute = departureMinute;
        }

        internal void Spend(string pitchId, long priceCents)
        {
            SpentCents = checked(SpentCents + priceCents);
            PitchId = pitchId;
        }

        internal void Arrive() => OnSite = true;

        internal void Depart()
        {
            OnSite = false;
            CheckedOut = true;
        }
    }

    /// <summary>
    /// Guest profiles, a household purse and one real stay. The draw uses a fresh GuestBehavior stream.
    /// </summary>
    public sealed class GuestBook
    {
        public const int MaximumHouseholds = 128;
        public const string FamilyProfileId = "profile.family";
        public const string NatureProfileId = "profile.nature";

        public static GuestProfile Family { get; } = new GuestProfile(
            FamilyProfileId,
            new[] { GuestRole.Adult, GuestRole.Adult, GuestRole.Child, GuestRole.Child },
            80_000,
            family: true,
            quiet: false);

        public static GuestProfile Nature { get; } = new GuestProfile(
            NatureProfileId,
            new[] { GuestRole.Adult, GuestRole.Adult },
            40_000,
            family: false,
            quiet: true);

        private static readonly Dictionary<string, GuestProfile> Profiles =
            new Dictionary<string, GuestProfile>(StringComparer.Ordinal)
            {
                [FamilyProfileId] = Family,
                [NatureProfileId] = Nature
            };

        private readonly SimulationRandom random;
        private readonly List<GuestHousehold> households = new List<GuestHousehold>();
        private readonly Dictionary<string, GuestHousehold> householdsById =
            new Dictionary<string, GuestHousehold>(StringComparer.Ordinal);
        private readonly HashSet<string> reservedIds = new HashSet<string>(StringComparer.Ordinal);
        private readonly List<GuestMemory> memories = new List<GuestMemory>();

        private GuestBook(SimulationRandom random) => this.random = random;

        public static GuestBook Open(ulong worldSeed) =>
            new GuestBook(SimulationRandom.ForSubsystem(worldSeed, RandomStreamId.GuestBehavior));

        public IReadOnlyList<GuestHousehold> Households => households.ToArray();

        public IReadOnlyList<GuestMemory> Memories => memories.ToArray();

        public GuestHousehold Draw(string id, string profileId, int arrivalMinute, int departureMinute)
        {
            if (id == null)
                throw new ArgumentNullException(nameof(id));
            if (profileId == null)
                throw new ArgumentNullException(nameof(profileId));
            if (!ModIdentity.IsValidId(id))
                throw new InvalidDataException("Guest ids must use lowercase letters, digits, '.', '_' or '-'.");
            if (!Profiles.TryGetValue(profileId, out GuestProfile profile))
                throw new InvalidDataException("Unknown guest profile.");

            int partySize = profile.PartySize;
            var personIds = new string[partySize];
            for (int i = 0; i < partySize; i++)
            {
                personIds[i] = PersonId(id, i);
                if (!ModIdentity.IsValidId(personIds[i]))
                    throw new InvalidDataException("Guest ids must use lowercase letters, digits, '.', '_' or '-'.");
            }

            if (arrivalMinute < 0)
                throw new InvalidDataException("Arrival minute cannot be negative.");
            if (departureMinute <= arrivalMinute)
                throw new InvalidDataException("Departure must follow arrival.");
            if (households.Count >= MaximumHouseholds)
                throw new InvalidDataException("Guest limit reached.");
            if (reservedIds.Contains(id))
                throw new InvalidDataException("Guest id is already used.");
            for (int i = 0; i < partySize; i++)
            {
                if (reservedIds.Contains(personIds[i]))
                    throw new InvalidDataException("Guest id is already used.");
            }

            // Both profiles consume two rolls so later households stay put. This does not advance a career stream.
            bool dog = random.NextInt(2) == 1;
            bool mobility = random.NextInt(4) == 0;
            var people = new GuestPerson[partySize];
            for (int i = 0; i < partySize; i++)
                people[i] = new GuestPerson(personIds[i], profile.Roles[i], i == 0 && mobility);

            var household = new GuestHousehold(id, profile, people, dog, profile.BudgetCents, arrivalMinute, departureMinute);
            households.Add(household);
            householdsById.Add(id, household);
            reservedIds.Add(id);
            for (int i = 0; i < partySize; i++)
                reservedIds.Add(personIds[i]);
            return household;
        }

        public GuestHousehold Require(string id)
        {
            if (id == null)
                throw new ArgumentNullException(nameof(id));
            if (!ModIdentity.IsValidId(id))
                throw new InvalidDataException("Guest ids must use lowercase letters, digits, '.', '_' or '-'.");
            if (!householdsById.TryGetValue(id, out GuestHousehold household))
                throw new InvalidDataException("Unknown guest.");
            return household;
        }

        public bool Matches(string id, GuestPitch pitch)
        {
            GuestHousehold household = Require(id);
            if (pitch == null)
                throw new ArgumentNullException(nameof(pitch));
            return StructureFits(household, pitch) && pitch.PriceCents <= household.RemainingCents;
        }

        public GuestPitch Select(string id, IReadOnlyList<GuestPitch> pitches)
        {
            GuestHousehold household = Require(id);
            if (pitches == null)
                throw new ArgumentNullException(nameof(pitches));

            for (int i = 0; i < pitches.Count; i++)
            {
                GuestPitch pitch = pitches[i];
                if (pitch == null)
                    throw new ArgumentNullException(nameof(pitches));
                if (StructureFits(household, pitch) && pitch.PriceCents <= household.RemainingCents)
                    return pitch;
            }

            throw new InvalidDataException("No pitch matches the party.");
        }

        public void CheckIn(string id, int minute)
        {
            GuestHousehold household = Require(id);
            if (household.CheckedOut)
                throw new InvalidDataException("Guest is already checked out.");
            if (household.OnSite)
                throw new InvalidDataException("Guest is already on site.");
            // Arrival is inclusive. The departure minute is already off site.
            if (minute < household.ArrivalMinute)
                throw new InvalidDataException("Guest has not arrived.");
            if (minute >= household.DepartureMinute)
                throw new InvalidDataException("Guest has departed.");
            household.Arrive();
        }

        public void Accept(string id, GuestPitch pitch)
        {
            GuestHousehold household = Require(id);
            if (pitch == null)
                throw new ArgumentNullException(nameof(pitch));
            if (household.CheckedOut)
                throw new InvalidDataException("Guest is already checked out.");
            if (!household.OnSite)
                throw new InvalidDataException("Guest is not on site.");
            if (household.PitchId != null)
                throw new InvalidDataException("Pitch is already accepted.");
            if (!StructureFits(household, pitch))
                throw new InvalidDataException("No pitch matches the party.");
            if (pitch.PriceCents > household.RemainingCents)
                throw new InvalidDataException("Stay cost exceeds the household budget.");
            household.Spend(pitch.Id, pitch.PriceCents);
        }

        public GuestMemory Checkout(string id, int minute)
        {
            GuestHousehold household = Require(id);
            if (household.CheckedOut)
                throw new InvalidDataException("Guest is already checked out.");
            if (!household.OnSite)
                throw new InvalidDataException("Guest is not on site.");
            if (minute < household.ArrivalMinute)
                throw new InvalidDataException("Guest has not arrived.");
            // Leaving on the departure minute is still the same stay.
            if (minute > household.DepartureMinute)
                throw new InvalidDataException("Guest has departed.");
            if (household.PitchId == null)
                throw new InvalidDataException("Guest has no pitch.");

            var memory = new GuestMemory(household.Id, household.PitchId, household.SpentCents, household.DepartureMinute);
            memories.Add(memory);
            household.Depart();
            return memory;
        }

        private static bool StructureFits(GuestHousehold household, GuestPitch pitch)
        {
            if (household.People.Count > pitch.Capacity)
                return false;
            if (household.Dog && !pitch.AllowsDogs)
                return false;
            if (household.NeedsAccess && !pitch.Accessible)
                return false;
            if (household.Profile.Family && !pitch.Family)
                return false;
            if (household.Profile.Quiet && !pitch.Quiet)
                return false;
            return true;
        }

        private static string PersonId(string householdId, int index) =>
            householdId + ".p" + (char)('0' + index);
    }
}
