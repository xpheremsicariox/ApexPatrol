using System;
using System.Collections.Generic;
using System.Diagnostics;
using ApexPatrol.Configuration;
using ApexPatrol.Assistance;
using ApexPatrol.Records;
using ApexPatrol.Integrations;
using ApexPatrol.Districts;
using ApexPatrol.Entities;
using ApexPatrol.Patrol;
using Rage;
using Rage.Native;

namespace ApexPatrol.Incidents
{
    internal sealed partial class AmbientIncidentController
    {

        private readonly PatrolSettings options;
        private readonly OwnedEntityRegistry registry;
        private readonly PatrolFleet fleet;
        private readonly DistrictPatrolManager districts;
        private readonly List<AmbientIncident> active = new List<AmbientIncident>();
        private readonly AssistanceCoordinator assistance;
        private readonly PatrolRecordStore records;
        private readonly Random random = new Random();
        internal int ActiveCount { get { return active.Count; } }
        private long nextAttempt;
        private bool closed;

        internal AmbientIncidentController(PatrolSettings options, OwnedEntityRegistry registry,
            PatrolFleet fleet, DistrictPatrolManager districts, AssistanceCoordinator assistance, PatrolRecordStore records)
        {
            this.options = options; this.registry = registry; this.fleet = fleet; this.districts = districts;
            this.assistance = assistance;
            this.records = records;
            nextAttempt = After(options.IncidentIntervalSeconds);
        }

        internal void Update(PatrolPlan plan, bool admission, bool pressure)
        {
            if (closed) return;
            Ped player = Game.LocalPlayer.Character;
            bool validPlayer = player != null && player.Exists() && !player.IsDead;
            for (int i = active.Count - 1; i >= 0; i--)
            {
                var incident = active[i];
                try
                {
                    if (!options.EnableAmbientIncidents || !validPlayer) incident.Close(false, "unavailable");
                    else incident.Update(player, admission && !pressure, pressure);
                }
                catch (Exception ex)
                {
                    Game.LogTrivial("[ApexPatrol] Incident failure: " + ex.Message);
                    incident.Close(true, "uncertain ownership");
                }
                if (incident.Finished) active.RemoveAt(i);
            }
            if (!options.EnableAmbientIncidents || !validPlayer || !admission || pressure ||
                plan == null || active.Count >= options.MaxAmbientIncidents ||
                Stopwatch.GetTimestamp() < nextAttempt) return;
            nextAttempt = After(options.IncidentIntervalSeconds);
            IncidentKind kind;
            if (!IncidentSelector.TrySelect(random, options, plan, out kind)) return;
            int slots = kind == IncidentKind.SuspiciousPerson ? 1 : 2;
            if (!registry.HasCapacity(slots)) return;
            // A distinct scene is generated around an available local officer, not an active traffic stop.
            PatrolUnit unit = fleet.FindAvailableUnit(plan.District);
            if (unit == null) return;
            Vector3 site, roadside; float heading;
            if (!FindSite(player.Position, unit.Vehicle.Position, plan.District, kind, out site, out roadside, out heading)) return;
            var item = new AmbientIncident(kind, plan.District, site, roadside, heading,
                options, registry, fleet, assistance, records, random.Next(100) < options.DisturbanceBackupChance);
            active.Add(item);
            try { item.Begin(); }
            catch (Exception ex) { item.Close(false, "model request failed: " + ex.Message); }
        }

        internal IEnumerable<ApexPatrol.Interaction.IPlayerScene> PlayerScenes()
        {
            foreach (var item in active)
                if (item.IsAvailable) yield return item;
        }

        internal void SuspendForPursuit(PursuitCompatibility compatibility)
        {
            if (closed) return;
            foreach (var item in active) item.SuspendForPursuit(compatibility);
            active.Clear();
        }

        internal void Close()
        {
            if (closed) return;
            closed = true;
            foreach (var item in active) item.Close(false, "off duty");
            active.Clear();
        }

        private static long After(int seconds) { return Stopwatch.GetTimestamp() + (long)seconds * Stopwatch.Frequency; }
    }
}
