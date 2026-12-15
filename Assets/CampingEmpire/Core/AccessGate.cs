using System;
using System.Collections.Generic;
using System.IO;

namespace CampingEmpire.Core
{
    public enum AccessHolder
    {
        Guest = 1,
        Visitor = 2
    }

    public sealed class AccessZone
    {
        public string Id { get; }
        public int OpensAt { get; }
        public int ClosesAt { get; }

        internal AccessZone(string id, int opensAt, int closesAt)
        {
            Id = id;
            OpensAt = opensAt;
            ClosesAt = closesAt;
        }
    }

    public sealed class AccessDetail
    {
        public string CardId { get; }
        public string HolderId { get; }
        public AccessHolder Holder { get; }
        public string ZoneId { get; }
        public int IssuedMinute { get; }
        public int ExpiresMinute { get; }
        public bool Revoked { get; }

        internal AccessDetail(string cardId, string holderId, AccessHolder holder, string zoneId, int issuedMinute,
            int expiresMinute, bool revoked)
        {
            CardId = cardId;
            HolderId = holderId;
            Holder = holder;
            ZoneId = zoneId;
            IssuedMinute = issuedMinute;
            ExpiresMinute = expiresMinute;
            Revoked = revoked;
        }
    }

    /// <summary>
    /// Zone cards for one sanitary block and one pool. The reception key stays the lodging key.
    /// The gate does not post, does not check a guest out, and does not draw a random number.
    /// </summary>
    public sealed class AccessGate
    {
        public const int MinutesPerDay = 1_440;
        public const int DayGuestMinutes = 180;

        private readonly GuestBook book;
        private readonly Dictionary<string, AccessZone> zones = new Dictionary<string, AccessZone>(StringComparer.Ordinal);
        private readonly Dictionary<string, Credential> cards = new Dictionary<string, Credential>(StringComparer.Ordinal);
        private readonly Dictionary<string, string> activeByHolder = new Dictionary<string, string>(StringComparer.Ordinal);

        private AccessGate(GuestBook book) => this.book = book;

        public static AccessGate Open(GuestBook book)
        {
            if (book == null)
                throw new ArgumentNullException(nameof(book));
            return new AccessGate(book);
        }

        public AccessZone AddZone(string id, int opensAt, int closesAt)
        {
            if (id == null)
                throw new ArgumentNullException(nameof(id));
            if (!ModIdentity.IsValidId(id))
                throw new InvalidDataException("Zone ids must use lowercase letters, digits, '.', '_' or '-'.");
            if (zones.ContainsKey(id))
                throw new InvalidDataException("Zone id is already used.");
            if (opensAt < 0 || closesAt > MinutesPerDay || opensAt >= closesAt)
                throw new InvalidDataException("Zone hours must fit one day.");

            var zone = new AccessZone(id, opensAt, closesAt);
            zones.Add(id, zone);
            return zone;
        }

        public AccessDetail IssueVisitor(string visitorId, string cardId, string zoneId, int minute)
        {
            if (visitorId == null)
                throw new ArgumentNullException(nameof(visitorId));
            if (!ModIdentity.IsValidId(visitorId))
                throw new InvalidDataException("Visitor ids must use lowercase letters, digits, '.', '_' or '-'.");
            RequireCardArguments(cardId, zoneId, minute);
            RequireFresh(visitorId, cardId);
            RequireZone(zoneId);
            return Store(visitorId, AccessHolder.Visitor, cardId, zoneId, minute, checked(minute + DayGuestMinutes));
        }

        public AccessDetail IssueGuest(string householdId, string cardId, string zoneId, int minute)
        {
            if (householdId == null)
                throw new ArgumentNullException(nameof(householdId));
            RequireCardArguments(cardId, zoneId, minute);
            GuestHousehold household = book.Require(householdId);
            if (minute < household.ArrivalMinute)
                throw new InvalidDataException("Guest has not arrived.");
            if (minute >= household.DepartureMinute)
                throw new InvalidDataException("Guest has departed.");
            RequireFresh(householdId, cardId);
            RequireZone(zoneId);
            return Store(householdId, AccessHolder.Guest, cardId, zoneId, minute, household.DepartureMinute);
        }

