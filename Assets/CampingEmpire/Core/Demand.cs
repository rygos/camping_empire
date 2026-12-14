using System;
using System.Collections.Generic;
using System.IO;
using System.Numerics;
using System.Security.Cryptography;

namespace CampingEmpire.Core
{
    public enum DemandOutcome
    {
        Outside = 1,
        OwnPark = 2,
        Competitor = 3
    }

    /// <summary>Integer demand multipliers in ten-thousandths. 10_000 leaves a term unchanged.</summary>
    public sealed class DemandFactors
    {
        public static DemandFactors Neutral { get; } = new DemandFactors(10_000, 10_000, 10_000, 10_000, 10_000, 10_000);

        public int SeasonTenThousandths { get; }
        public int WeatherTenThousandths { get; }
        public int EventTenThousandths { get; }
        public int MarketingTenThousandths { get; }
        public int ReputationTenThousandths { get; }
        public int LocationTenThousandths { get; }

        public DemandFactors(int season, int weather, int eventFactor, int marketing, int reputation, int location)
        {
            SeasonTenThousandths = Factor(season);
            WeatherTenThousandths = Factor(weather);
            EventTenThousandths = Factor(eventFactor);
            MarketingTenThousandths = Factor(marketing);
            ReputationTenThousandths = Factor(reputation);
            LocationTenThousandths = Factor(location);
        }

        private static int Factor(int value)
        {
            if (value < 0 || value > 1_000_000)
                throw new InvalidDataException("Scale factor must be between 0 and 1000000 ten-thousandths.");
            return value;
        }
    }

    /// <summary>One demand segment. Candidate counts come from this base, never from the pitch inventory.</summary>
    public sealed class DemandSegment
    {
        public const int MaximumParty = 64;

        public string Id { get; }
        public int BaseCandidates { get; }
        public int PriceSensitivity { get; }
        public int QualityWeight { get; }
        public long BudgetCents { get; }
        public long BudgetSpanCents { get; }
        public int PartySize { get; }
        public int MinimumPitchSize { get; }
        public bool RequiresDogPitch { get; }
        public bool RequiresAccessiblePitch { get; }

        public DemandSegment(string id, int baseCandidates, int priceSensitivity, int qualityWeight,
            long budgetCents, long budgetSpanCents, int partySize, int minimumPitchSize,
            bool requiresDogPitch, bool requiresAccessiblePitch)
        {
            if (!ModIdentity.IsValidId(id))
                throw new InvalidDataException("Demand ids must use lowercase letters, digits, '.', '_' or '-'.");
            if (baseCandidates < 0 || priceSensitivity < 0 || qualityWeight < 0 || budgetCents < 0
                || budgetSpanCents < 0 || minimumPitchSize < 0)
                throw new InvalidDataException("Demand values cannot be negative.");
            if (partySize < 1 || partySize > MaximumParty)
                throw new InvalidDataException("Demand party size exceeds the limit.");
            if (priceSensitivity > 1_000_000 || qualityWeight > 1_000_000 || minimumPitchSize > 1_000_000)
                throw new InvalidDataException("Demand weights exceed the limit.");
            if (budgetSpanCents > int.MaxValue)
                throw new InvalidDataException("Demand budget exceeds the limit.");
            long span = budgetSpanCents == 0 ? 0 : budgetSpanCents - 1;
            if (budgetCents > long.MaxValue - span)
                throw new InvalidDataException("Demand count overflows.");

            Id = id;
            BaseCandidates = baseCandidates;
            PriceSensitivity = priceSensitivity;
            QualityWeight = qualityWeight;
            BudgetCents = budgetCents;
            BudgetSpanCents = budgetSpanCents;
            PartySize = partySize;
            MinimumPitchSize = minimumPitchSize;
            RequiresDogPitch = requiresDogPitch;
            RequiresAccessiblePitch = requiresAccessiblePitch;
        }
    }

    /// <summary>One own-park or competitor alternative. Commission is not part of the guest price.</summary>
    public sealed class DemandOffer
    {
        public string Id { get; }
        public bool OwnPark { get; }
        public long GuestCents { get; }
        public long ReferenceCents { get; }
        public int Quality { get; }
        public int FeatureMatch { get; }
        public int DistancePenalty { get; }
        public int QueuePenalty { get; }
        public int PitchSize { get; }
        public int MaximumParty { get; }
        public bool AllowsDogs { get; }
        public bool Accessible { get; }
        public bool Available { get; }
        public string ChannelId { get; }
        public long CommissionCents { get; }

