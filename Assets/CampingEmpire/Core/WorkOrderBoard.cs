using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;

namespace CampingEmpire.Core
{
    public enum WorkStatus
    {
        Pending = 1,
        Claimed = 2,
        InProgress = 3,
        Completed = 4,
        Cancelled = 5
    }

    public enum WorkActorKind
    {
        Player = 1,
        Npc = 2
    }

    public sealed class WorkOrder
    {
        public string Id { get; }
        public string TargetId { get; }
        public string SkillId { get; }
        public int DurationMinutes { get; }
        public int RemainingMinutes { get; }
        public int Priority { get; }
        public WorkStatus Status { get; }
        public string ActorId { get; }
        public string ToolId { get; }
        public string MaterialId { get; }
        public int MaterialCount { get; }
        public int LeaseUntil { get; }
        public string Reason { get; }

        internal WorkOrder(string id, string targetId, string skillId, int durationMinutes, int remainingMinutes, int priority,
            WorkStatus status, string actorId, string toolId, string materialId, int materialCount, int leaseUntil, string reason)
        {
            Id = id;
            TargetId = targetId;
            SkillId = skillId;
            DurationMinutes = durationMinutes;
            RemainingMinutes = remainingMinutes;
            Priority = priority;
            Status = status;
            ActorId = actorId;
            ToolId = toolId;
            MaterialId = materialId;
            MaterialCount = materialCount;
            LeaseUntil = leaseUntil;
            Reason = reason;
        }
    }

    public sealed class WorkResult
    {
        public string OrderId { get; }
        public string TargetId { get; }

        internal WorkResult(string orderId, string targetId)
        {
            OrderId = orderId;
            TargetId = targetId;
        }
    }

    /// <summary>
    /// One claim per order and per actor. Progress survives release, lease expiry and a mid-work save.
    /// Completion emits one result. The board does not post and does not draw a random number.
    /// </summary>
    public sealed class WorkOrderBoard
    {
        public const int LeaseMinutes = 120;
        private const int SaveVersion = 1;

        private readonly Dictionary<string, Actor> actors = new Dictionary<string, Actor>(StringComparer.Ordinal);
        private readonly HashSet<string> tools = new HashSet<string>(StringComparer.Ordinal);
        private readonly Dictionary<string, int> stock = new Dictionary<string, int>(StringComparer.Ordinal);
        private readonly Dictionary<string, int> reservedMaterial = new Dictionary<string, int>(StringComparer.Ordinal);
        private readonly Dictionary<string, string> reservedTool = new Dictionary<string, string>(StringComparer.Ordinal);
        private readonly Dictionary<string, Job> jobs = new Dictionary<string, Job>(StringComparer.Ordinal);
        private readonly Dictionary<string, string> activeByActor = new Dictionary<string, string>(StringComparer.Ordinal);
        private readonly List<WorkResult> results = new List<WorkResult>();
        private bool paused;
        private int clock;

        public bool Paused => paused;

        public int Clock => clock;

        public IReadOnlyList<WorkResult> Results
        {
            get { return results.ToArray(); }
        }

        public static WorkOrderBoard Open() => new WorkOrderBoard();

        public void AddActor(string id, WorkActorKind kind, string skillId)
        {
            if (id == null)
                throw new ArgumentNullException(nameof(id));
            if (skillId == null)
                throw new ArgumentNullException(nameof(skillId));
            RequireToken(id, "Actor ids must use lowercase letters, digits, '.', '_' or '-'.");
            RequireToken(skillId, "Skill ids must use lowercase letters, digits, '.', '_' or '-'.");
            if (kind != WorkActorKind.Player && kind != WorkActorKind.Npc)
                throw new InvalidDataException("Unknown actor kind.");
            if (actors.ContainsKey(id))
                throw new InvalidDataException("Actor id is already used.");
            actors.Add(id, new Actor(id, kind, skillId));
        }

        public void AddTool(string id)
        {
            if (id == null)
                throw new ArgumentNullException(nameof(id));
            RequireToken(id, "Tool ids must use lowercase letters, digits, '.', '_' or '-'.");
            if (!tools.Add(id))
                throw new InvalidDataException("Tool id is already used.");
        }

