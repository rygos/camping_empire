using System;
using System.IO;
using CampingEmpire.Core;
using NUnit.Framework;

namespace CampingEmpire.Tests
{
    public sealed class DemandTests
    {
        private static readonly DateTime AprilFirst = new DateTime(1, 4, 1);

        [Test]
        public void IntegerPriceTermFollowsTheNaturalLog()
        {
            Assert.That(DemandMarket.MicroLnRatio(1, 1), Is.Zero);
            Assert.That(DemandMarket.MicroLnRatio(2, 1), Is.EqualTo(693_147));
            Assert.That(DemandMarket.MicroLnRatio(1, 2), Is.EqualTo(-693_147));
            Assert.That(DemandMarket.MicroLnRatio(4, 1), Is.EqualTo(1_386_294));
            Assert.That(DemandMarket.MicroLnRatio(3, 1), Is.EqualTo(1_098_612));
            Assert.That(DemandMarket.MicroLnRatio(1, 3), Is.EqualTo(-1_098_612));
            Assert.That(DemandMarket.MicroLnRatio(64, 1), Is.EqualTo(6 * 693_147));
            Assert.That(DemandMarket.MicroLnRatio(65, 1), Is.EqualTo(DemandMarket.MicroLnRatio(64, 1)));

            DemandSegment segment = Segment(sensitivity: 1_000_000, weight: 3);
            DemandOffer level = Offer("own", true, 100, 100, quality: 10, feature: 4, distance: 5, queue: 6);
            DemandOffer doubled = Offer("own", true, 200, 100, quality: 0);
            Assert.That(DemandMarket.Utility(segment, level), Is.EqualTo(3 * 10 + 4 - 5 - 6));
            Assert.That(DemandMarket.Utility(segment, doubled), Is.EqualTo(-693_147));
            Assert.That(DemandMarket.Utility(segment, doubled), Is.LessThan(DemandMarket.Utility(segment, level)));
        }

        [Test]
        public void HigherPricesLowerAggregateDemand()
        {
            // Both stay prices fit the household budget. The drop is the price term, not the hard filter.
            const long reference = 12_300;
            const long expensive = 49_200;
            DemandSegment insensitive = Segment(sensitivity: 0, budget: 100_000);
            DemandDay eligible = DemandMarket.Resolve(0, new[] { insensitive },
                new[] { Offer("own", true, expensive, reference, quality: 20_000) }, DemandFactors.Neutral);
            Assert.That(expensive, Is.LessThanOrEqualTo(100_000));
            Assert.That(eligible.OwnAcceptances, Is.EqualTo(eligible.CandidateCount));

            int low = OwnAcceptances(reference, out int lowRival, out int lowCandidates);
            int high = OwnAcceptances(expensive, out int highRival, out int highCandidates);
            Assert.That(lowCandidates, Is.EqualTo(240));
            Assert.That(highCandidates, Is.EqualTo(240));
            Assert.That(low, Is.EqualTo(215));
            Assert.That(high, Is.EqualTo(10));
            Assert.That(high, Is.LessThan(low));
            Assert.That(high, Is.GreaterThan(0));
            Assert.That(highRival, Is.GreaterThan(high));
            Assert.That(lowRival, Is.LessThan(low));
        }

