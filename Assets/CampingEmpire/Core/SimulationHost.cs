using System;
using System.Collections.Generic;
using System.Linq;

namespace CampingEmpire.Core
{
    /// <summary>Single-threaded authority for the command phase of a simulation minute.</summary>
    public sealed class SimulationHost
    {
        private readonly SimClock clock;
        private readonly CommandQueue commands = new CommandQueue();
        private readonly SortedDictionary<long, ResourceStock> resources = new SortedDictionary<long, ResourceStock>();
        private readonly List<ResourceTransferred> journal = new List<ResourceTransferred>();
        private long revision;

        public long ElapsedMinutes => clock.ElapsedMinutes;

        public SimulationHost(DateTime scenarioEpoch, IEnumerable<ResourceStock> initialResources)
        {
            clock = new SimClock(scenarioEpoch);
            if (initialResources == null) throw new ArgumentNullException(nameof(initialResources));

            foreach (ResourceStock stock in initialResources)
            {
                if (stock.Id <= 0 || resources.ContainsKey(stock.Id))
                    throw new ArgumentException("Resource IDs must be positive and unique.", nameof(initialResources));

                resources.Add(stock.Id, stock);
            }
        }

        public void AdvanceMinute() => clock.AdvanceMinute();

        public CommandError Schedule(long minute, SimulationCommand command)
        {
            if (command == null || command.Id <= 0 || command.ActorId <= 0 || command.ExpectedRevision < 0)
                return CommandError.InvalidCommand;

            return commands.Schedule(minute, ElapsedMinutes, command);
        }

        public IReadOnlyList<CommandResult> ProcessCurrentMinute()
        {
            if (!commands.TryTakeDue(ElapsedMinutes, out SimulationCommand command))
                return Array.Empty<CommandResult>();

            var results = new List<CommandResult>();
            do
            {
                CommandError error = Execute(command);
                results.Add(new CommandResult(command.Id, revision, error));
            }
            while (commands.TryTakeDue(ElapsedMinutes, out command));

            return results.AsReadOnly();
        }

        public WorldSnapshot CaptureSnapshot() => new WorldSnapshot(clock, revision, resources.Values.ToArray());

        public IReadOnlyList<ResourceTransferred> CaptureJournal() => Array.AsReadOnly(journal.ToArray());

        public PersistedSimulation CapturePersisted()
        {
            var entries = new PersistedJournalEntry[journal.Count];
            for (int i = 0; i < journal.Count; i++)
            {
                ResourceTransferred entry = journal[i];
                entries[i] = new PersistedJournalEntry(entry.CommandId, entry.ActorId, entry.Minute, entry.Revision, entry.Transfer);
            }

            return new PersistedSimulation(clock.ScenarioEpoch, clock.ElapsedMinutes, revision, commands.Sequence,
                resources.Values.ToArray(), entries, commands.CapturePending(), commands.CaptureAcceptedIds());
        }

        public static SimulationHost Restore(PersistedSimulation state)
        {
            if (state == null) throw new ArgumentNullException(nameof(state));
            return new SimulationHost(state);
        }

        private SimulationHost(PersistedSimulation state)
        {
            clock = new SimClock(state.ScenarioEpoch, state.ElapsedMinutes);
            revision = state.Revision;
            foreach (ResourceStock stock in state.Resources)
                resources.Add(stock.Id, stock);
            if (state.Journal.Count > 0)
                journal.Capacity = state.Journal.Count;
            foreach (PersistedJournalEntry entry in state.Journal)
                journal.Add(ResourceTransferred.Restore(entry));
            commands.Restore(state);
        }

        private CommandError Execute(SimulationCommand command)
        {
            if (command.ExpectedRevision.HasValue && command.ExpectedRevision.Value != revision)
                return CommandError.StaleRevision;
            if (!(command is TransferResourcesCommand transferCommand))
                return CommandError.UnsupportedCommand;
            if (transferCommand.Transfers.Count == 0)
                return CommandError.InvalidTransfer;

            var staged = new Dictionary<long, ResourceStock>();
            foreach (ResourceTransfer transfer in transferCommand.Transfers)
            {
                CommandError error = StageTransfer(transferCommand.ActorId, transfer, staged);
                if (error != CommandError.None)
                    return error;
            }

            Commit(transferCommand, staged);
            return CommandError.None;
        }

        private CommandError StageTransfer(long actorId, ResourceTransfer transfer, Dictionary<long, ResourceStock> staged)
        {
            if (transfer.Units <= 0 || transfer.SourceId == transfer.TargetId)
                return CommandError.InvalidTransfer;
            if (!ReadStock(transfer.SourceId, staged, out ResourceStock source)
                || !ReadStock(transfer.TargetId, staged, out ResourceStock target))
                return CommandError.UnknownResource;
            if (source.OwnerId != actorId || target.OwnerId != actorId)
                return CommandError.AccessDenied;
            if (source.ResourceTypeId != target.ResourceTypeId)
                return CommandError.IncompatibleResources;
            if (source.Units < transfer.Units)
                return CommandError.InsufficientStock;
            if (target.Capacity - target.Units < transfer.Units)
                return CommandError.CapacityExceeded;

            staged[source.Id] = source.WithUnits(source.Units - transfer.Units);
            staged[target.Id] = target.WithUnits(target.Units + transfer.Units);
            return CommandError.None;
        }

        private bool ReadStock(long id, Dictionary<long, ResourceStock> staged, out ResourceStock stock)
            => staged.TryGetValue(id, out stock) || resources.TryGetValue(id, out stock);

        private void Commit(TransferResourcesCommand command, Dictionary<long, ResourceStock> staged)
        {
            // Reserve journal space before changing authoritative stock. Every staged key already exists.
            long nextRevision = checked(revision + 1);
            int requiredEvents = checked(journal.Count + command.Transfers.Count);
            if (journal.Capacity < requiredEvents)
                journal.Capacity = (int)Math.Max(requiredEvents, Math.Min(int.MaxValue, journal.Capacity * 2L));

            foreach (var change in staged)
                resources[change.Key] = change.Value;

            for (int i = 0; i < command.Transfers.Count; i++)
                journal.Add(new ResourceTransferred(command, command.Transfers[i], ElapsedMinutes, nextRevision));

            revision = nextRevision;
        }
    }
}