        public void AddMaterial(string id, int count)
        {
            if (id == null)
                throw new ArgumentNullException(nameof(id));
            RequireToken(id, "Material ids must use lowercase letters, digits, '.', '_' or '-'.");
            if (count < 0)
                throw new InvalidDataException("Material stock cannot be negative.");
            if (stock.ContainsKey(id))
                throw new InvalidDataException("Material id is already used.");
            stock.Add(id, count);
            reservedMaterial.Add(id, 0);
        }

        public int Stock(string id)
        {
            if (id == null)
                throw new ArgumentNullException(nameof(id));
            if (!stock.TryGetValue(id, out int count))
                throw new InvalidDataException("Unknown material.");
            return count;
        }

        public WorkOrder Generate(string orderId, string targetId, string skillId, int durationMinutes, string toolId,
            string materialId, int materialCount, int priority)
        {
            if (orderId == null)
                throw new ArgumentNullException(nameof(orderId));
            if (targetId == null)
                throw new ArgumentNullException(nameof(targetId));
            if (skillId == null)
                throw new ArgumentNullException(nameof(skillId));
            if (toolId == null)
                throw new ArgumentNullException(nameof(toolId));
            if (materialId == null)
                throw new ArgumentNullException(nameof(materialId));
            RequireToken(orderId, "Order ids must use lowercase letters, digits, '.', '_' or '-'.");
            RequireToken(targetId, "Target ids must use lowercase letters, digits, '.', '_' or '-'.");
            RequireToken(skillId, "Skill ids must use lowercase letters, digits, '.', '_' or '-'.");
            RequireToken(toolId, "Tool ids must use lowercase letters, digits, '.', '_' or '-'.");
            RequireToken(materialId, "Material ids must use lowercase letters, digits, '.', '_' or '-'.");
            if (jobs.ContainsKey(orderId))
                throw new InvalidDataException("Order id is already used.");
            if (durationMinutes <= 0)
                throw new InvalidDataException("Work duration must be positive.");
            if (priority < 0)
                throw new InvalidDataException("Priority cannot be negative.");
            if (materialCount <= 0)
                throw new InvalidDataException("Material need must be positive.");
            if (!tools.Contains(toolId))
                throw new InvalidDataException("Unknown tool.");
            if (!stock.ContainsKey(materialId))
                throw new InvalidDataException("Unknown material.");
            foreach (Job existing in jobs.Values)
            {
                if (!string.Equals(existing.TargetId, targetId, StringComparison.Ordinal))
                    continue;
                if (existing.Status == WorkStatus.Pending || existing.Status == WorkStatus.Claimed
                    || existing.Status == WorkStatus.InProgress)
                    throw new InvalidDataException("Work target already has an order.");
            }

            var job = new Job(orderId, targetId, skillId, durationMinutes, priority, toolId, materialId, materialCount);
            jobs.Add(orderId, job);
            return Copy(job);
        }

        public IReadOnlyList<WorkOrder> ByPriority()
        {
            var open = new List<Job>();
            foreach (Job job in jobs.Values)
            {
                if (job.Status == WorkStatus.Pending)
                    open.Add(job);
            }

            open.Sort(ComparePending);
            var copy = new WorkOrder[open.Count];
            for (int i = 0; i < open.Count; i++)
                copy[i] = Copy(open[i]);
            return copy;
        }

        public WorkOrder Claim(string orderId, string actorId)
        {
            if (actorId == null)
                throw new ArgumentNullException(nameof(actorId));
            Job job = RequireJob(orderId);
            if (!actors.TryGetValue(actorId, out Actor actor))
                throw new InvalidDataException("Unknown actor.");
            // The loser of the race hears that the order is taken, before the actor's own limit.
            if (job.Status == WorkStatus.Completed)
                throw new InvalidDataException("Order is already complete.");
            if (job.Status == WorkStatus.Cancelled)
                throw new InvalidDataException("Order was cancelled.");
            if (job.Status == WorkStatus.Claimed || job.Status == WorkStatus.InProgress)
                throw new InvalidDataException("Order is already claimed.");
            if (activeByActor.ContainsKey(actorId))
                throw new InvalidDataException("Actor already has a claim.");
            if (!string.Equals(actor.SkillId, job.SkillId, StringComparison.Ordinal))
                throw new InvalidDataException("Actor lacks the skill.");
            if (reservedTool.ContainsKey(job.ToolId))
                throw new InvalidDataException("Tool is reserved.");
            int available = stock[job.MaterialId] - reservedMaterial[job.MaterialId];
            if (available < job.MaterialCount)
                throw new InvalidDataException("Material is short.");

            job.Status = WorkStatus.Claimed;
            job.ActorId = actorId;
            job.LeaseUntil = checked(clock + LeaseMinutes);
            reservedTool.Add(job.ToolId, job.Id);
            reservedMaterial[job.MaterialId] += job.MaterialCount;
            activeByActor.Add(actorId, job.Id);
            return Copy(job);
        }