        public DemandOffer(string id, bool ownPark, long guestCents, long referenceCents, int quality, int featureMatch,
            int distancePenalty, int queuePenalty, int pitchSize, int maximumParty, bool allowsDogs, bool accessible,
            bool available, string channelId, int commissionBasisPoints)
            : this(id, ownPark, guestCents, referenceCents, quality, featureMatch, distancePenalty, queuePenalty,
                pitchSize, maximumParty, allowsDogs, accessible, available, channelId,
                MoneyMath.ScaleBasisPoints(guestCents, commissionBasisPoints))
        {
        }

        /// <summary>Copies the quote's guest total and its already calculated commission.</summary>
        public static DemandOffer FromQuote(string id, bool ownPark, ConfirmedQuote quote, long referenceCents,
            int quality, int featureMatch, int distancePenalty, int queuePenalty, int pitchSize, int maximumParty,
            bool allowsDogs, bool accessible, bool available)
        {
            if (quote == null)
                throw new ArgumentNullException(nameof(quote));
            if (quote.CommissionCents < 0)
                throw new InvalidDataException("Demand values cannot be negative.");

            return new DemandOffer(id, ownPark, quote.GuestCents, referenceCents, quality, featureMatch,
                distancePenalty, queuePenalty, pitchSize, maximumParty, allowsDogs, accessible, available,
                quote.ChannelId, quote.CommissionCents);
        }

        private DemandOffer(string id, bool ownPark, long guestCents, long referenceCents, int quality, int featureMatch,
            int distancePenalty, int queuePenalty, int pitchSize, int maximumParty, bool allowsDogs, bool accessible,
            bool available, string channelId, long commissionCents)
        {
            if (!ModIdentity.IsValidId(id) || !ModIdentity.IsValidId(channelId))
                throw new InvalidDataException("Demand ids must use lowercase letters, digits, '.', '_' or '-'.");
            if (guestCents <= 0 || referenceCents <= 0)
                throw new InvalidDataException("Demand prices must be positive.");
            if (quality < 0 || featureMatch < 0 || distancePenalty < 0 || queuePenalty < 0 || pitchSize < 0
                || commissionCents < 0)
                throw new InvalidDataException("Demand values cannot be negative.");
            if (quality > 1_000_000 || featureMatch > 1_000_000 || distancePenalty > 1_000_000
                || queuePenalty > 1_000_000 || pitchSize > 1_000_000)
                throw new InvalidDataException("Demand weights exceed the limit.");
            if (maximumParty < 1 || maximumParty > DemandSegment.MaximumParty)
                throw new InvalidDataException("Demand party size exceeds the limit.");

            Id = id;
            OwnPark = ownPark;
            GuestCents = guestCents;
            ReferenceCents = referenceCents;
            Quality = quality;
            FeatureMatch = featureMatch;
            DistancePenalty = distancePenalty;
            QueuePenalty = queuePenalty;
            PitchSize = pitchSize;
            MaximumParty = maximumParty;
            AllowsDogs = allowsDogs;
            Accessible = accessible;
            Available = available;
            ChannelId = channelId;
            CommissionCents = commissionCents;
        }
    }

    public sealed class DemandChoice
    {
        public string SegmentId { get; }
        public int Candidate { get; }
        public DemandOutcome Outcome { get; }
        public string OfferId { get; }
        public string ChannelId { get; }
        public long GuestCents { get; }
        public long CommissionCents { get; }
        public long BudgetCents { get; }
        public long Utility { get; }

        internal DemandChoice(string segmentId, int candidate, DemandOutcome outcome, string offerId, string channelId,
            long guestCents, long commissionCents, long budgetCents, long utility)
        {
            SegmentId = segmentId;
            Candidate = candidate;
            Outcome = outcome;
            OfferId = offerId;
            ChannelId = channelId;
            GuestCents = guestCents;
            CommissionCents = commissionCents;
            BudgetCents = budgetCents;
            Utility = utility;
        }
    }

