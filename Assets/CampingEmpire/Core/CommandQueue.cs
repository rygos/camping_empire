using System;
using System.Collections.Generic;

namespace CampingEmpire.Core
{
    internal sealed class CommandQueue
    {
        private readonly SortedSet<ScheduledCommand> pending = new SortedSet<ScheduledCommand>();
        private readonly HashSet<long> acceptedIds = new HashSet<long>();
        private long sequence;

        public CommandError Schedule(long minute, long currentMinute, SimulationCommand command)
        {
            if (acceptedIds.Contains(command.Id))
                return CommandError.DuplicateCommand;
            if (minute < currentMinute)
                return CommandError.PastMinute;

            long nextSequence = checked(sequence + 1);
            pending.Add(new ScheduledCommand(minute, nextSequence, command));
            acceptedIds.Add(command.Id);
            sequence = nextSequence;
            return CommandError.None;
        }

        public bool TryTakeDue(long minute, out SimulationCommand command)
        {
            if (pending.Count > 0)
            {
                ScheduledCommand first = pending.Min;
                if (first.Minute <= minute)
                {
                    pending.Remove(first);
                    command = first.Command;
                    return true;
                }
            }

            command = null;
            return false;
        }

        private readonly struct ScheduledCommand : IComparable<ScheduledCommand>
        {
            public long Minute { get; }
            private long Sequence { get; }
            public SimulationCommand Command { get; }

            public ScheduledCommand(long minute, long sequence, SimulationCommand command)
            {
                Minute = minute;
                Sequence = sequence;
                Command = command;
            }

            public int CompareTo(ScheduledCommand other)
            {
                int minuteOrder = Minute.CompareTo(other.Minute);
                return minuteOrder == 0 ? Sequence.CompareTo(other.Sequence) : minuteOrder;
            }
        }
    }
}
