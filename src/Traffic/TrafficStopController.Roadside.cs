using System;
using System.Diagnostics;
using ApexPatrol.Configuration;
using ApexPatrol.Behavior;
using ApexPatrol.Entities;
using ApexPatrol.Patrol;
using Rage;
using ApexPatrol.Infrastructure;
using Rage.Native;

namespace ApexPatrol.Traffic
{
    // One independently managed encounter per duty session. Only spawned actors are tasked.
    internal sealed partial class TrafficStopController
    {
        private bool FindStopPoint()
        {
            Vector3 ahead = NativeFunction.Natives.GET_OFFSET_FROM_ENTITY_IN_WORLD_COORDS<Vector3>(car, 0f, 24f, 0f);
            Vector3 node = default(Vector3);
            if (!NativeFunction.Natives.GET_CLOSEST_VEHICLE_NODE_WITH_HEADING<bool>(
                ahead.X, ahead.Y, ahead.Z, out node, out stopHeading, 1, 3f, 0)) return false;
            if (!NativeFunction.Natives.GET_ROAD_BOUNDARY_USING_HEADING<bool>(
                node.X, node.Y, node.Z, stopHeading, out stopPoint)) return false;
            float range = Distance(car.Position, stopPoint);
            if (range < 10f || range > 55f || Math.Abs(stopPoint.Z - car.Position.Z) > 4f ||
                !districts.MatchesDistrict(stopPoint, unit.District)) return false;
            return !NativeFunction.Natives.IS_ANY_VEHICLE_NEAR_POINT<bool>(stopPoint.X, stopPoint.Y, stopPoint.Z, 6f)
                && !NativeFunction.Natives.IS_ANY_PED_NEAR_POINT<bool>(stopPoint.X, stopPoint.Y, stopPoint.Z, 4f);
        }

        private static void Park(Ped ped, Vehicle vehicle, Vector3 point, float heading)
        {
            NativeFunction.Natives.TASK_VEHICLE_PARK(ped, vehicle, point.X, point.Y, point.Z, heading, 1, 5f, true);
        }

        private bool DriverSeated()
        {
            return driver != null && driver.Exists() && car != null && car.Exists() &&
                NativeFunction.Natives.GET_PED_IN_VEHICLE_SEAT<int>(car, -1, false) == unchecked((int)driver.Handle.Value);
        }

        private bool ForeignOccupant()
        {
            if (car == null || !car.Exists()) return false;
            int own = driver != null && driver.Exists() ? unchecked((int)driver.Handle.Value) : 0;
            int seats = Math.Max(0, Math.Min(16, NativeFunction.Natives.GET_VEHICLE_MAX_NUMBER_OF_PASSENGERS<int>(car)));
            for (int seat = -1; seat < seats; seat++)
            {
                int occupant = NativeFunction.Natives.GET_PED_IN_VEHICLE_SEAT<int>(car, seat, false);
                if (occupant != 0 && occupant != own) return true;
            }
            return false;
        }
    }
}