        public WorkOrder Start(string orderId)
        {
            Job job = RequireJob(orderId);
            if (paused)
                throw new InvalidDataException("Work is paused.");
            if (job.Status == WorkStatus.Completed)
                throw new InvalidDataException("Order is already complete.");
            if (job.Status == WorkStatus.Cancelled)
                throw new InvalidDataException("Order was cancelled.");
            if (job.Status == WorkStatus.Pending)
                throw new InvalidDataException("Order is not claimed.");
            if (job.Status == WorkStatus.InProgress)
                throw new InvalidDataException("Order is already started.");
            job.Status = WorkStatus.InProgress;
            return Copy(job);
        }

        public void Tick(int minutes)
        {
            if (minutes < 0)
                throw new InvalidDataException("Work minutes cannot be negative.");
            if (paused)
                throw new InvalidDataException("Work is paused.");
            if (minutes == 0)
                return;

            clock = checked(clock + minutes);
            var active = new List<Job>();
            foreach (Job job in jobs.Values)
            {
                if (job.Status == WorkStatus.InProgress)
                    active.Add(job);
            }

            active.Sort(CompareId);
            for (int i = 0; i < active.Count; i++)
            {
                Job job = active[i];
                int worked = minutes;
                if (worked > job.Remaining)
                    worked = job.Remaining;
                job.Remaining -= worked;
                if (job.Remaining == 0)
                    Finish(job);
            }

            var due = new List<Job>();
            foreach (Job job in jobs.Values)
            {
                if ((job.Status == WorkStatus.Claimed || job.Status == WorkStatus.InProgress) && job.LeaseUntil <= clock)
                    due.Add(job);
            }

            due.Sort(CompareId);
            for (int i = 0; i < due.Count; i++)
                ReturnToPending(due[i]);
        }

        public void Pause() => paused = true;

        public void Resume() => paused = false;

        public WorkOrder Release(string orderId)
        {
            Job job = RequireOpenClaim(orderId);
            ReturnToPending(job);
            return Copy(job);
        }

        public WorkOrder Cancel(string orderId, string reason)
        {
            if (reason == null)
                throw new ArgumentNullException(nameof(reason));
            if (reason.Length == 0 || reason.IndexOf(' ') >= 0)
                throw new InvalidDataException("Cancel needs a reason.");
            Job job = RequireOpenClaim(orderId);
            ReturnToPending(job);
            job.Status = WorkStatus.Cancelled;
            job.Reason = reason;
            return Copy(job);
        }

        public WorkOrder Find(string orderId) => Copy(RequireJob(orderId));

        public string Save()
        {
            var builder = new StringBuilder();
            builder.Append(SaveVersion.ToString(CultureInfo.InvariantCulture)).Append('\n');
            builder.Append("paused ").Append(paused ? "1" : "0").Append('\n');
            builder.Append("clock ").Append(clock.ToString(CultureInfo.InvariantCulture)).Append('\n');
            WriteActors(builder);
            WriteTools(builder);
            WriteMaterials(builder);
            WriteOrders(builder);
            return builder.ToString();
        }