    public sealed class DemandDay
    {
        public int CandidateCount { get; }
        public int OwnAcceptances { get; }
        public IReadOnlyList<DemandChoice> Choices { get; }
        public string Hash { get; }

        internal DemandDay(int candidateCount, int ownAcceptances, IReadOnlyList<DemandChoice> choices, string hash)
        {
            CandidateCount = candidateCount;
            OwnAcceptances = ownAcceptances;
            Choices = choices;
            Hash = hash;
        }
    }

    /// <summary>
    /// Seeded daily demand. Uses the existing GuestDemand stream and does not reserve pitches or post money.
    /// </summary>
    public static class DemandMarket
    {
        public const int MaximumSegments = 32;
        public const int MaximumOffers = 64;
        public const int MaximumCandidates = 4096;
        public const int MaximumWeight = 1_000_000;
        public const int UtilityHalvingGap = 256;
        private const long MicroLnScale = 1_000_000;
        private const long LnTwoMicros = 693147;

        public static long MicroLnRatio(long numerator, long denominator)
        {
            if (numerator <= 0)
                throw new ArgumentOutOfRangeException(nameof(numerator));
            if (denominator <= 0)
                throw new ArgumentOutOfRangeException(nameof(denominator));

            BigInteger left = numerator;
            BigInteger right = denominator;
            if (left > right * 64)
                left = right * 64;
            if (right > left * 64)
                right = left * 64;

            int inverse = 0;
            while (left < right)
            {
                left *= 2;
                inverse++;
            }

            int shifts = 0;
            while (left >= right * 2)
            {
                right *= 2;
                shifts++;
            }

            // ln(x) = 2 (z + z^3/3 + ...) with z = (x-1)/(x+1), x in [1, 2).
            BigInteger scale = BigInteger.Pow(10, 18);
            BigInteger z = (left - right) * scale / (left + right);
            BigInteger square = z * z / scale;
            BigInteger term = z;
            BigInteger sum = term;
            for (int power = 1; power <= 24; power++)
            {
                term = term * square / scale;
                if (term == BigInteger.Zero)
                    break;
                sum += term / (2 * power + 1);
            }

            BigInteger mantissa = (2 * sum * MicroLnScale + scale / 2) / scale;
            return (long)mantissa + (shifts - inverse) * LnTwoMicros;
        }

        public static long Utility(DemandSegment segment, DemandOffer offer)
        {
            if (segment == null)
                throw new ArgumentNullException(nameof(segment));
            if (offer == null)
                throw new ArgumentNullException(nameof(offer));

            long micro = MicroLnRatio(offer.GuestCents, offer.ReferenceCents);
            long price = DivideNearest(checked((long)segment.PriceSensitivity * micro), MicroLnScale);
            return checked((long)segment.QualityWeight * offer.Quality + offer.FeatureMatch - price
                - offer.DistancePenalty - offer.QueuePenalty);
        }

        public static DemandDay Resolve(ulong worldSeed, IEnumerable<DemandSegment> segments, IEnumerable<DemandOffer> offers,
            DemandFactors factors)
        {
            return Resolve(worldSeed, SimulationRandom.ForSubsystem(worldSeed, RandomStreamId.GuestDemand), segments, offers, factors);
        }

        /// <summary>
        /// Resolves one day on a caller-owned GuestDemand stream. A career keeps one stream so later days do not repeat.
        /// </summary>
        public static DemandDay Resolve(ulong worldSeed, SimulationRandom random, IEnumerable<DemandSegment> segments,
            IEnumerable<DemandOffer> offers, DemandFactors factors)
        {
            if (factors == null)
                throw new ArgumentNullException(nameof(factors));
            if (random == null)
                throw new ArgumentNullException(nameof(random));

            DemandSegment[] segmentList = Copy(segments, nameof(segments), MaximumSegments, "Demand exceeds the segment limit.");
            DemandOffer[] offerList = Copy(offers, nameof(offers), MaximumOffers, "Demand exceeds the offer limit.");
            RequireUnique(segmentList, offerList);

            var choices = new List<DemandChoice>();
            int candidates = 0;
            int own = 0;
            foreach (DemandSegment segment in segmentList)
            {
                int count = DrawCount(random, segment.BaseCandidates, factors);
                if (count > MaximumCandidates - candidates)
                    throw new InvalidDataException("Demand count overflows.");
                candidates += count;
                for (int candidate = 0; candidate < count; candidate++)
                {
                    DemandChoice choice = Choose(random, segment, candidate, offerList);
                    choices.Add(choice);
                    if (choice.Outcome == DemandOutcome.OwnPark)
                        own++;
                }
            }

            var frozen = choices.ToArray();
            return new DemandDay(candidates, own, Array.AsReadOnly(frozen), Fingerprint(worldSeed, factors, segmentList, offerList, frozen));
        }

