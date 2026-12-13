using System;

namespace CampingEmpire.Core
{
    /// <summary>World-local positive IDs. Order by numeric ID for canonical traversal.</summary>
    public sealed class EntityIdSequence
    {
        public long LastIssued { get; private set; }

        public EntityIdSequence(long lastIssued = 0)
        {
            if (lastIssued < 0)
                throw new ArgumentOutOfRangeException(nameof(lastIssued));

            LastIssued = lastIssued;
        }

        public long Next() => LastIssued = checked(LastIssued + 1);
    }
}
