using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;

namespace CampingEmpire.Core
{
    public enum Season
    {
        Winter = 1,
        Spring = 2,
        Summer = 3,
        Autumn = 4
    }

    /// <summary>Four season starts. A date keeps the latest start that has already occurred, wrapping around the year.</summary>
    public sealed class SeasonCalendar
    {
        private readonly int spring;
        private readonly int summer;
        private readonly int autumn;
        private readonly int winter;

        public SeasonCalendar(int springMonth, int springDay, int summerMonth, int summerDay,
            int autumnMonth, int autumnDay, int winterMonth, int winterDay)
        {
            spring = Key(springMonth, springDay);
            summer = Key(summerMonth, summerDay);
            autumn = Key(autumnMonth, autumnDay);
            winter = Key(winterMonth, winterDay);
            if (spring == summer || spring == autumn || spring == winter || summer == autumn || summer == winter || autumn == winter)
                throw new InvalidDataException("Season boundaries must be distinct calendar days.");
        }

        public static SeasonCalendar Meteorological => new SeasonCalendar(3, 1, 6, 1, 9, 1, 12, 1);

        public Season SeasonOf(DateTime day)
        {
            int key = day.Month * 32 + day.Day;
            int bestKey = -1;
            Season best = Season.Winter;
            Consider(key, spring, Season.Spring, ref bestKey, ref best);
            Consider(key, summer, Season.Summer, ref bestKey, ref best);
            Consider(key, autumn, Season.Autumn, ref bestKey, ref best);
            Consider(key, winter, Season.Winter, ref bestKey, ref best);
            if (bestKey >= 0)
                return best;

            int wrapKey = spring;
            Season wrap = Season.Spring;
            PreferLater(summer, Season.Summer, ref wrapKey, ref wrap);
            PreferLater(autumn, Season.Autumn, ref wrapKey, ref wrap);
            PreferLater(winter, Season.Winter, ref wrapKey, ref wrap);
            return wrap;
        }

        private static void Consider(int day, int start, Season season, ref int bestKey, ref Season best)
        {
            if (start <= day && start > bestKey)
            {
                bestKey = start;
                best = season;
            }
        }

        private static void PreferLater(int start, Season season, ref int wrapKey, ref Season wrap)
        {
            if (start > wrapKey)
            {
                wrapKey = start;
                wrap = season;
            }
        }

        private static int Key(int month, int day)
        {
            if (month < 1 || month > 12 || day < 1 || day > DateTime.DaysInMonth(1, month))
                throw new InvalidDataException("Season boundaries must be real calendar days.");
            return month * 32 + day;
        }
    }

    public sealed class ChannelRule
    {
        public string Id { get; }
        public int CommissionBasisPoints { get; }

        public ChannelRule(string id, int commissionBasisPoints)
        {
            if (!ModIdentity.IsValidId(id))
                throw new InvalidDataException("Quote channel ids must use lowercase letters, digits, '.', '_' or '-'.");
            if (commissionBasisPoints < 0 || commissionBasisPoints > 10_000)
                throw new InvalidDataException("Basis points must be between 0 and 10000.");

            Id = id;
            CommissionBasisPoints = commissionBasisPoints;
        }
    }

    public sealed class DiscountRule
    {
        public string Id { get; }
        public int Priority { get; }
        public bool Stackable { get; }
        public int BasisPoints { get; }
        public DateTime ValidFrom { get; }
        public DateTime ValidUntil { get; }

        public DiscountRule(string id, int priority, bool stackable, int basisPoints, DateTime validFrom, DateTime validUntil)
        {
            if (!ModIdentity.IsValidId(id))
                throw new InvalidDataException("Quote discount ids must use lowercase letters, digits, '.', '_' or '-'.");
            if (basisPoints < 0 || basisPoints > 10_000)
                throw new InvalidDataException("Basis points must be between 0 and 10000.");
            QuoteDates.Require(validFrom);
            QuoteDates.Require(validUntil);
            if (validUntil <= validFrom)
                throw new InvalidDataException("Discount window must cover at least one date.");

            Id = id;
            Priority = priority;
            Stackable = stackable;
            BasisPoints = basisPoints;
            ValidFrom = validFrom;
            ValidUntil = validUntil;
        }
    }

    public sealed class CancellationRule
    {
        public int MinDaysBeforeArrival { get; }
        public int FeeBasisPoints { get; }

        public CancellationRule(int minDaysBeforeArrival, int feeBasisPoints)
        {
            if (minDaysBeforeArrival < 0)
                throw new InvalidDataException("Cancellation days cannot be negative.");
            if (feeBasisPoints < 0 || feeBasisPoints > 10_000)
                throw new InvalidDataException("Basis points must be between 0 and 10000.");

            MinDaysBeforeArrival = minDaysBeforeArrival;
            FeeBasisPoints = feeBasisPoints;
        }
    }

