using System;
using System.IO;
using CampingEmpire.Core;
using CampingEmpire.Infrastructure;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace CampingEmpire.Tests
{
    public sealed class QuoteTests
    {
        private static readonly DateTime AprilFirst = new DateTime(1, 4, 1);
        private const string ReferencePath = "Assets/CampingEmpire/Content/CareerScenario.json";

        [Test]
        public void ThreeNightsCost123EurosBeforeLevies()
        {
            QuoteSchedule schedule = Schedule(tax: 1_900, tourist: 100);
            ConfirmedQuote quote = schedule.Confirm(Stay(AprilFirst, AprilFirst.AddDays(3)));

            Assert.That(quote.Nights, Has.Count.EqualTo(3));
            Assert.That(quote.Nights[0].Date, Is.EqualTo(AprilFirst));
            Assert.That(quote.Nights[2].Date, Is.EqualTo(new DateTime(1, 4, 3)));
            Assert.That(quote.Nights[0].Season, Is.EqualTo(Season.Spring));
            Assert.That(quote.Nights[0].PitchCents, Is.EqualTo(2_800));
            Assert.That(quote.Nights[0].SupplementCents, Is.EqualTo(1_300));
            Assert.That(quote.BaseLodgingCents, Is.EqualTo(12_300));
            Assert.That(quote.DiscountCents, Is.EqualTo(0));
            Assert.That(quote.LodgingCents, Is.EqualTo(12_300));
            Assert.That(quote.PowerCents, Is.EqualTo(0));
            Assert.That(quote.WaterCents, Is.EqualTo(0));
            Assert.That(quote.TaxCents, Is.EqualTo(2_337));
            Assert.That(MoneyMath.TaxCents(12_300, 1_900), Is.EqualTo(2_337));
            Assert.That(quote.TouristTaxCents, Is.EqualTo(600));
            Assert.That(quote.CommissionCents, Is.EqualTo(0));
            Assert.That(quote.GuestCents, Is.EqualTo(12_300 + 2_337 + 600));
            Assert.That(quote.GuestCents, Is.Not.EqualTo(quote.LodgingCents));
        }

        [Test]
        public void SeasonAndDateBoundariesPriceEachNight()
        {
            QuoteSchedule boundary = Schedule(pitch: 10_000, adult: 0, dog: 0, winter: 2_000, spring: 5_000, summer: 20_000, autumn: 8_000);
            ConfirmedQuote leap = boundary.Confirm(Stay(new DateTime(4, 2, 28), new DateTime(4, 3, 2), adults: 0, dogs: 0));
            Assert.That(leap.Nights[0].Season, Is.EqualTo(Season.Winter));
            Assert.That(leap.Nights[1].Date, Is.EqualTo(new DateTime(4, 2, 29)));
            Assert.That(leap.Nights[1].Season, Is.EqualTo(Season.Winter));
            Assert.That(leap.Nights[2].Season, Is.EqualTo(Season.Spring));
            Assert.That(leap.Nights[0].PitchCents, Is.EqualTo(2_000));
            Assert.That(leap.Nights[2].PitchCents, Is.EqualTo(5_000));
            Assert.That(leap.BaseLodgingCents, Is.EqualTo(9_000));

            ConfirmedQuote summer = boundary.Confirm(Stay(new DateTime(1, 5, 31), new DateTime(1, 6, 2), adults: 0, dogs: 0));
            Assert.That(summer.Nights[0].Season, Is.EqualTo(Season.Spring));
            Assert.That(summer.Nights[1].Season, Is.EqualTo(Season.Summer));
            Assert.That(summer.Nights[0].PitchCents, Is.EqualTo(5_000));
            Assert.That(summer.Nights[1].PitchCents, Is.EqualTo(20_000));
            Assert.That(summer.BaseLodgingCents, Is.EqualTo(25_000));

            TextAsset fixture = AssetDatabase.LoadAssetAtPath<TextAsset>(ReferencePath);
            Assert.That(fixture, Is.Not.Null);
            StandardTariff tariff = CareerScenarioJson.Decode(fixture.bytes).Tariffs;
            Assert.That(tariff.PitchNightCents, Is.EqualTo(2_800));
            Assert.That(tariff.AdultCents, Is.EqualTo(500));
            Assert.That(tariff.DogCents, Is.EqualTo(300));
            Assert.That(tariff.PowerCentsPerKwh, Is.EqualTo(32));
            Assert.That(tariff.WaterCentsPerCubicMeter, Is.EqualTo(500));
            Assert.That(tariff.Season.Spring, Is.EqualTo(6_500));

            QuoteSchedule career = Schedule(pitch: tariff.PitchNightCents, adult: tariff.AdultCents, dog: tariff.DogCents,
                power: tariff.PowerCentsPerKwh, water: tariff.WaterCentsPerCubicMeter,
                winter: tariff.Season.Winter, spring: tariff.Season.Spring, summer: tariff.Season.Summer, autumn: tariff.Season.Autumn);
            ConfirmedQuote april = career.Confirm(Stay(AprilFirst, AprilFirst.AddDays(3)));
            Assert.That(april.Nights[0].PitchCents, Is.EqualTo(1_820));
            Assert.That(april.Nights[0].SupplementCents, Is.EqualTo(1_300));
            Assert.That(april.BaseLodgingCents, Is.EqualTo(9_360));

            ConfirmedQuote metered = career.Confirm(Stay(AprilFirst, AprilFirst.AddDays(1), adults: 0, dogs: 0, wattHours: 2_000, liters: 1_000));
            Assert.That(metered.LodgingCents, Is.EqualTo(1_820));
            Assert.That(metered.PowerCents, Is.EqualTo(64));
            Assert.That(metered.WaterCents, Is.EqualTo(500));
            Assert.That(metered.GuestCents, Is.EqualTo(1_820 + 64 + 500));
            Assert.That(MoneyMath.ScalePerThousand(500, 1), Is.EqualTo(1));
            Assert.That(MoneyMath.ScalePerThousand(499, 1), Is.EqualTo(0));
        }

        [Test]
        public void DiscountsRespectPriorityStackingAndCap()
        {
            DateTime from = AprilFirst;
            DateTime until = AprilFirst.AddDays(3);
            DiscountRule early = new DiscountRule("early", 1, true, 1, from, until);
            DiscountRule member = new DiscountRule("member", 2, true, 1, from, until);
            QuoteSchedule rounded = Schedule(pitch: 5_000, adult: 0, dog: 0, discounts: new[] { early, member });
            ConfirmedQuote lines = rounded.Confirm(Stay(from, from.AddDays(1), adults: 0, dogs: 0, discounts: new[] { "member", "early" }));
            Assert.That(lines.DiscountCents, Is.EqualTo(2));
            Assert.That(MoneyMath.ScaleBasisPoints(5_000, 2), Is.EqualTo(1));

            DiscountRule stack = new DiscountRule("stack", 1, true, 1_000, from, until);
            DiscountRule exclusive = new DiscountRule("exclusive", 5, false, 5_000, from, until);
            QuoteSchedule priority = Schedule(pitch: 10_000, adult: 0, dog: 0, discounts: new[] { stack, exclusive });
            ConfirmedQuote bestStack = priority.Confirm(Stay(from, from.AddDays(1), adults: 0, dogs: 0, discounts: new[] { "stack", "exclusive" }));
            Assert.That(bestStack.DiscountCents, Is.EqualTo(1_000));

            DiscountRule only = new DiscountRule("only", 1, false, 1_000, from, until);
            DiscountRule later = new DiscountRule("later", 2, true, 5_000, from, until);
            QuoteSchedule blocked = Schedule(pitch: 10_000, adult: 0, dog: 0, discounts: new[] { only, later });
            ConfirmedQuote exclusiveWins = blocked.Confirm(Stay(from, from.AddDays(1), adults: 0, dogs: 0, discounts: new[] { "only", "later" }));
            Assert.That(exclusiveWins.DiscountCents, Is.EqualTo(1_000));

            DiscountRule fullNight = new DiscountRule("full-night", 3, true, 10_000, from, until);
            QuoteSchedule over = Schedule(pitch: 10_000, adult: 0, dog: 0, discounts: new[] { stack, fullNight });
            ConfirmedQuote clamped = over.Confirm(Stay(from, from.AddDays(1), adults: 0, dogs: 0, discounts: new[] { "stack", "full-night" }));
            Assert.That(clamped.DiscountCents, Is.EqualTo(10_000));
            Assert.That(clamped.LodgingCents, Is.EqualTo(0));

            DiscountRule half = new DiscountRule("half", 1, true, 10_000, new DateTime(1, 5, 31), new DateTime(1, 6, 1));
            QuoteSchedule window = Schedule(pitch: 10_000, adult: 0, dog: 0, discounts: new[] { half });
            ConfirmedQuote edge = window.Confirm(Stay(new DateTime(1, 5, 31), new DateTime(1, 6, 2), adults: 0, dogs: 0, discounts: new[] { "half" }));
            Assert.That(edge.Nights[0].DiscountCents, Is.EqualTo(10_000));
            Assert.That(edge.Nights[1].DiscountCents, Is.EqualTo(0));
            Assert.That(edge.LodgingCents, Is.EqualTo(10_000));

            DiscountRule full = new DiscountRule("full", 1, true, 10_000, from, until);
            QuoteSchedule capped = Schedule(pitch: 100, adult: 0, dog: 0, cap: 150, discounts: new[] { full });
            ConfirmedQuote rationed = capped.Confirm(Stay(from, from.AddDays(3), adults: 0, dogs: 0, discounts: new[] { "full" }));
            Assert.That(rationed.Nights[0].DiscountCents, Is.EqualTo(100));
            Assert.That(rationed.Nights[1].DiscountCents, Is.EqualTo(50));
            Assert.That(rationed.Nights[2].DiscountCents, Is.EqualTo(0));
            Assert.That(rationed.DiscountCents, Is.EqualTo(150));
            Assert.That(rationed.LodgingCents, Is.EqualTo(150));

            QuoteSchedule zeroCap = Schedule(cap: 0, discounts: new[] { full });
            ConfirmedQuote unchanged = zeroCap.Confirm(Stay(from, from.AddDays(3), discounts: new[] { "full" }));
            Assert.That(unchanged.BaseLodgingCents, Is.EqualTo(12_300));
            Assert.That(unchanged.DiscountCents, Is.EqualTo(0));
            Assert.That(unchanged.LodgingCents, Is.EqualTo(12_300));
        }

        [Test]
        public void ConfirmedQuoteSurvivesAPriceChange()
        {
            StayRequest stay = Stay(AprilFirst, AprilFirst.AddDays(3));
            ConfirmedQuote frozen = Schedule().Confirm(stay);
            string hash = frozen.Hash;
            ConfirmedQuote again = Schedule().Confirm(stay);
            ConfirmedQuote raised = Schedule(pitch: 2_900).Confirm(stay);
            ConfirmedQuote portal = Schedule().Confirm(Stay(AprilFirst, AprilFirst.AddDays(3), channel: "portal"));

            Assert.That(again.Hash, Is.EqualTo(hash));
            Assert.That(frozen.LodgingCents, Is.EqualTo(12_300));
            Assert.That(frozen.Hash, Is.EqualTo(hash));
            Assert.That(frozen.CancellationFee(14), Is.EqualTo(0));
            Assert.That(frozen.CancellationFee(7), Is.EqualTo(6_150));
            Assert.That(frozen.CancellationFee(6), Is.EqualTo(12_300));
            Assert.That(frozen.CancellationFee(0), Is.EqualTo(12_300));
            Assert.That(raised.LodgingCents, Is.EqualTo(12_600));
            Assert.That(raised.Hash, Is.Not.EqualTo(hash));
            Assert.That(raised.CancellationFee(7), Is.EqualTo(6_300));
            Assert.That(frozen.CancellationFee(7), Is.EqualTo(6_150));
            Assert.That(frozen.GuestCents, Is.EqualTo(12_300));
            Assert.That(portal.LodgingCents, Is.EqualTo(12_300));
            Assert.That(portal.CommissionCents, Is.EqualTo(1_230));
            Assert.That(portal.GuestCents, Is.EqualTo(12_300));
            Assert.That(Assert.Throws<InvalidDataException>(() => frozen.CancellationFee(-1)).Message, Does.Contain("negative"));
        }

        [Test]
        public void SupplementsAndMetersStayOutOfTheBaseExample()
        {
            ConfirmedQuote quote = Schedule(child: 200, vehicle: 700).Confirm(
                Stay(AprilFirst, AprilFirst.AddDays(3), children: 1, vehicles: 1, wattHours: 1_000, liters: 1_500));

            Assert.That(quote.BaseLodgingCents, Is.EqualTo(12_300 + 3 * 200 + 3 * 700));
            Assert.That(quote.PowerCents, Is.EqualTo(32));
            Assert.That(quote.WaterCents, Is.EqualTo(750));
            Assert.That(quote.TouristTaxCents, Is.EqualTo(0));
            Assert.That(quote.GuestCents, Is.EqualTo(quote.LodgingCents + 32 + 750));
        }

        [Test]
        public void InvalidQuoteDataIsRejected()
        {
            Assert.That(Assert.Throws<InvalidDataException>(() => Stay(AprilFirst.AddMinutes(1), AprilFirst.AddDays(1))).Message, Does.Contain("calendar dates"));
            Assert.That(Assert.Throws<InvalidDataException>(() => Stay(DateTime.SpecifyKind(AprilFirst, DateTimeKind.Utc), AprilFirst.AddDays(1))).Message, Does.Contain("time zone"));
            Assert.That(Assert.Throws<InvalidDataException>(() => Schedule().Confirm(Stay(AprilFirst, AprilFirst))).Message, Does.Contain("at least one night"));
            Assert.That(Assert.Throws<InvalidDataException>(() => Schedule().Confirm(Stay(AprilFirst.AddDays(2), AprilFirst))).Message, Does.Contain("at least one night"));
            Assert.That(Assert.Throws<InvalidDataException>(() => Schedule().Confirm(Stay(new DateTime(1, 1, 1), new DateTime(2, 1, 3), adults: 0, dogs: 0))).Message, Does.Contain("night limit"));
            Assert.That(Schedule(pitch: 0, adult: 0, dog: 0).Confirm(Stay(new DateTime(1, 1, 1), new DateTime(2, 1, 2), adults: 0, dogs: 0)).Nights, Has.Count.EqualTo(366));
            Assert.That(Assert.Throws<InvalidDataException>(() => Stay(AprilFirst, AprilFirst.AddDays(1), adults: -1)).Message, Does.Contain("negative"));
            Assert.That(Assert.Throws<InvalidDataException>(() => Stay(AprilFirst, AprilFirst.AddDays(1), adults: 65)).Message, Does.Contain("party size"));
            Assert.That(Assert.Throws<InvalidDataException>(() => Stay(AprilFirst, AprilFirst.AddDays(1), wattHours: -1)).Message, Does.Contain("meter"));
            Assert.That(Assert.Throws<InvalidDataException>(() => Stay(AprilFirst, AprilFirst.AddDays(1), channel: "Portal")).Message, Does.Contain("lowercase"));
            Assert.That(Assert.Throws<InvalidDataException>(() => Stay(AprilFirst, AprilFirst.AddDays(1), discounts: new[] { "early", "early" })).Message, Does.Contain("unique"));
            Assert.That(Assert.Throws<InvalidDataException>(() => Schedule().Confirm(Stay(AprilFirst, AprilFirst.AddDays(1), channel: "phone"))).Message, Does.Contain("Unknown quote channel"));

            DiscountRule missed = new DiscountRule("early", 1, true, 100, new DateTime(1, 7, 1), new DateTime(1, 7, 2));
            Assert.That(Assert.Throws<InvalidDataException>(() => Schedule(discounts: new[] { missed }).Confirm(Stay(AprilFirst, AprilFirst.AddDays(1), discounts: new[] { "early" }))).Message, Does.Contain("matches no night"));
            Assert.That(Assert.Throws<InvalidDataException>(() => Schedule().Confirm(Stay(AprilFirst, AprilFirst.AddDays(1), discounts: new[] { "missing" }))).Message, Does.Contain("Unknown quote discount"));
            Assert.That(Assert.Throws<InvalidDataException>(() => new SeasonCalendar(2, 29, 6, 1, 9, 1, 12, 1)).Message, Does.Contain("calendar days"));
            Assert.That(Assert.Throws<InvalidDataException>(() => new SeasonCalendar(3, 1, 3, 1, 9, 1, 12, 1)).Message, Does.Contain("distinct"));
            Assert.That(Assert.Throws<InvalidDataException>(() => Schedule(pitch: -1)).Message, Does.Contain("negative"));
            Assert.That(Assert.Throws<InvalidDataException>(() => Schedule(cancellations: new[] { new CancellationRule(7, 1_000) })).Message, Does.Contain("no-show"));
            Assert.That(Assert.Throws<InvalidDataException>(() => Schedule(adult: long.MaxValue).Confirm(Stay(AprilFirst, AprilFirst.AddDays(1), adults: 2))).Message, Does.Contain("overflows"));
            Assert.Throws<ArgumentNullException>(() => Schedule().Confirm(null));
            Assert.Throws<ArgumentNullException>(() => new QuoteSchedule(0, 0, 0, 0, 0, 0, 0, null, SeasonCalendar.Meteorological, 0, 0, 0,
                new[] { new ChannelRule("direct", 0) }, Array.Empty<DiscountRule>(), new[] { new CancellationRule(0, 0) }));
        }

        private static QuoteSchedule Schedule(long pitch = 2_800, long adult = 500, long child = 0, long vehicle = 0, long dog = 300,
            long power = 32, long water = 500, int winter = 10_000, int spring = 10_000, int summer = 10_000, int autumn = 10_000,
            int tax = 0, long tourist = 0, long cap = 1_000_000_000, DiscountRule[] discounts = null, CancellationRule[] cancellations = null)
        {
            return new QuoteSchedule(pitch, adult, child, vehicle, dog, power, water,
                new SeasonBasisPoints(winter, spring, summer, autumn), SeasonCalendar.Meteorological,
                tax, tourist, cap,
                new[] { new ChannelRule("direct", 0), new ChannelRule("portal", 1_000) },
                discounts ?? Array.Empty<DiscountRule>(),
                cancellations ?? new[]
                {
                    new CancellationRule(0, 10_000),
                    new CancellationRule(7, 5_000),
                    new CancellationRule(14, 0)
                });
        }

        private static StayRequest Stay(DateTime arrival, DateTime departure, int adults = 2, int children = 0, int vehicles = 0,
            int dogs = 1, long wattHours = 0, long liters = 0, string channel = "direct", string[] discounts = null)
        {
            return new StayRequest(arrival, departure, adults, children, vehicles, dogs, wattHours, liters, channel,
                discounts ?? Array.Empty<string>());
        }
    }
}
