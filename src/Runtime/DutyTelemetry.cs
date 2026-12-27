using System;

namespace ApexPatrol.Runtime
{
    internal sealed class DutyTelemetry
    {
        internal int PatrolUnitsSpawned { get; private set; }
        internal int AmbientIncidentsTriggered { get; private set; }
        internal int TrafficStopsTriggered { get; private set; }
        internal int ThrottledSkips { get; private set; }
        internal DateTime? LastEventUtc { get; private set; }
        internal string LastEventLabel { get; private set; } = "None";

        internal void RecordPatrolSpawn()
        {
            PatrolUnitsSpawned++;
            LastEventUtc = DateTime.UtcNow;
            LastEventLabel = "PatrolUnitSpawn";
        }

        internal void RecordIncident(string kind)
        {
            AmbientIncidentsTriggered++;
            LastEventUtc = DateTime.UtcNow;
            LastEventLabel = string.IsNullOrWhiteSpace(kind) ? "AmbientIncident" : kind;
        }

        internal void RecordTrafficStop()
        {
            TrafficStopsTriggered++;
            LastEventUtc = DateTime.UtcNow;
            LastEventLabel = "TrafficStop";
        }

        internal void RecordThrottleSkip()
        {
            ThrottledSkips++;
        }

        internal string SummaryLine()
        {
            string ago = LastEventUtc.HasValue
                ? $"{Math.Max(0, (int)(DateTime.UtcNow - LastEventUtc.Value).TotalSeconds)}s ago"
                : "never";
            return $"Patrols={PatrolUnitsSpawned} Incidents={AmbientIncidentsTriggered} Stops={TrafficStopsTriggered} Skips={ThrottledSkips} Last={LastEventLabel} ({ago})";
        }
    }
}