    public sealed class StayRequest
    {
        public DateTime Arrival { get; }
        public DateTime Departure { get; }
        public int Adults { get; }
        public int Children { get; }
        public int Vehicles { get; }
        public int Dogs { get; }
        public long EnergyWattHours { get; }
        public long WaterLiters { get; }
        public string ChannelId { get; }
        public IReadOnlyList<string> DiscountIds { get; }

        public StayRequest(DateTime arrival, DateTime departure, int adults, int children, int vehicles, int dogs,
            long energyWattHours, long waterLiters, string channelId, IEnumerable<string> discountIds)
        {
            QuoteDates.Require(arrival);
            QuoteDates.Require(departure);
            if (adults < 0 || children < 0 || vehicles < 0 || dogs < 0)
                throw new InvalidDataException("Quote party counts cannot be negative.");
            if (adults > QuoteSchedule.MaximumParty || children > QuoteSchedule.MaximumParty
                || vehicles > QuoteSchedule.MaximumParty || dogs > QuoteSchedule.MaximumParty)
                throw new InvalidDataException("Quote party size exceeds the limit.");
            if (energyWattHours < 0 || waterLiters < 0)
                throw new InvalidDataException("Quote meter readings cannot be negative.");
            if (!ModIdentity.IsValidId(channelId))
                throw new InvalidDataException("Quote channel ids must use lowercase letters, digits, '.', '_' or '-'.");
            if (discountIds == null)
                throw new ArgumentNullException(nameof(discountIds));

            var copy = new List<string>();
            var seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (string id in discountIds)
            {
                if (!ModIdentity.IsValidId(id))
                    throw new InvalidDataException("Quote discount ids must use lowercase letters, digits, '.', '_' or '-'.");
                if (!seen.Add(id))
                    throw new InvalidDataException("Quote discount ids must be unique.");
                if (copy.Count == QuoteSchedule.MaximumRequestedDiscounts)
                    throw new InvalidDataException("Quote exceeds the discount limit.");
                copy.Add(id);
            }

            Arrival = arrival;
            Departure = departure;
            Adults = adults;
            Children = children;
            Vehicles = vehicles;
            Dogs = dogs;
            EnergyWattHours = energyWattHours;
            WaterLiters = waterLiters;
            ChannelId = channelId;
            DiscountIds = Array.AsReadOnly(copy.ToArray());
        }
    }

    public readonly struct QuoteNight
    {
        public DateTime Date { get; }
        public Season Season { get; }
        public long PitchCents { get; }
        public long SupplementCents { get; }
        public long DiscountCents { get; }

        public QuoteNight(DateTime date, Season season, long pitchCents, long supplementCents, long discountCents)
        {
            Date = date;
            Season = season;
            PitchCents = pitchCents;
            SupplementCents = supplementCents;
            DiscountCents = discountCents;
        }
    }

    /// <summary>Frozen stay price. Later tariff edits do not change these cents.</summary>
    public sealed class ConfirmedQuote
    {
        private readonly CancellationRule[] cancellations;

        public DateTime Arrival { get; }
        public DateTime Departure { get; }
        public string ChannelId { get; }
        public IReadOnlyList<QuoteNight> Nights { get; }
        public long BaseLodgingCents { get; }
        public long DiscountCents { get; }
        public long LodgingCents { get; }
        public long PowerCents { get; }
        public long WaterCents { get; }
        public long TaxCents { get; }
        public long TouristTaxCents { get; }
        public long CommissionCents { get; }
        public long GuestCents { get; }
        public string Hash { get; }

        internal ConfirmedQuote(DateTime arrival, DateTime departure, string channelId, QuoteNight[] nights,
            long baseLodging, long discount, long power, long water, long tax, long tourist, long commission,
            CancellationRule[] cancellations, string hash)
        {
            Arrival = arrival;
            Departure = departure;
            ChannelId = channelId;
            Nights = Array.AsReadOnly(nights);
            BaseLodgingCents = baseLodging;
            DiscountCents = discount;
            LodgingCents = baseLodging - discount;
            PowerCents = power;
            WaterCents = water;
            TaxCents = tax;
            TouristTaxCents = tourist;
            CommissionCents = commission;
            GuestCents = baseLodging - discount + power + water + tax + tourist;
            this.cancellations = cancellations;
            Hash = hash;
        }

