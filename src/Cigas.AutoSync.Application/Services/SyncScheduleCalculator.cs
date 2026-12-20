using System.Globalization;
using System.Security.Cryptography;
using System.Text;

namespace Cigas.AutoSync.Application.Services;

/// <summary>
/// Works out sync slots in Sri Lanka time. Each office gets a stable offset inside the slot
/// window so that 4,000 agents do not sync at the same second (SAD 6.3).
/// </summary>
public interface ISyncScheduleCalculator
{
    /// <summary>Next sync time of the office after <paramref name="nowLocal"/>.</summary>
    DateTimeOffset NextSyncAt(string officeId, EffectiveConfiguration configuration, DateTimeOffset nowLocal);

    /// <summary>Today's slot start times (local), sorted.</summary>
    IReadOnlyList<TimeOnly> ParseSlots(IEnumerable<string> syncTimes);
}

internal sealed class SyncScheduleCalculator(ISriLankaClock clock) : ISyncScheduleCalculator
{
    public DateTimeOffset NextSyncAt(string officeId, EffectiveConfiguration configuration, DateTimeOffset nowLocal)
    {
        IReadOnlyList<TimeOnly> slots = ParseSlots(configuration.SyncTimes);
        if (slots.Count == 0)
        {
            return nowLocal.AddMinutes(configuration.HeartbeatMinutes);
        }

        int offsetSeconds = StableOffset(officeId, configuration.SlotWindowSeconds);
        DateOnly today = DateOnly.FromDateTime(nowLocal.DateTime);

        for (int dayOffset = 0; dayOffset < 8; dayOffset++)
        {
            DateOnly day = today.AddDays(dayOffset);
            foreach (TimeOnly slot in slots)
            {
                DateTimeOffset candidate = clock.ToLocal(clock.ToUtc(day, slot)).AddSeconds(offsetSeconds);
                if (candidate > nowLocal)
                {
                    return candidate;
                }
            }
        }

        return nowLocal.AddMinutes(configuration.HeartbeatMinutes);
    }

    public IReadOnlyList<TimeOnly> ParseSlots(IEnumerable<string> syncTimes) =>
        syncTimes
            .Select(t => TimeOnly.TryParseExact(t, TimeFormats.HourMinute, CultureInfo.InvariantCulture, DateTimeStyles.None, out TimeOnly v) ? v : (TimeOnly?)null)
            .Where(t => t.HasValue)
            .Select(t => t!.Value)
            .Distinct()
            .Order()
            .ToList();

    private static int StableOffset(string officeId, int windowSeconds)
    {
        if (windowSeconds <= 1)
        {
            return 0;
        }

        byte[] hash = SHA256.HashData(Encoding.UTF8.GetBytes(officeId));
        uint value = BitConverter.ToUInt32(hash, 0);
        return (int)(value % (uint)windowSeconds);
    }
}