        [Test]
        public void GuestsNeverExceedTheirBudget()
        {
            DemandSegment segment = Segment(sensitivity: 0, budget: 40_000, weight: 1);
            DemandOffer costly = Offer("costly", true, 40_001, 40_000, quality: 100_000);
            DemandDay blocked = DemandMarket.Resolve(3, new[] { segment }, new[] { costly }, DemandFactors.Neutral);
            Assert.That(blocked.OwnAcceptances, Is.Zero);
            Assert.That(blocked.Choices, Has.Count.EqualTo(8));
            foreach (DemandChoice choice in blocked.Choices)
            {
                Assert.That(choice.Outcome, Is.EqualTo(DemandOutcome.Outside));
                Assert.That(choice.GuestCents, Is.Zero);
                Assert.That(choice.GuestCents, Is.LessThanOrEqualTo(choice.BudgetCents));
                Assert.That(choice.OfferId, Is.Null);
            }

            DemandOffer priced = Offer("priced", true, 40_000, 40_000, quality: 100_000);
            DemandDay open = DemandMarket.Resolve(3, new[] { segment }, new[] { costly, priced }, DemandFactors.Neutral);
            Assert.That(open.OwnAcceptances, Is.EqualTo(open.CandidateCount));
            foreach (DemandChoice choice in open.Choices)
            {
                Assert.That(choice.OfferId, Is.EqualTo("priced"));
                Assert.That(choice.GuestCents, Is.EqualTo(40_000));
                Assert.That(choice.GuestCents, Is.LessThanOrEqualTo(choice.BudgetCents));
            }

            DemandSegment ranged = Segment(baseCount: 8, sensitivity: 0, budget: 10_000, span: 5_000);
            DemandOffer ceiling = Offer("ceiling", true, 15_000, 10_000, quality: 100_000);
            DemandOffer room = Offer("room", true, 10_000, 10_000, quality: 1);
            long lowest = long.MaxValue;
            long highest = 0;
            for (ulong seed = 0; seed < 30; seed++)
            {
                DemandDay day = DemandMarket.Resolve(seed, new[] { ranged }, new[] { ceiling, room }, DemandFactors.Neutral);
                foreach (DemandChoice choice in day.Choices)
                {
                    Assert.That(choice.OfferId, Is.Not.EqualTo("ceiling"));
                    Assert.That(choice.GuestCents, Is.LessThanOrEqualTo(choice.BudgetCents));
                    Assert.That(choice.BudgetCents, Is.LessThan(15_000));
                    if (choice.BudgetCents < lowest)
                        lowest = choice.BudgetCents;
                    if (choice.BudgetCents > highest)
                        highest = choice.BudgetCents;
                }
            }

            Assert.That(lowest, Is.LessThan(highest));
        }

        [Test]
        public void IncompatiblePitchesAreExcluded()
        {
            DemandSegment segment = Segment(party: 3, minimum: 4, dog: true, access: true, budget: 100_000);
            DemandOffer small = Offer("small", true, 1_000, 1_000, quality: 100_000, pitch: 3);
            DemandOffer noDog = Offer("nodog", true, 1_000, 1_000, quality: 100_000, dogs: false);
            DemandOffer steps = Offer("steps", true, 1_000, 1_000, quality: 100_000, accessible: false);
            DemandOffer closed = Offer("closed", true, 1_000, 1_000, quality: 100_000, available: false);
            DemandOffer crowded = Offer("crowded", true, 1_000, 1_000, quality: 100_000, party: 2);
            DemandOffer fit = Offer("fit", true, 5_000, 5_000, quality: 100_000);
            DemandDay day = DemandMarket.Resolve(11, new[] { segment },
                new[] { small, noDog, steps, closed, crowded, fit }, DemandFactors.Neutral);

            Assert.That(day.OwnAcceptances, Is.EqualTo(day.CandidateCount));
            foreach (DemandChoice choice in day.Choices)
            {
                Assert.That(choice.OfferId, Is.EqualTo("fit"));
                Assert.That(choice.GuestCents, Is.EqualTo(5_000));
                Assert.That(choice.GuestCents, Is.LessThanOrEqualTo(choice.BudgetCents));
            }
        }