        public long CancellationFee(int daysBeforeArrival)
        {
            if (daysBeforeArrival < 0)
                throw new InvalidDataException("Cancellation days cannot be negative.");

            CancellationRule chosen = cancellations[0];
            for (int i = 1; i < cancellations.Length; i++)
            {
                CancellationRule candidate = cancellations[i];
                if (candidate.MinDaysBeforeArrival <= daysBeforeArrival && candidate.MinDaysBeforeArrival > chosen.MinDaysBeforeArrival)
                    chosen = candidate;
            }

            if (chosen.MinDaysBeforeArrival > daysBeforeArrival)
                throw new InvalidDataException("Cancellation rules must include a no-show rule.");

            return MoneyMath.ScaleBasisPoints(LodgingCents, chosen.FeeBasisPoints);
        }
    }

    /// <summary>Tariff arithmetic for one stay. Confirmation copies the cents out of this schedule.</summary>
    public sealed class QuoteSchedule
    {
        public const int MaximumNights = 366;
        public const int MaximumParty = 64;
        public const int MaximumChannels = 8;
        public const int MaximumDiscounts = 32;
        public const int MaximumRequestedDiscounts = 8;
        public const int MaximumCancellationRules = 8;
        public const int MaximumSeasonFactor = 1_000_000;

        private readonly long pitchCents;
        private readonly long adultCents;
        private readonly long childCents;
        private readonly long vehicleCents;
        private readonly long dogCents;
        private readonly long powerCentsPerKwh;
        private readonly long waterCentsPerCubicMeter;
        private readonly SeasonBasisPoints season;
        private readonly SeasonCalendar calendar;
        private readonly int taxBasisPoints;
        private readonly long touristTaxCentsPerAdultNight;
        private readonly long discountCapCents;
        private readonly Dictionary<string, ChannelRule> channels;
        private readonly Dictionary<string, DiscountRule> discounts;
        private readonly CancellationRule[] cancellations;

        public QuoteSchedule(long pitchCents, long adultCents, long childCents, long vehicleCents, long dogCents,
            long powerCentsPerKwh, long waterCentsPerCubicMeter, SeasonBasisPoints season, SeasonCalendar calendar,
            int taxBasisPoints, long touristTaxCentsPerAdultNight, long discountCapCents,
            IEnumerable<ChannelRule> channels, IEnumerable<DiscountRule> discounts, IEnumerable<CancellationRule> cancellations)
        {
            if (pitchCents < 0 || adultCents < 0 || childCents < 0 || vehicleCents < 0 || dogCents < 0
                || powerCentsPerKwh < 0 || waterCentsPerCubicMeter < 0 || touristTaxCentsPerAdultNight < 0 || discountCapCents < 0)
                throw new InvalidDataException("Quote rates cannot be negative.");
            if (taxBasisPoints < 0 || taxBasisPoints > 10_000)
                throw new InvalidDataException("Basis points must be between 0 and 10000.");
            if (season == null)
                throw new ArgumentNullException(nameof(season));
            if (calendar == null)
                throw new ArgumentNullException(nameof(calendar));
            if (channels == null)
                throw new ArgumentNullException(nameof(channels));
            if (discounts == null)
                throw new ArgumentNullException(nameof(discounts));
            if (cancellations == null)
                throw new ArgumentNullException(nameof(cancellations));
            RequireFactor(season.Winter);
            RequireFactor(season.Spring);
            RequireFactor(season.Summer);
            RequireFactor(season.Autumn);

            var channelCopy = new Dictionary<string, ChannelRule>(StringComparer.Ordinal);
            foreach (ChannelRule channel in channels)
            {
                if (channel == null)
                    throw new InvalidDataException("A quote schedule cannot contain an empty channel.");
                if (channelCopy.Count == MaximumChannels)
                    throw new InvalidDataException("Quote exceeds the channel limit.");
                if (!channelCopy.TryAdd(channel.Id, channel))
                    throw new InvalidDataException("Quote channel ids must be unique.");
            }

            if (channelCopy.Count == 0)
                throw new InvalidDataException("Quote schedule needs a channel.");

            var discountCopy = new Dictionary<string, DiscountRule>(StringComparer.Ordinal);
            var priorities = new HashSet<int>();
            foreach (DiscountRule discount in discounts)
            {
                if (discount == null)
                    throw new InvalidDataException("A quote schedule cannot contain an empty discount.");
                if (discountCopy.Count == MaximumDiscounts)
                    throw new InvalidDataException("Quote exceeds the discount limit.");
                if (!discountCopy.TryAdd(discount.Id, discount))
                    throw new InvalidDataException("Quote discount ids must be unique.");
                if (!priorities.Add(discount.Priority))
                    throw new InvalidDataException("Discount priorities must be unique.");
            }

            var cancellationCopy = new List<CancellationRule>();
            var thresholds = new HashSet<int>();
            foreach (CancellationRule rule in cancellations)
            {
                if (rule == null)
                    throw new InvalidDataException("A quote schedule cannot contain an empty cancellation rule.");
                if (cancellationCopy.Count == MaximumCancellationRules)
                    throw new InvalidDataException("Quote exceeds the cancellation limit.");
                if (!thresholds.Add(rule.MinDaysBeforeArrival))
                    throw new InvalidDataException("Cancellation thresholds must be unique.");
                cancellationCopy.Add(rule);
            }

            if (!thresholds.Contains(0))
                throw new InvalidDataException("Cancellation rules must include a no-show rule.");

            cancellationCopy.Sort((left, right) => left.MinDaysBeforeArrival.CompareTo(right.MinDaysBeforeArrival));
            this.pitchCents = pitchCents;
            this.adultCents = adultCents;
            this.childCents = childCents;
            this.vehicleCents = vehicleCents;
            this.dogCents = dogCents;
            this.powerCentsPerKwh = powerCentsPerKwh;
            this.waterCentsPerCubicMeter = waterCentsPerCubicMeter;
            this.season = season;
            this.calendar = calendar;
            this.taxBasisPoints = taxBasisPoints;
            this.touristTaxCentsPerAdultNight = touristTaxCentsPerAdultNight;
            this.discountCapCents = discountCapCents;
            this.channels = channelCopy;
            this.discounts = discountCopy;
            this.cancellations = cancellationCopy.ToArray();
        }

