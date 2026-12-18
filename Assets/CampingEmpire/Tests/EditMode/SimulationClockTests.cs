using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using CampingEmpire.Application;
using CampingEmpire.Core;
using NUnit.Framework;

namespace CampingEmpire.Tests
{
    public sealed class SimulationClockTests
    {
        [TestCase(2027, 12, 31, 2028, 1, 1)]
        [TestCase(2028, 2, 28, 2028, 2, 29)]
        [TestCase(2028, 2, 29, 2028, 3, 1)]
        [TestCase(2100, 2, 28, 2100, 3, 1)]
        public void MinuteAdvanceRollsOverToTheNextCalendarDay(int year, int month, int day, int nextYear, int nextMonth, int nextDay)
        {
            var clock = new SimClock(new DateTime(year, month, day, 0, 0, 0), elapsedMinutes: 1439);

            clock.AdvanceMinute();

            Assert.That(clock.ElapsedMinutes, Is.EqualTo(1440));
            Assert.That(clock.CalendarTime, Is.EqualTo(new DateTime(nextYear, nextMonth, nextDay)));
        }

        [Test]
        public void PausingPreservesPendingMinutesAndFractionWithoutChargingPausedTime()
        {
            var clock = new SimClock(new DateTime(2028, 1, 1));
            var driver = new SimulationClockDriver(clock, TimeSpan.FromMilliseconds(500).Ticks);
            driver.AddElapsed(TimeSpan.FromMilliseconds(750));

            driver.Speed = SimulationSpeed.Paused;
            driver.AddElapsed(TimeSpan.FromHours(1));
            Assert.That(driver.TryAdvanceMinute(), Is.False);
            Assert.That(clock.ElapsedMinutes, Is.Zero);
            Assert.That(driver.PendingMinutes, Is.EqualTo(1));

            driver.Speed = SimulationSpeed.Double;
            driver.AddElapsed(TimeSpan.FromMilliseconds(125));
            Assert.That(driver.TryAdvanceMinute(), Is.True);
            Assert.That(driver.TryAdvanceMinute(), Is.True);
            Assert.That(driver.TryAdvanceMinute(), Is.False);
            Assert.That(clock.ElapsedMinutes, Is.EqualTo(2));
        }

        [Test]
        public void SubMillisecondFramesAdvanceTheYardAtTheSelectedSpeed()
        {
            var clock = new SimClock(new DateTime(2028, 1, 1));
            var driver = new SimulationClockDriver(clock);
            var yard = MachineYard.Open();
            yard.Board(MachineYard.CartId, MachineYard.PlayerId);
            foreach (var speed in new[] { SimulationSpeed.Normal, SimulationSpeed.Paused, SimulationSpeed.Tenfold })
            {
                driver.Speed = speed;
                for (int i = 0; i < 2500; i++)
                {
                    driver.AddFrameSeconds(0.0004f);
                    while (driver.TryAdvanceMinute())
                        yard.AdvanceMinute();
                }
                Assert.That(clock.ElapsedMinutes, Is.EqualTo(speed == SimulationSpeed.Tenfold ? 11 : 1));
                Assert.That(yard.Clock, Is.EqualTo(clock.ElapsedMinutes));
                Assert.That(yard.Find(MachineYard.CartId).Fuel, Is.EqualTo(MachineYard.OpeningFuel - yard.Clock));
            }
        }

        [Test]
        public void FrameTimeRejectsInvalidValuesAndKeepsTheOneSecondLimit()
        {
            var driver = new SimulationClockDriver(new SimClock(new DateTime(2028, 1, 1)));
            Assert.Throws<ArgumentOutOfRangeException>(() => driver.AddFrameSeconds(-0.1));
            Assert.Throws<ArgumentOutOfRangeException>(() => driver.AddFrameSeconds(double.NaN));
            Assert.Throws<ArgumentOutOfRangeException>(() => driver.AddFrameSeconds(double.PositiveInfinity));
            driver.AddFrameSeconds(0);
            driver.AddFrameSeconds(3);
            Assert.That(driver.PendingMinutes, Is.EqualTo(1));
        }

        [Test]
        public void AThrottledHostCanDrainEveryAccumulatedMinuteAcrossUpdates()
        {
            var clock = new SimClock(new DateTime(2028, 1, 1));
            var driver = new SimulationClockDriver(clock) { Speed = SimulationSpeed.Tenfold };

            driver.AddElapsed(TimeSpan.FromSeconds(1));
            Assert.That(driver.TryAdvanceMinute(), Is.True);
            Assert.That(driver.PendingMinutes, Is.EqualTo(9));
            for (int i = 0; i < 9; i++)
                Assert.That(driver.TryAdvanceMinute(), Is.True);

            Assert.That(driver.TryAdvanceMinute(), Is.False);
            Assert.That(clock.ElapsedMinutes, Is.EqualTo(10));
        }