        [Test]
        public void CandidatesFollowSeasonAndLocationNotPitchCount()
        {
            DemandSegment segment = Segment();
            DemandOffer[] pitches = new DemandOffer[10];
            for (int i = 0; i < pitches.Length; i++)
                pitches[i] = Offer("pitch" + i.ToString("x"), true, 12_300, 12_300, quality: 1);

            DemandDay none = DemandMarket.Resolve(4, new[] { segment }, Array.Empty<DemandOffer>(), DemandFactors.Neutral);
            DemandDay many = DemandMarket.Resolve(4, new[] { segment }, pitches, DemandFactors.Neutral);
            Assert.That(none.CandidateCount, Is.EqualTo(8));
            Assert.That(many.CandidateCount, Is.EqualTo(none.CandidateCount));
            Assert.That(none.OwnAcceptances, Is.Zero);
            Assert.That(none.Choices[0].Outcome, Is.EqualTo(DemandOutcome.Outside));

            DemandFactors doubled = new DemandFactors(20_000, 20_000, 20_000, 20_000, 20_000, 20_000);
            DemandDay busy = DemandMarket.Resolve(4, new[] { segment }, Array.Empty<DemandOffer>(), doubled);
            Assert.That(busy.CandidateCount, Is.EqualTo(512));

            DemandFactors near = new DemandFactors(10_000, 10_000, 10_000, 10_000, 10_000, 5_000);
            Assert.That(DemandMarket.Resolve(4, new[] { segment }, pitches, near).CandidateCount, Is.EqualTo(4));

            DemandFactors closed = new DemandFactors(0, 10_000, 10_000, 10_000, 10_000, 10_000);
            Assert.That(DemandMarket.Resolve(4, new[] { segment }, pitches, closed).CandidateCount, Is.Zero);

            // Base 8 at season 0.65 leaves a 0.20 remainder. Seeds 0 and 1 are the first GuestDemand draws.
            DemandFactors spring = new DemandFactors(6_500, 10_000, 10_000, 10_000, 10_000, 10_000);
            Assert.That(DemandMarket.Resolve(0, new[] { segment }, pitches, spring).CandidateCount, Is.EqualTo(5));
            Assert.That(DemandMarket.Resolve(1, new[] { segment }, pitches, spring).CandidateCount, Is.EqualTo(6));

            DemandDay full = DemandMarket.Resolve(0, new[] { Segment(baseCount: 4096) }, Array.Empty<DemandOffer>(), DemandFactors.Neutral);
            Assert.That(full.CandidateCount, Is.EqualTo(4096));

            DemandSegment[] pair = { Segment(id: "family"), Segment(id: "quiet", baseCount: 0) };
            DemandDay first = DemandMarket.Resolve(1, pair, pitches, DemandFactors.Neutral);
            DemandDay replay = DemandMarket.Resolve(1, pair, pitches, DemandFactors.Neutral);
            DemandDay other = DemandMarket.Resolve(2, pair, pitches, DemandFactors.Neutral);
            Assert.That(replay.Hash, Is.EqualTo(first.Hash));
            Assert.That(other.Hash, Is.Not.EqualTo(first.Hash));
            Assert.That(first.CandidateCount, Is.EqualTo(8));
        }

        [Test]
        public void ChannelCommissionStaysOffTheGuestPrice()
        {
            ConfirmedQuote quote = Schedule(tax: 1_900).Confirm(Stay(channel: "portal"));
            Assert.That(quote.LodgingCents, Is.EqualTo(12_300));
            Assert.That(quote.CommissionCents, Is.EqualTo(1_230));
            Assert.That(quote.GuestCents, Is.GreaterThan(quote.LodgingCents));
            Assert.That(quote.CommissionCents, Is.Not.EqualTo(MoneyMath.ScaleBasisPoints(quote.GuestCents, 1_000)));

            DemandOffer portal = DemandOffer.FromQuote("portal-pitch", true, quote, 12_300, 100_000, 0, 0, 0, 4, 4, true, true, true);
            DemandOffer direct = Offer("direct-pitch", true, quote.GuestCents, 12_300, quality: 100_000, commission: 0, channel: "direct");
            DemandSegment segment = Segment(sensitivity: 0, budget: quote.GuestCents, weight: 1);
            Assert.That(DemandMarket.Utility(segment, portal), Is.EqualTo(DemandMarket.Utility(segment, direct)));
            Assert.That(portal.CommissionCents, Is.EqualTo(quote.CommissionCents));
            Assert.That(portal.GuestCents, Is.EqualTo(quote.GuestCents));

            DemandDay day = DemandMarket.Resolve(4, new[] { segment }, new[] { portal }, DemandFactors.Neutral);
            Assert.That(day.OwnAcceptances, Is.EqualTo(day.CandidateCount));
            foreach (DemandChoice choice in day.Choices)
            {
                Assert.That(choice.GuestCents, Is.EqualTo(quote.GuestCents));
                Assert.That(choice.CommissionCents, Is.EqualTo(1_230));
                Assert.That(choice.ChannelId, Is.EqualTo("portal"));
                Assert.That(choice.GuestCents + choice.CommissionCents, Is.GreaterThan(choice.BudgetCents));
                Assert.That(choice.GuestCents, Is.LessThanOrEqualTo(choice.BudgetCents));
            }
        }