        public AccessDetail Admit(string cardId, string zoneId, int minute)
        {
            if (zoneId == null)
                throw new ArgumentNullException(nameof(zoneId));
            Credential credential = RequireCard(cardId);
            // Unknown and revoked stay ahead of the clock, the window, and the zone.
            if (credential.Revoked)
                throw new InvalidDataException("Card is revoked.");
            if (minute < 0)
                throw new InvalidDataException("Day minute cannot be negative.");
            if (minute < credential.IssuedMinute)
                throw new InvalidDataException("Card is not valid yet.");
            if (minute >= credential.ExpiresMinute)
                throw new InvalidDataException("Card has expired.");
            if (!ModIdentity.IsValidId(zoneId))
                throw new InvalidDataException("Zone ids must use lowercase letters, digits, '.', '_' or '-'.");
            if (zones.Count == 0)
                throw new InvalidDataException("Access gate needs a zone.");
            if (!zones.ContainsKey(zoneId))
                throw new InvalidDataException("Unknown zone.");
            if (!string.Equals(zoneId, credential.ZoneId, StringComparison.Ordinal))
                throw new InvalidDataException("Card does not open this zone.");

            AccessZone zone = zones[zoneId];
            int clock = minute % MinutesPerDay;
            if (clock < zone.OpensAt || clock >= zone.ClosesAt)
                throw new InvalidDataException("Zone is closed.");
            return Detail(credential);
        }

        public AccessDetail Checkout(string cardId, int minute)
        {
            Credential credential = RequireCard(cardId);
            if (credential.Revoked)
                throw new InvalidDataException("Card is already revoked.");
            if (minute < 0)
                throw new InvalidDataException("Day minute cannot be negative.");

            credential.Revoked = true;
            activeByHolder.Remove(credential.HolderId);
            return Detail(credential);
        }

        public AccessDetail Card(string cardId) => Detail(RequireCard(cardId));

        private AccessDetail Store(string holderId, AccessHolder holder, string cardId, string zoneId, int issuedMinute,
            int expiresMinute)
        {
            var credential = new Credential(cardId, holderId, holder, zoneId, issuedMinute, expiresMinute);
            cards.Add(cardId, credential);
            activeByHolder.Add(holderId, cardId);
            return Detail(credential);
        }

        private void RequireCardArguments(string cardId, string zoneId, int minute)
        {
            if (cardId == null)
                throw new ArgumentNullException(nameof(cardId));
            if (zoneId == null)
                throw new ArgumentNullException(nameof(zoneId));
            if (!ModIdentity.IsValidId(cardId))
                throw new InvalidDataException("Card ids must use lowercase letters, digits, '.', '_' or '-'.");
            if (!ModIdentity.IsValidId(zoneId))
                throw new InvalidDataException("Zone ids must use lowercase letters, digits, '.', '_' or '-'.");
            if (minute < 0)
                throw new InvalidDataException("Day minute cannot be negative.");
        }

        private void RequireFresh(string holderId, string cardId)
        {
            if (cards.ContainsKey(cardId))
                throw new InvalidDataException("Card id already exists.");
            if (activeByHolder.ContainsKey(holderId))
                throw new InvalidDataException("Holder already has a card.");
        }

        private AccessZone RequireZone(string zoneId)
        {
            if (zones.Count == 0)
                throw new InvalidDataException("Access gate needs a zone.");
            if (!zones.TryGetValue(zoneId, out AccessZone zone))
                throw new InvalidDataException("Unknown zone.");
            return zone;
        }

        private Credential RequireCard(string cardId)
        {
            if (cardId == null)
                throw new ArgumentNullException(nameof(cardId));
            if (!ModIdentity.IsValidId(cardId))
                throw new InvalidDataException("Card ids must use lowercase letters, digits, '.', '_' or '-'.");
            if (!cards.TryGetValue(cardId, out Credential credential))
                throw new InvalidDataException("Unknown card.");
            return credential;
        }

        private static AccessDetail Detail(Credential credential) =>
            new AccessDetail(credential.CardId, credential.HolderId, credential.Holder, credential.ZoneId,
                credential.IssuedMinute, credential.ExpiresMinute, credential.Revoked);

        private sealed class Credential
        {
            public string CardId { get; }
            public string HolderId { get; }
            public AccessHolder Holder { get; }
            public string ZoneId { get; }
            public int IssuedMinute { get; }
            public int ExpiresMinute { get; }
            public bool Revoked { get; set; }

            public Credential(string cardId, string holderId, AccessHolder holder, string zoneId, int issuedMinute,
                int expiresMinute)
            {
                CardId = cardId;
                HolderId = holderId;
                Holder = holder;
                ZoneId = zoneId;
                IssuedMinute = issuedMinute;
                ExpiresMinute = expiresMinute;
            }
        }
    }
}