        public ConfirmedQuote Confirm(StayRequest request)
        {
            if (request == null)
                throw new ArgumentNullException(nameof(request));
            if (!channels.TryGetValue(request.ChannelId, out ChannelRule channel))
                throw new InvalidDataException($"Unknown quote channel '{request.ChannelId}'.");

            foreach (string id in request.DiscountIds)
            {
                if (!discounts.ContainsKey(id))
                    throw new InvalidDataException($"Unknown quote discount '{id}'.");
            }

            long span = request.Departure.Ticks - request.Arrival.Ticks;
            if (span <= 0)
                throw new InvalidDataException("Quote stay must cover at least one night.");
            long nightCount = span / TimeSpan.TicksPerDay;
            if (nightCount > MaximumNights)
                throw new InvalidDataException("Quote exceeds the night limit.");
            int nightsToPrice = (int)nightCount;

            var nights = new QuoteNight[nightsToPrice];
            var matched = new HashSet<string>(StringComparer.Ordinal);
            long baseLodging = 0;
            long discount = 0;
            long capLeft = discountCapCents;
            try
            {
                for (int i = 0; i < nights.Length; i++)
                {
                    DateTime night = request.Arrival.AddDays(i);
                    Season which = calendar.SeasonOf(night);
                    long pitch = MoneyMath.ScaleTenThousandths(pitchCents, Factor(which));
                    long supplements = checked((long)request.Adults * adultCents + (long)request.Children * childCents
                        + (long)request.Vehicles * vehicleCents + (long)request.Dogs * dogCents);
                    long nightBase = checked(pitch + supplements);
                    long nightDiscount = DiscountForNight(night, nightBase, request.DiscountIds, matched);
                    if (nightDiscount > capLeft)
                        nightDiscount = capLeft;
                    capLeft = checked(capLeft - nightDiscount);
                    baseLodging = checked(baseLodging + nightBase);
                    discount = checked(discount + nightDiscount);
                    nights[i] = new QuoteNight(night, which, pitch, supplements, nightDiscount);
                }
            }
            catch (OverflowException error)
            {
                throw new InvalidDataException("Quote amount overflows.", error);
            }
            catch (ArgumentOutOfRangeException error)
            {
                throw new InvalidDataException("Quote date is outside the calendar.", error);
            }

            foreach (string id in request.DiscountIds)
            {
                if (!matched.Contains(id))
                    throw new InvalidDataException($"Discount '{id}' matches no night.");
            }

            long power = MoneyMath.ScalePerThousand(request.EnergyWattHours, powerCentsPerKwh);
            long water = MoneyMath.ScalePerThousand(request.WaterLiters, waterCentsPerCubicMeter);
            long lodging = checked(baseLodging - discount);
            long taxable;
            long tax;
            long tourist;
            long guest;
            long commission;
            try
            {
                taxable = checked(lodging + power + water);
                tax = MoneyMath.TaxCents(taxable, taxBasisPoints);
                tourist = checked((long)request.Adults * nightsToPrice * touristTaxCentsPerAdultNight);
                guest = checked(taxable + tax + tourist);
                commission = MoneyMath.ScaleBasisPoints(lodging, channel.CommissionBasisPoints);
            }
            catch (OverflowException error)
            {
                throw new InvalidDataException("Quote amount overflows.", error);
            }

            string hash = ComputeHash(request, nights, baseLodging, discount, power, water, tax, tourist, commission, guest);
            var rules = new CancellationRule[cancellations.Length];
            Array.Copy(cancellations, rules, cancellations.Length);
            return new ConfirmedQuote(request.Arrival, request.Departure, request.ChannelId, nights, baseLodging, discount,
                power, water, tax, tourist, commission, rules, hash);
        }