        [Test]
        public void InvalidDemandDataIsRejected()
        {
            DemandSegment segment = Segment();
            DemandOffer offer = Offer("own", true, 100, 100, quality: 1);
            Assert.Throws<ArgumentNullException>(() => DemandMarket.Resolve(0, null, new[] { offer }, DemandFactors.Neutral));
            Assert.Throws<ArgumentNullException>(() => DemandMarket.Resolve(0, new[] { segment }, null, DemandFactors.Neutral));
            Assert.Throws<ArgumentNullException>(() => DemandMarket.Resolve(0, new[] { segment }, new[] { offer }, null));
            Assert.Throws<ArgumentNullException>(() => DemandMarket.Resolve(0, new DemandSegment[] { null }, Array.Empty<DemandOffer>(), DemandFactors.Neutral));
            Assert.Throws<ArgumentNullException>(() => DemandOffer.FromQuote("own", true, null, 100, 0, 0, 0, 0, 1, 1, false, false, true));
            Assert.Throws<ArgumentNullException>(() => DemandMarket.Utility(null, offer));
            Assert.Throws<ArgumentOutOfRangeException>(() => DemandMarket.MicroLnRatio(0, 1));

            Assert.That(Assert.Throws<InvalidDataException>(() => Segment(id: "Family")).Message, Does.Contain("lowercase"));
            Assert.That(Assert.Throws<InvalidDataException>(() => Offer("own", true, 100, 100, quality: 1, channel: "Portal")).Message, Does.Contain("lowercase"));
            Assert.That(Assert.Throws<InvalidDataException>(() => Segment(party: 0)).Message, Does.Contain("party"));
            Assert.That(Assert.Throws<InvalidDataException>(() => Segment(party: 65)).Message, Does.Contain("party"));
            Assert.That(Assert.Throws<InvalidDataException>(() => Offer("own", true, 100, 100, quality: 1, party: 0)).Message, Does.Contain("party"));
            Assert.That(Assert.Throws<InvalidDataException>(() => Segment(baseCount: -1)).Message, Does.Contain("negative"));
            Assert.That(Assert.Throws<InvalidDataException>(() => Segment(budget: -1)).Message, Does.Contain("negative"));
            Assert.That(Assert.Throws<InvalidDataException>(() => Offer("own", true, 100, 100, quality: 1, distance: -1)).Message, Does.Contain("negative"));
            Assert.That(Assert.Throws<InvalidDataException>(() => Offer("own", true, 0, 100, quality: 1)).Message, Does.Contain("positive"));
            Assert.That(Assert.Throws<InvalidDataException>(() => Offer("own", true, 100, 0, quality: 1)).Message, Does.Contain("positive"));
            Assert.That(Assert.Throws<InvalidDataException>(() => Offer("own", true, 100, 100, quality: 1, commission: 10_001)).Message, Does.Contain("10000"));
            Assert.That(Assert.Throws<InvalidDataException>(() => new DemandFactors(-1, 10_000, 10_000, 10_000, 10_000, 10_000)).Message, Does.Contain("1000000"));
            Assert.That(Assert.Throws<InvalidDataException>(() => new DemandFactors(1_000_001, 10_000, 10_000, 10_000, 10_000, 10_000)).Message, Does.Contain("1000000"));
            Assert.That(Assert.Throws<InvalidDataException>(() => Segment(span: (long)int.MaxValue + 1)).Message, Does.Contain("limit"));
            Assert.That(Assert.Throws<InvalidDataException>(() => DemandMarket.Resolve(0, new[] { segment, segment }, Array.Empty<DemandOffer>(), DemandFactors.Neutral)).Message, Does.Contain("unique"));
            Assert.That(Assert.Throws<InvalidDataException>(() => DemandMarket.Resolve(0, new[] { segment }, new[] { offer, offer }, DemandFactors.Neutral)).Message, Does.Contain("unique"));
            Assert.That(Assert.Throws<InvalidDataException>(() => DemandMarket.Resolve(0, new[] { Segment(baseCount: 5_000) }, Array.Empty<DemandOffer>(), DemandFactors.Neutral)).Message, Does.Contain("overflows"));
            Assert.That(Assert.Throws<InvalidDataException>(() => DemandMarket.Resolve(0, new[] { Segment(id: "a", baseCount: 3_000), Segment(id: "b", baseCount: 3_000) }, Array.Empty<DemandOffer>(), DemandFactors.Neutral)).Message, Does.Contain("overflows"));

            var tooMany = new DemandSegment[33];
            for (int i = 0; i < tooMany.Length; i++)
                tooMany[i] = Segment(id: "s" + i.ToString("x2"), baseCount: 0);
            Assert.That(Assert.Throws<InvalidDataException>(() => DemandMarket.Resolve(0, tooMany, Array.Empty<DemandOffer>(), DemandFactors.Neutral)).Message, Does.Contain("limit"));

            var offers = new DemandOffer[65];
            for (int i = 0; i < offers.Length; i++)
                offers[i] = Offer("o" + i.ToString("x2"), true, 100, 100, quality: 1);
            Assert.That(Assert.Throws<InvalidDataException>(() => DemandMarket.Resolve(0, new[] { segment }, offers, DemandFactors.Neutral)).Message, Does.Contain("limit"));
        }