        public static WorkOrderBoard Load(string text)
        {
            if (text == null)
                throw new ArgumentNullException(nameof(text));
            var board = new WorkOrderBoard();
            var reader = new StringReader(text);
            if (Read(reader) != SaveVersion.ToString(CultureInfo.InvariantCulture))
                throw new InvalidDataException("Work save is unreadable.");
            string pausedLine = Read(reader);
            if (pausedLine == "paused 1")
                board.paused = true;
            else if (pausedLine == "paused 0")
                board.paused = false;
            else
                throw new InvalidDataException("Work save is unreadable.");
            string clockLine = Read(reader);
            if (!clockLine.StartsWith("clock ", StringComparison.Ordinal))
                throw new InvalidDataException("Work save is unreadable.");
            board.clock = ParseCount(clockLine.Substring("clock ".Length));
            if (board.clock < 0)
                throw new InvalidDataException("Work save is unreadable.");

            ReadActors(reader, board);
            ReadTools(reader, board);
            ReadMaterials(reader, board);
            ReadOrders(reader, board);
            if (reader.ReadLine() != null)
                throw new InvalidDataException("Work save is unreadable.");
            board.RebuildHolds();
            return board;
        }

        private void Finish(Job job)
        {
            if (job.Emitted)
                return;
            ReleaseHold(job);
            stock[job.MaterialId] -= job.MaterialCount;
            if (job.ActorId != null)
                activeByActor.Remove(job.ActorId);
            job.ActorId = null;
            job.LeaseUntil = -1;
            job.Status = WorkStatus.Completed;
            job.Emitted = true;
            results.Add(new WorkResult(job.Id, job.TargetId));
        }

        private void ReturnToPending(Job job)
        {
            ReleaseHold(job);
            if (job.ActorId != null)
                activeByActor.Remove(job.ActorId);
            job.ActorId = null;
            job.LeaseUntil = -1;
            job.Status = WorkStatus.Pending;
        }

        private void ReleaseHold(Job job)
        {
            reservedTool.Remove(job.ToolId);
            reservedMaterial[job.MaterialId] -= job.MaterialCount;
        }

        private Job RequireOpenClaim(string orderId)
        {
            Job job = RequireJob(orderId);
            if (job.Status == WorkStatus.Completed)
                throw new InvalidDataException("Order is already complete.");
            if (job.Status == WorkStatus.Cancelled)
                throw new InvalidDataException("Order was cancelled.");
            if (job.Status != WorkStatus.Claimed && job.Status != WorkStatus.InProgress)
                throw new InvalidDataException("Order is not claimed.");
            return job;
        }

        private Job RequireJob(string orderId)
        {
            if (orderId == null)
                throw new ArgumentNullException(nameof(orderId));
            RequireToken(orderId, "Order ids must use lowercase letters, digits, '.', '_' or '-'.");
            if (!jobs.TryGetValue(orderId, out Job job))
                throw new InvalidDataException("Unknown order.");
            return job;
        }

        private void RebuildHolds()
        {
            var emitted = new List<Job>();
            foreach (Job job in jobs.Values)
            {
                if (job.Status != WorkStatus.Claimed && job.Status != WorkStatus.InProgress)
                    continue;
                if (job.ActorId == null || !actors.ContainsKey(job.ActorId) || activeByActor.ContainsKey(job.ActorId))
                    throw new InvalidDataException("Work save is unreadable.");
                if (reservedTool.ContainsKey(job.ToolId))
                    throw new InvalidDataException("Work save is unreadable.");
                int available = stock[job.MaterialId] - reservedMaterial[job.MaterialId];
                if (available < job.MaterialCount)
                    throw new InvalidDataException("Work save is unreadable.");
                reservedTool.Add(job.ToolId, job.Id);
                reservedMaterial[job.MaterialId] += job.MaterialCount;
                activeByActor.Add(job.ActorId, job.Id);
            }

            foreach (Job job in jobs.Values)
            {
                if (job.Emitted)
                    emitted.Add(job);
            }

            emitted.Sort(CompareId);
            for (int i = 0; i < emitted.Count; i++)
                results.Add(new WorkResult(emitted[i].Id, emitted[i].TargetId));
        }

        private void WriteActors(StringBuilder builder)
        {
            var ids = SortedKeys(actors);
            builder.Append("actors ").Append(ids.Count.ToString(CultureInfo.InvariantCulture)).Append('\n');
            for (int i = 0; i < ids.Count; i++)
            {
                Actor actor = actors[ids[i]];
                builder.Append(actor.Id).Append(' ').Append(((int)actor.Kind).ToString(CultureInfo.InvariantCulture));
                builder.Append(' ').Append(actor.SkillId).Append('\n');
            }
        }