        private long DiscountForNight(DateTime night, long nightBase, IReadOnlyList<string> requested, HashSet<string> matched)
        {
            var eligible = new List<DiscountRule>();
            foreach (string id in requested)
            {
                DiscountRule rule = discounts[id];
                if (night < rule.ValidFrom || night >= rule.ValidUntil)
                    continue;
                eligible.Add(rule);
                matched.Add(id);
            }

            if (eligible.Count == 0 || nightBase == 0)
                return 0;

            eligible.Sort((left, right) => left.Priority.CompareTo(right.Priority));
            long discount = 0;
            if (!eligible[0].Stackable)
                return Clamped(nightBase, MoneyMath.ScaleBasisPoints(nightBase, eligible[0].BasisPoints));

            foreach (DiscountRule rule in eligible)
            {
                if (!rule.Stackable)
                    continue;
                discount = checked(discount + MoneyMath.ScaleBasisPoints(nightBase, rule.BasisPoints));
            }

            return Clamped(nightBase, discount);
        }

        private static long Clamped(long nightBase, long discount) => discount > nightBase ? nightBase : discount;

        private int Factor(Season which)
        {
            switch (which)
            {
                case Season.Winter:
                    return season.Winter;
                case Season.Spring:
                    return season.Spring;
                case Season.Summer:
                    return season.Summer;
                case Season.Autumn:
                    return season.Autumn;
                default:
                    throw new InvalidDataException("Unknown season.");
            }
        }

        private string ComputeHash(StayRequest request, QuoteNight[] nights, long baseLodging, long discount, long power,
            long water, long tax, long tourist, long commission, long guest)
        {
            var ids = new string[request.DiscountIds.Count];
            for (int i = 0; i < ids.Length; i++)
                ids[i] = request.DiscountIds[i];
            Array.Sort(ids, StringComparer.Ordinal);

            using var data = new MemoryStream();
            using var writer = new BinaryWriter(data);
            writer.Write("CampingEmpire.Quote");
            writer.Write(request.Arrival.Ticks);
            writer.Write(request.Departure.Ticks);
            writer.Write(request.Adults);
            writer.Write(request.Children);
            writer.Write(request.Vehicles);
            writer.Write(request.Dogs);
            writer.Write(request.EnergyWattHours);
            writer.Write(request.WaterLiters);
            writer.Write(request.ChannelId);
            writer.Write(ids.Length);
            foreach (string id in ids)
                writer.Write(id);
            writer.Write(nights.Length);
            foreach (QuoteNight night in nights)
            {
                writer.Write(night.Date.Ticks);
                writer.Write((int)night.Season);
                writer.Write(night.PitchCents);
                writer.Write(night.SupplementCents);
                writer.Write(night.DiscountCents);
            }

            writer.Write(baseLodging);
            writer.Write(discount);
            writer.Write(power);
            writer.Write(water);
            writer.Write(tax);
            writer.Write(tourist);
            writer.Write(commission);
            writer.Write(guest);
            writer.Write(cancellations.Length);
            foreach (CancellationRule rule in cancellations)
            {
                writer.Write(rule.MinDaysBeforeArrival);
                writer.Write(rule.FeeBasisPoints);
            }

            writer.Flush();
            data.Position = 0;
            using var sha256 = SHA256.Create();
            return BitConverter.ToString(sha256.ComputeHash(data)).Replace("-", string.Empty).ToLowerInvariant();
        }

        private static void RequireFactor(int factor)
        {
            if (factor < 0 || factor > MaximumSeasonFactor)
                throw new InvalidDataException("Season factors must be between 0 and 1000000 ten-thousandths.");
        }
    }

    internal static class QuoteDates
    {
        public static void Require(DateTime value)
        {
            if (value.Kind != DateTimeKind.Unspecified || value.TimeOfDay != TimeSpan.Zero)
                throw new InvalidDataException("Quote dates must be calendar dates without a time zone.");
        }
    }
}
