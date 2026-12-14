using System;
using System.Collections.Generic;
using System.IO;

namespace CampingEmpire.Core
{
    public static class SaveLimits
    {
        public const int MaximumResources = 8192;
        public const int MaximumJournalEntries = 100000;
        public const int MaximumPendingCommands = 10000;
        public const int MaximumAcceptedCommands = 100000;
        public const int MaximumEntities = 8192;
        public const int MaximumMods = 64;
        public const int MaximumDocumentBytes = 8 * 1024 * 1024;
    }

    public readonly struct PersistedJournalEntry
    {
        public long CommandId { get; }
        public long ActorId { get; }
        public long Minute { get; }
        public long Revision { get; }
        public ResourceTransfer Transfer { get; }

        public PersistedJournalEntry(long commandId, long actorId, long minute, long revision, ResourceTransfer transfer)
        {
            if (commandId <= 0 || actorId <= 0 || minute < 0 || revision <= 0
                || transfer.SourceId <= 0 || transfer.TargetId <= 0 || transfer.Units <= 0
                || transfer.SourceId == transfer.TargetId)
                throw new InvalidDataException("A journal entry must record a positive transfer between two stocks.");

            CommandId = commandId;
            ActorId = actorId;
            Minute = minute;
            Revision = revision;
            Transfer = transfer;
        }
    }

    public readonly struct PersistedRandomStream
    {
        public RandomStreamId Id { get; }
        public ulong State { get; }

        public PersistedRandomStream(RandomStreamId id, ulong state)
        {
            if (!Enum.IsDefined(typeof(RandomStreamId), id))
                throw new InvalidDataException("Unknown random stream.");

            Id = id;
            State = state;
        }
    }

    public sealed class PersistedCommand
    {
        public long Minute { get; }
        public long Sequence { get; }
        public TransferResourcesCommand Command { get; }

        public PersistedCommand(long minute, long sequence, TransferResourcesCommand command)
        {
            if (minute < 0 || sequence <= 0)
                throw new InvalidDataException("A pending command needs a non-negative minute and a positive sequence.");
            if (command == null || command.Id <= 0 || command.ActorId <= 0 || command.ExpectedRevision < 0)
                throw new InvalidDataException("A pending command needs a positive id and actor.");

            Minute = minute;
            Sequence = sequence;
            Command = command;
        }
    }

    /// <summary>Authoritative simulation slice stored at a completed minute boundary.</summary>
    public sealed class PersistedSimulation
    {
        public DateTime ScenarioEpoch { get; }
        public long ElapsedMinutes { get; }
        public long Revision { get; }
        public long CommandSequence { get; }
        public IReadOnlyList<ResourceStock> Resources { get; }
        public IReadOnlyList<PersistedJournalEntry> Journal { get; }
        public IReadOnlyList<PersistedCommand> PendingCommands { get; }
        public IReadOnlyList<long> AcceptedCommandIds { get; }

        public PersistedSimulation(DateTime scenarioEpoch, long elapsedMinutes, long revision, long commandSequence,
            IReadOnlyList<ResourceStock> resources, IReadOnlyList<PersistedJournalEntry> journal,
            IReadOnlyList<PersistedCommand> pendingCommands, IReadOnlyList<long> acceptedCommandIds)
        {
            if (resources == null || journal == null || pendingCommands == null || acceptedCommandIds == null)
                throw new InvalidDataException("A persisted simulation needs resources, journal, commands and accepted ids.");
            if (resources.Count > SaveLimits.MaximumResources || journal.Count > SaveLimits.MaximumJournalEntries
                || pendingCommands.Count > SaveLimits.MaximumPendingCommands
                || acceptedCommandIds.Count > SaveLimits.MaximumAcceptedCommands)
                throw new InvalidDataException("A persisted simulation exceeds a collection limit.");
            if (revision < 0 || commandSequence < 0 || commandSequence > SaveLimits.MaximumAcceptedCommands
                || acceptedCommandIds.Count != commandSequence)
                throw new InvalidDataException("Command sequence and revision do not match the saved identifiers.");

            var clock = new SimClock(scenarioEpoch, elapsedMinutes);
            ScenarioEpoch = clock.ScenarioEpoch;
            ElapsedMinutes = clock.ElapsedMinutes;
            Revision = revision;
            CommandSequence = commandSequence;
            Resources = CopyResources(resources);
            Journal = CopyJournal(journal, ElapsedMinutes, revision, ResourceIds());
            PendingCommands = CopyPending(pendingCommands, commandSequence);
            AcceptedCommandIds = CopyAccepted(acceptedCommandIds, Journal, PendingCommands);
        }