        private static int OwnAcceptances(long guestCents, out int rivalAcceptances, out int candidates)
        {
            DemandSegment segment = Segment(sensitivity: 1_500, budget: 100_000);
            int own = 0;
            int rival = 0;
            int count = 0;
            for (ulong seed = 0; seed < 30; seed++)
            {
                DemandOffer park = Offer("own", true, guestCents, 12_300, quality: 2_000);
                DemandOffer competitor = Offer("rival", false, 12_300, 12_300, quality: 1_000);
                DemandDay day = DemandMarket.Resolve(seed, new[] { segment }, new[] { park, competitor }, DemandFactors.Neutral);
                DemandDay replay = DemandMarket.Resolve(seed, new[] { segment }, new[] { park, competitor }, DemandFactors.Neutral);
                Assert.That(replay.Hash, Is.EqualTo(day.Hash));
                Assert.That(day.CandidateCount, Is.EqualTo(8));
                own += day.OwnAcceptances;
                count += day.CandidateCount;
                foreach (DemandChoice choice in day.Choices)
                {
                    Assert.That(choice.GuestCents, Is.LessThanOrEqualTo(choice.BudgetCents));
                    if (choice.Outcome == DemandOutcome.OwnPark)
                        Assert.That(choice.GuestCents, Is.EqualTo(guestCents));
                    if (choice.Outcome == DemandOutcome.Competitor)
                    {
                        rival++;
                        Assert.That(choice.GuestCents, Is.EqualTo(12_300));
                        Assert.That(choice.CommissionCents, Is.Zero);
                    }
                }
            }

            rivalAcceptances = rival;
            candidates = count;
            return own;
        }

        private static DemandSegment Segment(string id = "family", int baseCount = 8, int sensitivity = 1_000, int weight = 1,
            long budget = 100_000, long span = 0, int party = 2, int minimum = 1, bool dog = false, bool access = false)
        {
            return new DemandSegment(id, baseCount, sensitivity, weight, budget, span, party, minimum, dog, access);
        }

        private static DemandOffer Offer(string id, bool own, long guest, long reference, int quality, int feature = 0,
            int distance = 0, int queue = 0, int pitch = 4, int party = 4, bool dogs = true, bool accessible = true,
            bool available = true, string channel = "direct", int commission = 0)
        {
            return new DemandOffer(id, own, guest, reference, quality, feature, distance, queue, pitch, party, dogs,
                accessible, available, channel, commission);
        }

        private static QuoteSchedule Schedule(int tax = 0)
        {
            return new QuoteSchedule(2_800, 500, 0, 0, 300, 32, 500,
                new SeasonBasisPoints(10_000, 10_000, 10_000, 10_000), SeasonCalendar.Meteorological,
                tax, 0, 1_000_000_000,
                new[] { new ChannelRule("direct", 0), new ChannelRule("portal", 1_000) },
                Array.Empty<DiscountRule>(),
                new[] { new CancellationRule(0, 10_000), new CancellationRule(7, 5_000), new CancellationRule(14, 0) });
        }

        private static StayRequest Stay(string channel)
        {
            return new StayRequest(AprilFirst, AprilFirst.AddDays(3), 2, 0, 0, 1, 0, 0, channel, Array.Empty<string>());
        }
    }
}
