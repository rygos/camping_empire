using System;
using System.Collections.Generic;

namespace CampingEmpire.Core
{
    internal sealed class CommandQueue
    {
        private readonly SortedSet<ScheduledCommand> pending = new SortedSet<ScheduledCommand>();
        private readonly HashSet<long> acceptedIds = new HashSet<long>();
        private long sequence;

        internal long Sequence => sequence;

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

        internal long[] CaptureAcceptedIds()
        {
            var ids = new long[acceptedIds.Count];
            acceptedIds.CopyTo(ids);
            Array.Sort(ids);
            return ids;
        }

        internal PersistedCommand[] CapturePending()
        {
            var commands = new PersistedCommand[pending.Count];
            int index = 0;
            foreach (ScheduledCommand scheduled in pending)
            {
                if (!(scheduled.Command is TransferResourcesCommand transfer))
                    throw new InvalidOperationException("Only resource transfers can be persisted.");

                commands[index++] = new PersistedCommand(scheduled.Minute, scheduled.Sequence, transfer);
            }

            return commands;
        }

        internal void Restore(PersistedSimulation state)
        {
            if (sequence != 0 || acceptedIds.Count != 0 || pending.Count != 0)
                throw new InvalidOperationException("Command queue restore requires an empty queue.");

            sequence = state.CommandSequence;
            foreach (long id in state.AcceptedCommandIds)
                acceptedIds.Add(id);
            foreach (PersistedCommand command in state.PendingCommands)
                pending.Add(new ScheduledCommand(command.Minute, command.Sequence, command.Command));
        }

        private readonly struct ScheduledCommand : IComparable<ScheduledCommand>
        {
            public long Minute { get; }
            internal long Sequence { get; }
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
