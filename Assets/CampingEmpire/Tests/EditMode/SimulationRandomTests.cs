using System;
using CampingEmpire.Core;
using NUnit.Framework;

namespace CampingEmpire.Tests
{
    public sealed class SimulationRandomTests
    {
        [Test]
        public void SplitMix64ReplayMatchesTheReferenceVector()
        {
            var random = SimulationRandom.Restore(0);

            Assert.That(random.NextUInt64(), Is.EqualTo(0xE220A8397B1DCDAFUL));
            Assert.That(random.NextUInt64(), Is.EqualTo(0x6E789E6AA1B965F4UL));
            Assert.That(random.NextUInt64(), Is.EqualTo(0x06C45D188009454FUL));
        }

        [Test]
        public void SubsystemDrawsDoNotAdvanceOtherStreamsAndRestoreReplaysTheNextDraw()
        {
            var weather = SimulationRandom.ForSubsystem(417, RandomStreamId.Weather);
            var guests = SimulationRandom.ForSubsystem(417, RandomStreamId.GuestDemand);
            var referenceGuests = SimulationRandom.ForSubsystem(417, RandomStreamId.GuestDemand);

            ulong weatherFirst = weather.NextUInt64();
            Assert.That(weatherFirst, Is.Not.EqualTo(guests.NextUInt64()));
            Assert.That(weatherFirst, Is.Not.EqualTo(SimulationRandom.ForSubsystem(418, RandomStreamId.Weather).NextUInt64()));
            weather.NextUInt64();
            referenceGuests.NextUInt64();
            var restored = SimulationRandom.Restore(guests.State);
            ulong expected = referenceGuests.NextUInt64();

            Assert.That(guests.NextUInt64(), Is.EqualTo(expected));
            Assert.That(restored.NextUInt64(), Is.EqualTo(expected));
        }

        [Test]
        public void BoundedDrawsRejectIncompleteBucketAndKeepBothEndpointsReachable()
        {
            // This state gives an initial raw draw of zero, which must be rejected for bound 3.
            var random = SimulationRandom.Restore(0x61C8864680B583EBUL);
            Assert.That(random.NextInt(3), Is.EqualTo(1));

            var seen = new bool[3];
            for (int i = 0; i < 32; i++)
                seen[random.NextInt(3)] = true;
            Assert.That(seen, Is.EqualTo(new[] { true, true, true }));

            Assert.That(random.NextInt(1), Is.Zero);
            ulong state = random.State;
            Assert.Throws<ArgumentOutOfRangeException>(() => random.NextInt(0));
            Assert.That(random.State, Is.EqualTo(state));
            Assert.Throws<ArgumentOutOfRangeException>(() => SimulationRandom.ForSubsystem(0, (RandomStreamId)0));
        }

        [Test]
        public void EntityIdsResumeWithoutReuseAndNeverWrap()
        {
            var ids = new EntityIdSequence();
            Assert.That(ids.Next(), Is.EqualTo(1));
            Assert.That(ids.Next(), Is.EqualTo(2));
            Assert.That(new EntityIdSequence(ids.LastIssued).Next(), Is.EqualTo(3));

            var limit = new EntityIdSequence(long.MaxValue - 1);
            Assert.That(limit.Next(), Is.EqualTo(long.MaxValue));
            Assert.Throws<OverflowException>(() => limit.Next());
            Assert.That(limit.LastIssued, Is.EqualTo(long.MaxValue));
            Assert.Throws<ArgumentOutOfRangeException>(() => new EntityIdSequence(-1));
        }
    }
}
