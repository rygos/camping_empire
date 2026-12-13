using System;
using System.Collections.Generic;

namespace CampingEmpire.Core
{
    public sealed class WorldSnapshot
    {
        public DateTime ScenarioEpoch { get; }
        public long ElapsedMinutes { get; }
        public long Revision { get; }
        public IReadOnlyList<ResourceStock> Resources { get; }

        internal WorldSnapshot(SimClock clock, long revision, ResourceStock[] resources)
        {
            ScenarioEpoch = clock.ScenarioEpoch;
            ElapsedMinutes = clock.ElapsedMinutes;
            Revision = revision;
            Resources = Array.AsReadOnly(resources);
        }
    }

    public readonly struct ResourceTransferred
    {
        public long CommandId { get; }
        public long ActorId { get; }
        public long Minute { get; }
        public long Revision { get; }
        public ResourceTransfer Transfer { get; }

        internal ResourceTransferred(TransferResourcesCommand command, ResourceTransfer transfer, long minute, long revision)
        {
            CommandId = command.Id;
            ActorId = command.ActorId;
            Minute = minute;
            Revision = revision;
            Transfer = transfer;
        }
    }
}