        private void WriteTools(StringBuilder builder)
        {
            var ids = new List<string>(tools);
            ids.Sort(StringComparer.Ordinal);
            builder.Append("tools ").Append(ids.Count.ToString(CultureInfo.InvariantCulture)).Append('\n');
            for (int i = 0; i < ids.Count; i++)
                builder.Append(ids[i]).Append('\n');
        }

        private void WriteMaterials(StringBuilder builder)
        {
            var ids = SortedKeys(stock);
            builder.Append("materials ").Append(ids.Count.ToString(CultureInfo.InvariantCulture)).Append('\n');
            for (int i = 0; i < ids.Count; i++)
            {
                builder.Append(ids[i]).Append(' ').Append(stock[ids[i]].ToString(CultureInfo.InvariantCulture));
                builder.Append('\n');
            }
        }

        private void WriteOrders(StringBuilder builder)
        {
            var ids = SortedKeys(jobs);
            builder.Append("orders ").Append(ids.Count.ToString(CultureInfo.InvariantCulture)).Append('\n');
            for (int i = 0; i < ids.Count; i++)
            {
                Job job = jobs[ids[i]];
                builder.Append(job.Id).Append(' ').Append(job.TargetId).Append(' ').Append(job.SkillId).Append(' ');
                builder.Append(job.Duration.ToString(CultureInfo.InvariantCulture)).Append(' ');
                builder.Append(job.Remaining.ToString(CultureInfo.InvariantCulture)).Append(' ');
                builder.Append(job.Priority.ToString(CultureInfo.InvariantCulture)).Append(' ');
                builder.Append(((int)job.Status).ToString(CultureInfo.InvariantCulture)).Append(' ');
                builder.Append(job.ActorId ?? "-").Append(' ').Append(job.ToolId).Append(' ').Append(job.MaterialId);
                builder.Append(' ').Append(job.MaterialCount.ToString(CultureInfo.InvariantCulture)).Append(' ');
                builder.Append(job.LeaseUntil.ToString(CultureInfo.InvariantCulture)).Append(' ');
                builder.Append(job.Emitted ? "1" : "0").Append(' ').Append(job.Reason ?? "-").Append('\n');
            }
        }

        private static void ReadActors(StringReader reader, WorkOrderBoard board)
        {
            int count = ReadCount(reader, "actors");
            for (int i = 0; i < count; i++)
            {
                string[] parts = Split(Read(reader), 3);
                if (!int.TryParse(parts[1], NumberStyles.None, CultureInfo.InvariantCulture, out int kindValue))
                    throw new InvalidDataException("Work save is unreadable.");
                var kind = (WorkActorKind)kindValue;
                board.AddActor(parts[0], kind, parts[2]);
            }
        }

        private static void ReadTools(StringReader reader, WorkOrderBoard board)
        {
            int count = ReadCount(reader, "tools");
            for (int i = 0; i < count; i++)
                board.AddTool(Read(reader));
        }

        private static void ReadMaterials(StringReader reader, WorkOrderBoard board)
        {
            int count = ReadCount(reader, "materials");
            for (int i = 0; i < count; i++)
            {
                string[] parts = Split(Read(reader), 2);
                board.AddMaterial(parts[0], ParseCount(parts[1]));
            }
        }

        private static void ReadOrders(StringReader reader, WorkOrderBoard board)
        {
            int count = ReadCount(reader, "orders");
            for (int i = 0; i < count; i++)
            {
                string line = Read(reader);
                string[] parts = Split(line, 14);
                int duration = ParseCount(parts[3]);
                int remaining = ParseCount(parts[4]);
                int priority = ParseCount(parts[5]);
                if (!int.TryParse(parts[6], NumberStyles.None, CultureInfo.InvariantCulture, out int statusValue))
                    throw new InvalidDataException("Work save is unreadable.");
                var status = (WorkStatus)statusValue;
                if (status < WorkStatus.Pending || status > WorkStatus.Cancelled)
                    throw new InvalidDataException("Work save is unreadable.");
                int need = ParseCount(parts[10]);
                if (!int.TryParse(parts[11], NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out int lease))
                    throw new InvalidDataException("Work save is unreadable.");
                bool emitted = parts[12] == "1";
                if (parts[12] != "0" && parts[12] != "1")
                    throw new InvalidDataException("Work save is unreadable.");
                string actorId = parts[7] == "-" ? null : parts[7];
                string reason = parts[13] == "-" ? null : parts[13];
                if (duration <= 0 || remaining < 0 || remaining > duration || priority < 0 || need <= 0)
                    throw new InvalidDataException("Work save is unreadable.");
                if (emitted != (status == WorkStatus.Completed) || (status == WorkStatus.Completed && remaining != 0))
                    throw new InvalidDataException("Work save is unreadable.");
                if (status == WorkStatus.Claimed || status == WorkStatus.InProgress)
                {
                    if (actorId == null || lease < 0 || remaining == 0)
                        throw new InvalidDataException("Work save is unreadable.");
                }
                else if (actorId != null || lease != -1)
                {
                    throw new InvalidDataException("Work save is unreadable.");
                }

                if (status == WorkStatus.Cancelled && reason == null)
                    throw new InvalidDataException("Work save is unreadable.");
                board.Generate(parts[0], parts[1], parts[2], duration, parts[8], parts[9], need, priority);
                Job job = board.jobs[parts[0]];
                job.Remaining = remaining;
                job.Status = status;
                job.ActorId = actorId;
                job.LeaseUntil = lease;
                job.Emitted = emitted;
                job.Reason = reason;
            }
        }