        [Test]
        public void InvalidInputAndOverflowPreserveTheClockAndPendingTime()
        {
            var epoch = new DateTime(9999, 12, 31, 23, 58, 0);
            var clock = new SimClock(epoch, elapsedMinutes: 1);
            var driver = new SimulationClockDriver(clock) { Speed = SimulationSpeed.Tenfold };
            driver.AddElapsed(TimeSpan.FromSeconds(1));

            Assert.Throws<ArgumentException>(() => new SimClock(DateTime.SpecifyKind(epoch, DateTimeKind.Utc)));
            Assert.Throws<ArgumentException>(() => new SimClock(epoch.AddSeconds(1)));
            Assert.Throws<ArgumentOutOfRangeException>(() => new SimClock(epoch, -1));
            Assert.Throws<ArgumentOutOfRangeException>(() => new SimClock(epoch, 2));
            Assert.Throws<ArgumentOutOfRangeException>(() => new SimulationClockDriver(clock, 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => driver.Speed = (SimulationSpeed)3);
            Assert.Throws<ArgumentOutOfRangeException>(() => driver.AddElapsed(TimeSpan.FromTicks(-1)));
            Assert.Throws<OverflowException>(() => driver.AddElapsed(TimeSpan.MaxValue));
            Assert.Throws<InvalidOperationException>(() => driver.TryAdvanceMinute());

            Assert.That(clock.ElapsedMinutes, Is.EqualTo(1));
            Assert.That(driver.Speed, Is.EqualTo(SimulationSpeed.Tenfold));
            Assert.That(driver.PendingMinutes, Is.EqualTo(10));
        }

        [Test]
        public void ThirtyDayStateHashMatchesAcrossSupportedSpeedsAndInsertionOrders()
        {
            byte[] baseline = RunThirtyDays(SimulationSpeed.Normal, reverseInsertion: false);

            foreach (var speed in new[] { SimulationSpeed.Double, SimulationSpeed.Fivefold, SimulationSpeed.Tenfold })
                Assert.That(RunThirtyDays(speed, reverseInsertion: true), Is.EqualTo(baseline), speed.ToString());
        }

        private static byte[] RunThirtyDays(SimulationSpeed speed, bool reverseInsertion)
        {
            var start = new DateTime(2027, 12, 15, 23, 41, 0);
            var clock = new SimClock(start);
            var driver = new SimulationClockDriver(clock) { Speed = speed };
            var weather = SimulationRandom.ForSubsystem(417, RandomStreamId.Weather);
            var guestDemand = SimulationRandom.ForSubsystem(417, RandomStreamId.GuestDemand);
            var ids = new EntityIdSequence();
            long first = ids.Next();
            long second = ids.Next();
            var totals = new SortedDictionary<long, long>();
            totals.Add(reverseInsertion ? second : first, 0);
            totals.Add(reverseInsertion ? first : second, 0);
            var orderedIds = new List<long>(totals.Keys);

            const int minutes = 30 * 24 * 60;
            var firstPart = TimeSpan.FromMilliseconds(250);
            var secondPart = TimeSpan.FromMilliseconds(750);
            for (int secondOfPlay = 0; secondOfPlay < minutes / (int)speed; secondOfPlay++)
            {
                driver.AddElapsed(firstPart);
                RunPendingMinutes();
                driver.AddElapsed(secondPart);
                RunPendingMinutes();
            }
            Assert.That(clock.ElapsedMinutes, Is.EqualTo(minutes));
            Assert.That(clock.CalendarTime, Is.EqualTo(new DateTime(2028, 1, 14, 23, 41, 0)));

            using var state = new MemoryStream();
            using var writer = new BinaryWriter(state);
            writer.Write(clock.ElapsedMinutes);
            writer.Write(clock.CalendarTime.Ticks);
            writer.Write(weather.State);
            writer.Write(guestDemand.State);
            writer.Write(ids.LastIssued);
            foreach (var entity in totals)
            {
                writer.Write(entity.Key);
                writer.Write(entity.Value);
            }
            writer.Flush();
            using var hash = SHA256.Create();
            return hash.ComputeHash(state.ToArray());

            void RunPendingMinutes()
            {
                while (driver.TryAdvanceMinute())
                {
                    int weatherImpact = weather.NextInt(5);
                    foreach (long id in orderedIds)
                        totals[id] += guestDemand.NextInt(100) + weatherImpact;
                }
            }
        }
    }
}
