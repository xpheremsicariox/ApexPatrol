using System;
using System.Diagnostics;
using ApexPatrol.Configuration;
using ApexPatrol.Districts;
using ApexPatrol.Entities;
using ApexPatrol.Patrol;
using Rage;
using ApexPatrol.Infrastructure;
using ApexPatrol.Integrations;
using Rage.Native;

namespace ApexPatrol.Incidents
{
    internal sealed partial class AmbientIncident
    {
        private bool ValidActors()
        {
            return registry.Owns(firstId) && first != null && first.Exists() && !first.IsDead &&
                Distance(first.Position, Site) < 30f &&
                (kind != IncidentKind.Disturbance || (registry.Owns(secondId) && second != null &&
                    second.Exists() && !second.IsDead && Distance(second.Position, Site) < 30f)) &&
                (kind != IncidentKind.RoadsideBreakdown || (registry.Owns(vehicleId) && brokenCar != null &&
                    brokenCar.Exists() && !brokenCar.IsDead));
        }

        private bool Renew()
        {
            return registry.Retain(firstId, 60) &&
                (secondId == Guid.Empty || registry.Retain(secondId, 60)) &&
                (vehicleId == Guid.Empty || registry.Retain(vehicleId, 60));
        }

        private bool VehicleOccupied()
        {
            if (brokenCar == null || !brokenCar.Exists()) return false;
            return !NativeFunction.Natives.IS_VEHICLE_SEAT_FREE<bool>(brokenCar, -1, false) ||
                NativeFunction.Natives.GET_VEHICLE_NUMBER_OF_PASSENGERS<int>(brokenCar) > 0;
        }

        internal void Close(bool handoff, string reason, bool suppressTasks = false)
        {
            if (Finished) return;
            Finished = true;
            ReleaseModels();
            try { if (VehicleOccupied() || CommonServices.IsInCustody(first) || CommonServices.IsInCustody(second)) handoff = true; }
            catch { handoff = true; }
            // Only clear our own scripted tasks when we still have a confident claim.
            if (!suppressTasks && !handoff)
            {
                try
                {
                    if (registry.Owns(firstId) && first != null && first.Exists())
                        NativeFunction.Natives.CLEAR_PED_TASKS(first);
                    if (registry.Owns(secondId) && second != null && second.Exists())
                        NativeFunction.Natives.CLEAR_PED_TASKS(second);
                    if (registry.Owns(vehicleId) && brokenCar != null && brokenCar.Exists())
                    {
                        NativeFunction.Natives.SET_VEHICLE_INDICATOR_LIGHTS(brokenCar, 0, false);
                        NativeFunction.Natives.SET_VEHICLE_INDICATOR_LIGHTS(brokenCar, 1, false);
                    }
                }
                catch { handoff = true; }
            }
            assistance.Release(assistanceTicket, handoff);
            assistanceTicket = null;
            if (handoff)
            { registry.Transfer(firstId); registry.Transfer(secondId); registry.Transfer(vehicleId); }
            else
            { registry.RequestRelease(firstId); registry.RequestRelease(secondId); registry.RequestRelease(vehicleId); }
            if (unit != null && fleet.Contains(unit))
            {
                try { fleet.ReleaseStopClaim(unit, handoff || suppressTasks); }
                catch (Exception ex) { Game.LogTrivial("[ApexPatrol] Incident unit release failed: " + ex.Message); }
            }
            if (stage != Stage.Streaming)
                records.Record(kind.ToString(), district.Id, "", handoff ? "HandedOff" :
                    reason == "completed" ? "Completed" : "Aborted", reason);
            Game.LogTrivial("[ApexPatrol] Ambient incident " + incidentId + " ended: " + reason);
        }

        internal void SuspendForPursuit(PursuitCompatibility compatibility)
        {
            Close(compatibility.Protects(first) || compatibility.Protects(second) ||
                compatibility.Protects(brokenCar), "yielded to native pursuit", true);
        }

        private void ReleaseModels()
        {
            if (!modelsRequested) return;
            modelsRequested = false;
            try { NativeFunction.Natives.SET_MODEL_AS_NO_LONGER_NEEDED(firstHash); } catch { }
            if (secondHash != 0)
                try { NativeFunction.Natives.SET_MODEL_AS_NO_LONGER_NEEDED(secondHash); } catch { }
        }

        private static long After(int seconds) { return Stopwatch.GetTimestamp() + (long)seconds * Stopwatch.Frequency; }
        internal static float Distance(Vector3 a, Vector3 b)
        {
            float x = a.X - b.X, y = a.Y - b.Y, z = a.Z - b.Z;
            return (float)Math.Sqrt(x * x + y * y + z * z);
        }
    }
}
