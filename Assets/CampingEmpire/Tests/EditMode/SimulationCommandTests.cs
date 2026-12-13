using System;
using System.Diagnostics;
using System.Linq;
using CampingEmpire.Core;
using NUnit.Framework;

namespace CampingEmpire.Tests
{
    public sealed class SimulationCommandTests
    {
        private static readonly DateTime Epoch = new DateTime(2028, 1, 1);

        [Test]
        public void DuplicateIdIsRejectedBeforeAndAfterProcessing()
        {
            SimulationHost host = CreateHost();
            var original = Transfer(5, new ResourceTransfer(1, 2, 4));
            var duplicate = Transfer(5, new ResourceTransfer(1, 2, 1));

            Assert.That(host.Schedule(0, original), Is.EqualTo(CommandError.None));
            Assert.That(host.Schedule(0, duplicate), Is.EqualTo(CommandError.DuplicateCommand));
            Assert.That(host.ProcessCurrentMinute().Single().Error, Is.EqualTo(CommandError.None));
            host.AdvanceMinute();
            Assert.That(host.Schedule(0, duplicate), Is.EqualTo(CommandError.DuplicateCommand));

            Assert.That(host.ProcessCurrentMinute(), Is.Empty);
            AssertWorld(host, 1, 6, 4, 0);
            Assert.That(host.CaptureJournal().Single().CommandId, Is.EqualTo(5));
        }

        [Test]
        public void CommandsRunByMinuteThenEnqueueOrderAndKeepFutureWorkPending()
        {
            SimulationHost host = CreateHost();
            Assert.That(host.Schedule(2, Transfer(20, new ResourceTransfer(2, 3, 5))), Is.EqualTo(CommandError.None));
            Assert.That(host.Schedule(1, Transfer(9, new ResourceTransfer(1, 2, 5))), Is.EqualTo(CommandError.None));
            Assert.That(host.Schedule(1, Transfer(2, new ResourceTransfer(2, 1, 2))), Is.EqualTo(CommandError.None));
            Assert.That(host.Schedule(0, Transfer(30, new ResourceTransfer(1, 2, 2))), Is.EqualTo(CommandError.None));

            Assert.That(host.ProcessCurrentMinute().Select(result => result.CommandId), Is.EqualTo(new long[] { 30 }));
            Assert.That(host.ElapsedMinutes, Is.Zero);
            host.AdvanceMinute();
            Assert.That(host.ProcessCurrentMinute().Select(result => result.CommandId), Is.EqualTo(new long[] { 9, 2 }));
            host.AdvanceMinute();
            Assert.That(host.ProcessCurrentMinute().Select(result => result.CommandId), Is.EqualTo(new long[] { 20 }));

            AssertWorld(host, 4, 5, 0, 5);
            Assert.That(host.CaptureJournal().Select(entry => entry.Minute), Is.EqualTo(new long[] { 0, 1, 1, 2 }));
        }

        [Test]
        public void ExpectedRevisionIsCheckedAtExecutionAndRejectionConsumesTheId()
        {
            SimulationHost host = CreateHost();
            var first = new TransferResourcesCommand(10, 7, 0, new[] { new ResourceTransfer(1, 2, 3) });
            var stale = new TransferResourcesCommand(11, 7, 0, new[] { new ResourceTransfer(1, 2, 2) });
            host.Schedule(0, first);
            host.Schedule(0, stale);

            var results = host.ProcessCurrentMinute();

            Assert.That(results.Select(result => result.Error), Is.EqualTo(new[] { CommandError.None, CommandError.StaleRevision }));
            Assert.That(results.Select(result => result.Revision), Is.EqualTo(new long[] { 1, 1 }));
            Assert.That(host.Schedule(0, stale), Is.EqualTo(CommandError.DuplicateCommand));
            AssertWorld(host, 1, 7, 3, 0);
            Assert.That(host.CaptureJournal().Single().CommandId, Is.EqualTo(10));
        }

        [TestCase(1, 99, 1, CommandError.UnknownResource)]
        [TestCase(1, 2, 11, CommandError.InsufficientStock)]
        [TestCase(1, 3, 6, CommandError.CapacityExceeded)]
        [TestCase(1, 4, 1, CommandError.AccessDenied)]
        [TestCase(1, 5, 1, CommandError.IncompatibleResources)]
        [TestCase(1, 1, 1, CommandError.InvalidTransfer)]
        [TestCase(1, 2, 0, CommandError.InvalidTransfer)]
        public void InvalidTransferLeavesStockRevisionAndJournalUnchanged(long source, long target, long units, CommandError error)
        {
            SimulationHost host = CreateHost();
            host.Schedule(0, Transfer(1, new ResourceTransfer(source, target, units)));

            Assert.That(host.ProcessCurrentMinute().Single().Error, Is.EqualTo(error));

            AssertWorld(host, 0, 10, 0, 0);
            Assert.That(host.CaptureJournal(), Is.Empty);
        }