        private HashSet<long> ResourceIds()
        {
            var ids = new HashSet<long>();
            foreach (ResourceStock stock in Resources)
                ids.Add(stock.Id);
            return ids;
        }

        private static IReadOnlyList<ResourceStock> CopyResources(IReadOnlyList<ResourceStock> resources)
        {
            var copy = new ResourceStock[resources.Count];
            for (int i = 0; i < resources.Count; i++)
            {
                if (i > 0 && resources[i].Id <= resources[i - 1].Id)
                    throw new InvalidDataException("Resource stocks must be sorted by unique positive IDs.");
                copy[i] = resources[i];
            }

            return Array.AsReadOnly(copy);
        }

        private static IReadOnlyList<PersistedJournalEntry> CopyJournal(IReadOnlyList<PersistedJournalEntry> journal,
            long elapsedMinutes, long revision, HashSet<long> resources)
        {
            var copy = new PersistedJournalEntry[journal.Count];
            var seenCommands = new HashSet<long>();
            long previousRevision = 0;
            long currentCommand = 0;
            long currentActor = 0;
            for (int i = 0; i < journal.Count; i++)
            {
                PersistedJournalEntry entry = journal[i];
                if (entry.Minute > elapsedMinutes || entry.Revision < previousRevision || entry.Revision > previousRevision + 1)
                    throw new InvalidDataException("Journal entries must stay within the saved minute and revision sequence.");
                if (!resources.Contains(entry.Transfer.SourceId) || !resources.Contains(entry.Transfer.TargetId))
                    throw new InvalidDataException("Journal transfer refers to an unknown stock.");
                if (entry.CommandId != currentCommand)
                {
                    if (!seenCommands.Add(entry.CommandId))
                        throw new InvalidDataException("Journal command IDs must form contiguous groups.");
                    currentCommand = entry.CommandId;
                    currentActor = entry.ActorId;
                }
                else if (entry.ActorId != currentActor)
                    throw new InvalidDataException("Journal entries of one command must share an actor.");

                previousRevision = entry.Revision;
                copy[i] = entry;
            }

            if (previousRevision != revision)
                throw new InvalidDataException("Journal revisions must cover 1..revision exactly.");

            return Array.AsReadOnly(copy);
        }

        private static IReadOnlyList<PersistedCommand> CopyPending(IReadOnlyList<PersistedCommand> pending, long commandSequence)
        {
            var copy = new PersistedCommand[pending.Count];
            var sequences = new HashSet<long>();
            var commandIds = new HashSet<long>();
            for (int i = 0; i < pending.Count; i++)
            {
                PersistedCommand command = pending[i] ?? throw new InvalidDataException("Pending command is missing.");
                if (i > 0 && (command.Minute < pending[i - 1].Minute
                    || (command.Minute == pending[i - 1].Minute && command.Sequence <= pending[i - 1].Sequence)))
                    throw new InvalidDataException("Pending commands must be sorted by minute and sequence.");
                if (command.Sequence > commandSequence || !sequences.Add(command.Sequence) || !commandIds.Add(command.Command.Id))
                    throw new InvalidDataException("Pending command identity is outside the saved sequence.");

                copy[i] = command;
            }

            return Array.AsReadOnly(copy);
        }

        private static IReadOnlyList<long> CopyAccepted(IReadOnlyList<long> accepted, IReadOnlyList<PersistedJournalEntry> journal,
            IReadOnlyList<PersistedCommand> pending)
        {
            var copy = new long[accepted.Count];
            var ids = new HashSet<long>();
            for (int i = 0; i < accepted.Count; i++)
            {
                if (accepted[i] <= 0 || (i > 0 && accepted[i] <= accepted[i - 1]) || !ids.Add(accepted[i]))
                    throw new InvalidDataException("Accepted command IDs must be positive and strictly increasing.");
                copy[i] = accepted[i];
            }

            var journalIds = new HashSet<long>();
            foreach (PersistedJournalEntry entry in journal)
            {
                if (journalIds.Add(entry.CommandId) && !ids.Contains(entry.CommandId))
                    throw new InvalidDataException("Journal command is not in the accepted ID set.");
            }

            foreach (PersistedCommand command in pending)
            {
                if (!ids.Contains(command.Command.Id) || journalIds.Contains(command.Command.Id))
                    throw new InvalidDataException("Pending command identity conflicts with the journal or accepted IDs.");
            }

            return Array.AsReadOnly(copy);
        }
    }
}