        private static int DrawCount(SimulationRandom random, int baseCandidates, DemandFactors factors)
        {
            long micro;
            try
            {
                micro = checked(baseCandidates * 10_000L);
            }
            catch (OverflowException error)
            {
                throw new InvalidDataException("Demand count overflows.", error);
            }

            micro = MoneyMath.ScaleTenThousandths(micro, factors.SeasonTenThousandths);
            micro = MoneyMath.ScaleTenThousandths(micro, factors.WeatherTenThousandths);
            micro = MoneyMath.ScaleTenThousandths(micro, factors.EventTenThousandths);
            micro = MoneyMath.ScaleTenThousandths(micro, factors.MarketingTenThousandths);
            micro = MoneyMath.ScaleTenThousandths(micro, factors.ReputationTenThousandths);
            micro = MoneyMath.ScaleTenThousandths(micro, factors.LocationTenThousandths);
            if (micro < 0)
                throw new InvalidDataException("Demand count overflows.");

            long whole = micro / 10_000L;
            int fraction = (int)(micro % 10_000L);
            if (whole > MaximumCandidates)
                throw new InvalidDataException("Demand count overflows.");

            int count = (int)whole;
            if (fraction > 0 && random.NextInt(10_000) < fraction)
            {
                if (count == MaximumCandidates)
                    throw new InvalidDataException("Demand count overflows.");
                count++;
            }

            return count;
        }

        private static DemandChoice Choose(SimulationRandom random, DemandSegment segment, int candidate, DemandOffer[] offers)
        {
            long budget = segment.BudgetCents;
            if (segment.BudgetSpanCents > 0)
                budget += random.NextInt((int)segment.BudgetSpanCents);

            var usable = new List<DemandOffer>();
            var utilities = new List<long>();
            long best = 0;
            foreach (DemandOffer offer in offers)
            {
                if (!Compatible(segment, offer, budget))
                    continue;
                long utility = Utility(segment, offer);
                usable.Add(offer);
                utilities.Add(utility);
                if (utility > best)
                    best = utility;
            }

            var weights = new int[usable.Count + 1];
            int total = 0;
            for (int i = 0; i < usable.Count; i++)
            {
                weights[i] = Weight(utilities[i], best);
                total = checked(total + weights[i]);
            }

            weights[usable.Count] = Weight(0, best);
            total = checked(total + weights[usable.Count]);
            int draw = random.NextInt(total);
            int cursor = 0;
            for (int i = 0; i < weights.Length; i++)
            {
                cursor += weights[i];
                if (draw >= cursor)
                    continue;
                if (i == usable.Count)
                    break;

                DemandOffer selected = usable[i];
                return new DemandChoice(segment.Id, candidate,
                    selected.OwnPark ? DemandOutcome.OwnPark : DemandOutcome.Competitor,
                    selected.Id, selected.ChannelId, selected.GuestCents, selected.CommissionCents, budget, utilities[i]);
            }

            return new DemandChoice(segment.Id, candidate, DemandOutcome.Outside, null, string.Empty, 0, 0, budget, 0);
        }

        private static bool Compatible(DemandSegment segment, DemandOffer offer, long budget)
        {
            if (!offer.Available || offer.PitchSize < segment.MinimumPitchSize || segment.PartySize > offer.MaximumParty)
                return false;
            if (segment.RequiresDogPitch && !offer.AllowsDogs)
                return false;
            if (segment.RequiresAccessiblePitch && !offer.Accessible)
                return false;
            return offer.GuestCents <= budget;
        }

