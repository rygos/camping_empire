using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace CampingEmpire.RenderSpike.Benchmark
{
    // Linux DRM fdinfo accounting. Shared buffers may be counted for multiple clients.
    // These are driver-reported process client allocations, not exclusive physical VRAM.
    public static class DrmMemory
    {
        public readonly struct Reading
        {
            public readonly string Driver;
            public readonly string Device;
            public readonly int Clients;
            public readonly long? AllocatedBytes;
            public readonly long? ResidentBytes;

            public Reading(string driver, string device, int clients, long? allocated, long? resident)
            {
                Driver = driver;
                Device = device;
                Clients = clients;
                AllocatedBytes = allocated;
                ResidentBytes = resident;
            }
        }

        public static IReadOnlyList<Reading> Read(IEnumerable<string> fdinfo)
        {
            if (fdinfo == null)
                throw new ArgumentNullException(nameof(fdinfo));
            var clients = new Dictionary<(string Driver, string Device, string Client), (long? Allocated, long? Resident)>();
            foreach (string content in fdinfo)
            {
                if (content == null)
                    continue;
                var fields = new Dictionary<string, string>(StringComparer.Ordinal);
                foreach (string line in content.Split('\n'))
                {
                    int split = line.IndexOf(':');
                    if (split > 0)
                        fields[line.Substring(0, split).Trim()] = line.Substring(split + 1).Trim();
                }
                if (!fields.TryGetValue("drm-driver", out string driver) ||
                    !fields.TryGetValue("drm-pdev", out string device) ||
                    !fields.TryGetValue("drm-client-id", out string client) ||
                    string.IsNullOrWhiteSpace(driver) || string.IsNullOrWhiteSpace(device) ||
                    !ulong.TryParse(client, NumberStyles.None, CultureInfo.InvariantCulture, out _))
                    continue;

                var key = (driver, device, client);
                long? allocated = fields.ContainsKey("drm-total-vram")
                    ? ParseBytes(fields, "drm-total-vram") : ParseBytes(fields, "drm-memory-vram");
                long? resident = ParseBytes(fields, "drm-resident-vram");
                if (clients.TryGetValue(key, out var previous))
                {
                    allocated = Max(previous.Allocated, allocated);
                    resident = Max(previous.Resident, resident);
                }
                clients[key] = (allocated, resident);
            }

            return clients.GroupBy(k => (k.Key.Driver, k.Key.Device))
                .OrderBy(g => g.Key.Driver, StringComparer.Ordinal).ThenBy(g => g.Key.Device, StringComparer.Ordinal)
                .Select(g => new Reading(g.Key.Driver, g.Key.Device, g.Count(),
                    SumComplete(g.Select(k => k.Value.Allocated)), SumComplete(g.Select(k => k.Value.Resident))))
                .ToArray();
        }

        private static long? Max(long? first, long? second)
            => first.HasValue && second.HasValue ? Math.Max(first.Value, second.Value) : first ?? second;

        private static long? SumComplete(IEnumerable<long?> values)
        {
            long sum = 0;
            foreach (long? value in values)
            {
                if (!value.HasValue)
                    return null;
                checked { sum += value.Value; }
            }
            return sum;
        }

        private static long? ParseBytes(Dictionary<string, string> fields, string key)
        {
            if (!fields.TryGetValue(key, out string value))
                return null;
            string[] parts = value.Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length != 2 ||
                !long.TryParse(parts[0], NumberStyles.None, CultureInfo.InvariantCulture, out long amount) || amount < 0)
                return null;
            long multiplier = parts[1] == "KiB" ? 1024 : parts[1] == "MiB" ? 1048576 : parts[1] == "B" ? 1 : 0;
            return multiplier > 0 && amount <= long.MaxValue / multiplier ? amount * multiplier : (long?)null;
        }
    }
}