        private static List<string> SortedKeys<T>(Dictionary<string, T> values)
        {
            var ids = new List<string>(values.Keys);
            ids.Sort(StringComparer.Ordinal);
            return ids;
        }

        private static int ReadCount(StringReader reader, string name)
        {
            string line = Read(reader);
            string prefix = name + " ";
            if (!line.StartsWith(prefix, StringComparison.Ordinal))
                throw new InvalidDataException("Work save is unreadable.");
            return ParseCount(line.Substring(prefix.Length));
        }

        private static int ParseCount(string text)
        {
            if (!int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out int value))
                throw new InvalidDataException("Work save is unreadable.");
            return value;
        }

        private static string Read(StringReader reader)
        {
            string line = reader.ReadLine();
            if (line == null)
                throw new InvalidDataException("Work save is unreadable.");
            return line;
        }

        private static string[] Split(string line, int count)
        {
            string[] parts = line.Split(new[] { ' ' }, StringSplitOptions.None);
            if (parts.Length != count)
                throw new InvalidDataException("Work save is unreadable.");
            return parts;
        }

        private static void RequireToken(string id, string message)
        {
            if (!ModIdentity.IsValidId(id))
                throw new InvalidDataException(message);
        }

        private static int ComparePending(Job left, Job right)
        {
            int byPriority = right.Priority.CompareTo(left.Priority);
            if (byPriority != 0)
                return byPriority;
            return string.CompareOrdinal(left.Id, right.Id);
        }

        private static int CompareId(Job left, Job right) => string.CompareOrdinal(left.Id, right.Id);

        private static WorkOrder Copy(Job job) =>
            new WorkOrder(job.Id, job.TargetId, job.SkillId, job.Duration, job.Remaining, job.Priority, job.Status,
                job.ActorId, job.ToolId, job.MaterialId, job.MaterialCount, job.LeaseUntil, job.Reason);

        private sealed class Actor
        {
            public string Id { get; }
            public WorkActorKind Kind { get; }
            public string SkillId { get; }

            public Actor(string id, WorkActorKind kind, string skillId)
            {
                Id = id;
                Kind = kind;
                SkillId = skillId;
            }
        }

        private sealed class Job
        {
            public string Id { get; }
            public string TargetId { get; }
            public string SkillId { get; }
            public int Duration { get; }
            public int Remaining { get; set; }
            public int Priority { get; }
            public WorkStatus Status { get; set; }
            public string ActorId { get; set; }
            public string ToolId { get; }
            public string MaterialId { get; }
            public int MaterialCount { get; }
            public int LeaseUntil { get; set; }
            public bool Emitted { get; set; }
            public string Reason { get; set; }

            public Job(string id, string targetId, string skillId, int duration, int priority, string toolId, string materialId,
                int materialCount)
            {
                Id = id;
                TargetId = targetId;
                SkillId = skillId;
                Duration = duration;
                Remaining = duration;
                Priority = priority;
                Status = WorkStatus.Pending;
                ToolId = toolId;
                MaterialId = materialId;
                MaterialCount = materialCount;
                LeaseUntil = -1;
            }
        }
    }
}
