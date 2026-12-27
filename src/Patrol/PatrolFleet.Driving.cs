using System;
using System.Collections.Generic;
using System.Diagnostics;
using ApexPatrol.Configuration;
using ApexPatrol.Districts;
using ApexPatrol.Entities;
using Rage;
using ApexPatrol.Infrastructure;
using Rage.Native;

namespace ApexPatrol.Patrol
{
    internal sealed partial class PatrolFleet
    {
        private bool MaintainDriving(PatrolUnit unit, long now)
        {
            if (!IsDriver(unit)) return false;
            if (unit.Vehicle.Speed > 1f)
            {
                unit.StationarySince = now;
                unit.RecoveryAttempts = 0;
                return true;
            }
            if (now < unit.NextTaskAt ||
                now - unit.StationarySince < (long)options.PatrolStuckSeconds * Stopwatch.Frequency) return true;
            if (unit.RecoveryAttempts >= 2) return false;
            // Reissue a normal roaming task, never teleport or force movement.
            unit.RecoveryAttempts++;
            BeginDriving(unit, now);
            return true;
        }

        private void BeginDriving(PatrolUnit unit, long now)
        {
            NativeFunction.Natives.TASK_VEHICLE_DRIVE_WANDER(unit.Officer, unit.Vehicle,
                options.PatrolCruiseSpeedMph * 0.44704f, 786603);
            unit.StationarySince = now;
            unit.NextTaskAt = now + (long)options.PatrolStuckSeconds * Stopwatch.Frequency;
        }

        private static bool IsDriver(PatrolUnit unit)
        {
            return unit.Officer != null && unit.Officer.Exists() &&
                unit.Vehicle != null && unit.Vehicle.Exists() &&
                NativeFunction.Natives.GET_PED_IN_VEHICLE_SEAT<int>(unit.Vehicle, -1, false) ==
                unchecked((int)unit.Officer.Handle.Value);
        }

        private static bool ForeignOccupant(PatrolUnit unit)
        {
            if (unit.Vehicle == null || !unit.Vehicle.Exists()) return false;
            int own = unit.Officer != null && unit.Officer.Exists() ? unchecked((int)unit.Officer.Handle.Value) : 0;
            int passengers = Math.Max(0, Math.Min(16,
                NativeFunction.Natives.GET_VEHICLE_MAX_NUMBER_OF_PASSENGERS<int>(unit.Vehicle)));
            for (int seat = -1; seat < passengers; seat++)
            {
                int occupant = NativeFunction.Natives.GET_PED_IN_VEHICLE_SEAT<int>(unit.Vehicle, seat, false);
                if (occupant != 0 && occupant != own) return true;
            }
            return false;
        }
    }
}
