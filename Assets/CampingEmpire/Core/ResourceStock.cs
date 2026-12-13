using System;

namespace CampingEmpire.Core
{
    public readonly struct ResourceStock
    {
        public long Id { get; }
        public long OwnerId { get; }
        public long ResourceTypeId { get; }
        public long Units { get; }
        public long Capacity { get; }

        public ResourceStock(long id, long ownerId, long resourceTypeId, long units, long capacity)
        {
            if (id <= 0) throw new ArgumentOutOfRangeException(nameof(id));
            if (ownerId <= 0) throw new ArgumentOutOfRangeException(nameof(ownerId));
            if (resourceTypeId <= 0) throw new ArgumentOutOfRangeException(nameof(resourceTypeId));
            if (capacity < 0) throw new ArgumentOutOfRangeException(nameof(capacity));
            if (units < 0 || units > capacity) throw new ArgumentOutOfRangeException(nameof(units));

            Id = id;
            OwnerId = ownerId;
            ResourceTypeId = resourceTypeId;
            Units = units;
            Capacity = capacity;
        }

        internal ResourceStock WithUnits(long units) => new ResourceStock(Id, OwnerId, ResourceTypeId, units, Capacity);
    }
}
