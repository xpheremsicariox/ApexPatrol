using System;
using ApexPatrol.Behavior;
using ApexPatrol.Infrastructure;
using Rage;
using Rage.Native;

namespace ApexPatrol.Traffic
{
    internal sealed partial class TrafficStopController
    {
        private void BeginPursuit()
        {
            // Owned actors only; normal driving styles, no native LSPDFR pursuit ownership.
            NativeFunction.Natives.TASK_VEHICLE_DRIVE_WANDER(driver, car,
                Math.Min(45, options.StopSpeedThresholdMph + 5) * 0.44704f, 786603);
            state = State.Fleeing;
            deadline = After(options.FleeTimeoutSeconds);
            surrenderEligibleAt = After(8);
            surrenderAttempted = false;
        }

        private void UpdatePursuit(long now, bool pressure)
        {
            if (!fleet.HasDriver(unit) || now >= deadline)
            {
                escaped = DriverSeated() && now >= deadline;
                End(false, escaped ? "bounded AI pursuit ended; suspect escaped" : "officer unavailable");
                return;
            }

            if (!options.EnableEscalation || pressure || surrenderAttempted ||
                now < surrenderEligibleAt || Distance(unit.Vehicle.Position, car.Position) > 45f) return;
            surrenderAttempted = true;
            if (random.Next(100) >= options.SurrenderChance || !FindStopPoint()) return;
            pursuitSurrender = true;
            // Once the driver elects to surrender, reuse the normal roadside stop stages.
            BeginPullOver();
            Game.LogTrivial("[ApexPatrol] Fleeing driver elected to surrender.");
        }

        private void BeginDetention()
        {
            if (!registry.Owns(driverId) || !fleet.OwnsPair(unit) || car.Speed > 0.8f ||
                fleet.HasDriver(unit) || Distance(unit.Officer.Position, driver.Position) > 6f)
            {
                BeginReturn();
                return;
            }
            NativeFunction.Natives.TASK_LEAVE_VEHICLE(driver, car, 0);
            state = State.Surrendering;
            deadline = After(18);
        }

        private void UpdateDetention(long now)
        {
            if (!fleet.OwnsPair(unit) || Distance(unit.Officer.Position, driver.Position) > 9f ||
                now >= deadline)
            {
                End(false, "simulated detention incomplete");
                return;
            }
            if (state == State.Surrendering)
            {
                if (NativeFunction.Natives.IS_PED_IN_ANY_VEHICLE<bool>(driver, false)) return;
                NativeFunction.Natives.TASK_HANDS_UP(driver, 10000, unit.Officer, -1, true);
                state = State.Detaining;
                deadline = After(10);
                return;
            }
            // The outcome is a simulation, not a provider arrest or transport request.
            // Native task execution does not by itself establish LSPDFR custody.
            if (!NativeFunction.Natives.IS_PED_IN_ANY_VEHICLE<bool>(driver, false) &&
                Distance(unit.Officer.Position, driver.Position) <= 4f &&
                driver.Speed < 0.8f)
            {
                outcome = EncounterOutcome.SimulatedDetention;
                Game.LogTrivial("[ApexPatrol] Suspect surrendered; simulated detention completed.");
                BeginReturn();
            }
        }
    }
}