        [Test]
        public void DeliberateFailureInSecondLegRollsBackFirstLegAndLaterCommandsStillRun()
        {
            SimulationHost host = CreateHost();
            host.Schedule(0, Transfer(1, new ResourceTransfer(1, 2, 6), new ResourceTransfer(2, 3, 6)));
            host.Schedule(0, Transfer(2, new ResourceTransfer(1, 2, 8)));

            var results = host.ProcessCurrentMinute();

            Assert.That(results.Select(result => result.Error), Is.EqualTo(new[] { CommandError.CapacityExceeded, CommandError.None }));
            Assert.That(results.Select(result => result.Revision), Is.EqualTo(new long[] { 0, 1 }));
            AssertWorld(host, 1, 2, 8, 0);
            Assert.That(host.CaptureJournal().Single().CommandId, Is.EqualTo(2));
        }

        [Test]
        public void SuccessfulBatchUsesStagedValuesAndPublishesOneRevisionWithIndependentSnapshots()
        {
            SimulationHost host = CreateHost();
            WorldSnapshot before = host.CaptureSnapshot();
            var emptyJournal = host.CaptureJournal();
            var transfers = new[] { new ResourceTransfer(1, 2, 4), new ResourceTransfer(2, 3, 4) };
            host.Schedule(0, new TransferResourcesCommand(1, 7, 0, transfers));
            transfers[0] = new ResourceTransfer(1, 2, 1);

            Assert.That(host.ProcessCurrentMinute().Single().Error, Is.EqualTo(CommandError.None));

            Assert.That(before.Revision, Is.Zero);
            Assert.That(before.Resources.Select(stock => stock.Units), Is.EqualTo(new long[] { 10, 0, 0, 0, 0 }));
            Assert.That(before.Resources.Select(stock => stock.Id), Is.EqualTo(new long[] { 1, 2, 3, 4, 5 }));
            Assert.That(emptyJournal, Is.Empty);
            AssertWorld(host, 1, 6, 0, 4);
            Assert.That(host.CaptureJournal().Select(entry => (entry.CommandId, entry.Revision, entry.Transfer.TargetId)),
                Is.EqualTo(new[] { (1L, 1L, 2L), (1L, 1L, 3L) }));
        }

        [Test]
        public void InvalidEnvelopeOrPastMinuteDoesNotConsumeAnId()
        {
            SimulationHost host = CreateHost();
            host.AdvanceMinute();
            var valid = Transfer(7, new ResourceTransfer(1, 2, 1));
            var invalid = new TransferResourcesCommand(7, 0, 0, valid.Transfers);

            Assert.That(host.Schedule(1, invalid), Is.EqualTo(CommandError.InvalidCommand));
            Assert.That(host.Schedule(0, valid), Is.EqualTo(CommandError.PastMinute));
            Assert.That(host.Schedule(1, valid), Is.EqualTo(CommandError.None));
            Assert.That(host.ProcessCurrentMinute().Single().Error, Is.EqualTo(CommandError.None));
        }

        [Test]
        public void TenThousandTransfersPreserveStockAndProduceOneEventPerCommand()
        {
            const int count = 10_000;
            SimulationHost host = CreateHost();
            var forward = new[] { new ResourceTransfer(1, 2, 1) };
            var backward = new[] { new ResourceTransfer(2, 1, 1) };
            for (int id = 1; id <= count; id++)
                host.Schedule(0, new TransferResourcesCommand(id, 7, id - 1, id % 2 == 1 ? forward : backward));

            var timer = Stopwatch.StartNew();
            var results = host.ProcessCurrentMinute();
            timer.Stop();

            Assert.That(results.Count, Is.EqualTo(count));
            Assert.That(results.All(result => result.Error == CommandError.None), Is.True);
            Assert.That(host.CaptureJournal().Count, Is.EqualTo(count));
            AssertWorld(host, count, 10, 0, 0);
            TestContext.WriteLine(FormattableString.Invariant($"P01-02: {count} transfers processed in {timer.Elapsed.TotalMilliseconds:F3} ms"));
        }

        private static TransferResourcesCommand Transfer(long id, params ResourceTransfer[] legs)
            => new TransferResourcesCommand(id, 7, null, legs);

        private static SimulationHost CreateHost() => new SimulationHost(Epoch, new[]
        {
            new ResourceStock(3, 7, 1, 0, 5),
            new ResourceStock(1, 7, 1, 10, 20),
            new ResourceStock(5, 7, 2, 0, 20),
            new ResourceStock(2, 7, 1, 0, 20),
            new ResourceStock(4, 8, 1, 0, 20)
        });

        private static void AssertWorld(SimulationHost host, long revision, long first, long second, long third)
        {
            WorldSnapshot snapshot = host.CaptureSnapshot();
            Assert.That(snapshot.Revision, Is.EqualTo(revision));
            Assert.That(snapshot.Resources.Select(stock => stock.Units), Is.EqualTo(new[] { first, second, third, 0L, 0L }));
        }
    }
}
