using System;
using System.Diagnostics;
using ApexPatrol.Configuration;
using ApexPatrol.Behavior;
using ApexPatrol.Entities;
using ApexPatrol.Patrol;
using Rage;
using ApexPatrol.Infrastructure;
using ApexPatrol.Integrations;
using Rage.Native;

namespace ApexPatrol.Traffic
{
    // One independently managed encounter per duty session. Only spawned actors are tasked.
    internal sealed partial class TrafficStopController
    {
        private void End(bool handoff, string reason, bool suppressTasks = false)
        {
            ReleaseModels();
            try
            {
                if (ForeignOccupant() || CommonServices.IsInCustody(driver)) handoff = true;
                if (!suppressTasks && !handoff && registry.Owns(driverId) && registry.Owns(carId))
                {
                    if (DriverSeated())
                        NativeFunction.Natives.TASK_VEHICLE_DRIVE_WANDER(driver, car, 12f, 786603);
                    else if (CommonServices.IsValid(driver) && !driver.IsDead)
                        NativeFunction.Natives.CLEAR_PED_TASKS(driver);
                }
            }
            catch { handoff = true; }
            assistance.Release(assistanceTicket, handoff);
            assistanceTicket = null;
            if (handoff) { registry.Transfer(driverId); registry.Transfer(carId); }
            else { registry.RequestRelease(driverId); registry.RequestRelease(carId); }
            if (claimed && unit != null && fleet.Contains(unit))
            {
                try
                {
                    if (!suppressTasks && !handoff && lights && CommonServices.IsValid(unit.Vehicle) && fleet.OwnsPair(unit))
                        NativeFunction.Natives.SET_VEHICLE_SIREN(unit.Vehicle, false);
                    fleet.ReleaseStopClaim(unit, handoff || suppressTasks);
                }
                catch { fleet.ReleaseStopClaim(unit, true); }
            }
            if (state != State.Idle)
            {
                LastOutcome = handoff && outcome != EncounterOutcome.MedicalRequested ? EncounterOutcome.HandedOff :
                    (outcome == EncounterOutcome.None ? EncounterOutcome.Aborted : outcome);
                Game.LogTrivial("[ApexPatrol] Traffic encounter ended: " + reason + " / " + LastOutcome);
                if (claimed)
                    records.Record("Traffic", unit == null ? "Unknown" : unit.District.Id,
                        recordPlate, LastOutcome.ToString(), reason,
                        escaped && !handoff && LastOutcome == EncounterOutcome.Fled,
                        !handoff && LastOutcome == EncounterOutcome.SimulatedDetention,
                        selectedCarModel, selectedDriverModel, selectedPlateStyle);
            }
            ResetPlayerScene();
            profile = null; outcome = EncounterOutcome.None;
            pursuitSurrender = surrenderAttempted = false;
            escaped = boloReturn = false; recordPlate = ""; selectedDriverModel = DriverModel; selectedCarModel = CarModel; selectedPlateStyle = -1;
            unit = null; driver = null; car = null; driverId = carId = Guid.Empty;
            state = State.Idle; claimed = lights = approachIssued = false; speedingSince = 0;
            nextAttempt = After(options.StopIntervalSeconds);
        }

        internal void SuspendForPursuit(PursuitCompatibility compatibility)
        {
            if (closed) return;
            if (state == State.Idle) { ReleaseModels(); return; }
            bool handoff = compatibility.Protects(driver) || compatibility.Protects(car);
            escaped = false;
            outcome = EncounterOutcome.None;
            End(handoff, "yielded to native pursuit", true);
        }

        private void ReleaseModels()
        {
            if (!modelsRequested) return;
            modelsRequested = false;
            try { NativeFunction.Natives.SET_MODEL_AS_NO_LONGER_NEEDED(carHash); } catch { }
            try { NativeFunction.Natives.SET_MODEL_AS_NO_LONGER_NEEDED(driverHash); } catch { }
        }

        internal void Close()
        {
            if (closed) return;
            closed = true;
            if (state != State.Idle) End(false, "off duty");
            else ReleaseModels();
        }

        private static long After(int seconds) { return Stopwatch.GetTimestamp() + (long)seconds * Stopwatch.Frequency; }
        private static float Distance(Vector3 a, Vector3 b)
        {
            float x = a.X - b.X, y = a.Y - b.Y, z = a.Z - b.Z;
            return (float)Math.Sqrt(x * x + y * y + z * z);
        }
    }
}