        private static int Weight(long utility, long best)
        {
            long gap = best - utility;
            if (gap <= 0)
                return MaximumWeight;

            long steps = gap / UtilityHalvingGap;
            if (steps >= 20)
                return 1;
            return MaximumWeight >> (int)steps;
        }

        private static long DivideNearest(long numerator, long denominator)
        {
            try
            {
                if (numerator >= 0)
                    return checked(numerator + denominator / 2) / denominator;
                return -checked(-numerator + denominator / 2) / denominator;
            }
            catch (OverflowException error)
            {
                throw new InvalidDataException("Demand count overflows.", error);
            }
        }

        private static void RequireUnique(DemandSegment[] segments, DemandOffer[] offers)
        {
            var seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (DemandSegment segment in segments)
            {
                if (!seen.Add(segment.Id))
                    throw new InvalidDataException("Demand ids must be unique.");
            }

            seen.Clear();
            foreach (DemandOffer offer in offers)
            {
                if (!seen.Add(offer.Id))
                    throw new InvalidDataException("Demand ids must be unique.");
            }
        }

        private static T[] Copy<T>(IEnumerable<T> values, string name, int maximum, string limitMessage) where T : class
        {
            if (values == null)
                throw new ArgumentNullException(name);

            var copy = new List<T>();
            foreach (T value in values)
            {
                if (value == null)
                    throw new ArgumentNullException(name);
                if (copy.Count == maximum)
                    throw new InvalidDataException(limitMessage);
                copy.Add(value);
            }

            return copy.ToArray();
        }

        private static string Fingerprint(ulong worldSeed, DemandFactors factors, DemandSegment[] segments,
            DemandOffer[] offers, DemandChoice[] choices)
        {
            using var data = new MemoryStream();
            using var writer = new BinaryWriter(data);
            writer.Write("CampingEmpire.Demand");
            writer.Write(worldSeed);
            writer.Write(factors.SeasonTenThousandths);
            writer.Write(factors.WeatherTenThousandths);
            writer.Write(factors.EventTenThousandths);
            writer.Write(factors.MarketingTenThousandths);
            writer.Write(factors.ReputationTenThousandths);
            writer.Write(factors.LocationTenThousandths);
            writer.Write(segments.Length);
            foreach (DemandSegment segment in segments)
            {
                writer.Write(segment.Id);
                writer.Write(segment.BaseCandidates);
                writer.Write(segment.PriceSensitivity);
                writer.Write(segment.QualityWeight);
                writer.Write(segment.BudgetCents);
                writer.Write(segment.BudgetSpanCents);
                writer.Write(segment.PartySize);
                writer.Write(segment.MinimumPitchSize);
                writer.Write(segment.RequiresDogPitch);
                writer.Write(segment.RequiresAccessiblePitch);
            }

            writer.Write(offers.Length);
            foreach (DemandOffer offer in offers)
            {
                writer.Write(offer.Id);
                writer.Write(offer.OwnPark);
                writer.Write(offer.GuestCents);
                writer.Write(offer.ReferenceCents);
                writer.Write(offer.Quality);
                writer.Write(offer.FeatureMatch);
                writer.Write(offer.DistancePenalty);
                writer.Write(offer.QueuePenalty);
                writer.Write(offer.PitchSize);
                writer.Write(offer.MaximumParty);
                writer.Write(offer.AllowsDogs);
                writer.Write(offer.Accessible);
                writer.Write(offer.Available);
                writer.Write(offer.ChannelId);
                writer.Write(offer.CommissionCents);
            }

            writer.Write(choices.Length);
            foreach (DemandChoice choice in choices)
            {
                writer.Write(choice.SegmentId);
                writer.Write(choice.Candidate);
                writer.Write((int)choice.Outcome);
                writer.Write(choice.OfferId ?? string.Empty);
                writer.Write(choice.ChannelId ?? string.Empty);
                writer.Write(choice.GuestCents);
                writer.Write(choice.CommissionCents);
                writer.Write(choice.BudgetCents);
                writer.Write(choice.Utility);
            }

            writer.Flush();
            data.Position = 0;
            using var sha256 = SHA256.Create();
            return BitConverter.ToString(sha256.ComputeHash(data)).Replace("-", string.Empty).ToLowerInvariant();
        }
    }
}
