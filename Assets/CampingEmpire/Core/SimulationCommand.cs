using System;
using System.Collections.Generic;
using System.Linq;

namespace CampingEmpire.Core
{
    public enum CommandError
    {
        None = 0,
        InvalidCommand = 1,
        DuplicateCommand = 2,
        PastMinute = 3,
        StaleRevision = 4,
        UnsupportedCommand = 5,
        InvalidTransfer = 6,
        UnknownResource = 7,
        AccessDenied = 8,
        IncompatibleResources = 9,
        InsufficientStock = 10,
        CapacityExceeded = 11
    }

    public readonly struct CommandResult
    {
        public long CommandId { get; }
        public long Revision { get; }
        public CommandError Error { get; }

        internal CommandResult(long commandId, long revision, CommandError error)
        {
            CommandId = commandId;
            Revision = revision;
            Error = error;
        }
    }

    public abstract class SimulationCommand
    {
        public long Id { get; }
        public long ActorId { get; }
        public long? ExpectedRevision { get; }

        protected SimulationCommand(long id, long actorId, long? expectedRevision)
        {
            Id = id;
            ActorId = actorId;
            ExpectedRevision = expectedRevision;
        }
    }

    public readonly struct ResourceTransfer
    {
        public long SourceId { get; }
        public long TargetId { get; }
        public long Units { get; }

        public ResourceTransfer(long sourceId, long targetId, long units)
        {
            SourceId = sourceId;
            TargetId = targetId;
            Units = units;
        }
    }

    public sealed class TransferResourcesCommand : SimulationCommand
    {
        public IReadOnlyList<ResourceTransfer> Transfers { get; }

        public TransferResourcesCommand(long id, long actorId, long? expectedRevision, IEnumerable<ResourceTransfer> transfers)
            : base(id, actorId, expectedRevision)
        {
            Transfers = Array.AsReadOnly((transfers ?? throw new ArgumentNullException(nameof(transfers))).ToArray());
        }
    }
}
