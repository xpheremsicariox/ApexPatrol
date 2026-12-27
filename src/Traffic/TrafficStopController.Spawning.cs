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
        private bool FindCivilianSpawn(Ped player, out Vector3 node, out float heading)
        {
            node = default(Vector3); heading = 0f;
            Vector3 ahead = NativeFunction.Natives.GET_OFFSET_FROM_ENTITY_IN_WORLD_COORDS<Vector3>(unit.Vehicle, 0f, 48f, 0f);
            if (!NativeFunction.Natives.GET_CLOSEST_VEHICLE_NODE_WITH_HEADING<bool>(
                ahead.X, ahead.Y, ahead.Z, out node, out heading, 1, 3f, 0)) return false;
            float range = Distance(unit.Vehicle.Position, node);
            if (range < 25f || range > 75f || Distance(player.Position, node) < 90f ||
                Math.Abs(node.Z - ahead.Z) > 6f || !districts.MatchesDistrict(node, unit.District)) return false;
            return !NativeFunction.Natives.IS_SPHERE_VISIBLE<bool>(node.X, node.Y, node.Z, 7f) &&
                !NativeFunction.Natives.IS_ANY_VEHICLE_NEAR_POINT<bool>(node.X, node.Y, node.Z, 8f) &&
                !NativeFunction.Natives.IS_ANY_PED_NEAR_POINT<bool>(node.X, node.Y, node.Z, 5f);
        }

        private bool SpawnCivilian(Vector3 pos, float heading)
        {
            if (!registry.TrySpawn(() => car = new Vehicle(new Model(selectedCarModel), pos, heading), 60, out carId)) return false;
            car.IsPersistent = true;
            ModelCatalog.ApplyPlateStyle(car, selectedPlateStyle);
            if (recordPlate.Length > 0)
                NativeFunction.Natives.SET_VEHICLE_NUMBER_PLATE_TEXT(car, recordPlate);
            if (closed || !registry.TrySpawn(() => driver = new Ped(new Model(selectedDriverModel),
                new Vector3(pos.X + 1.5f, pos.Y, pos.Z), heading), 60, out driverId)) return false;
            driver.IsPersistent = true;
            driver.WarpIntoVehicle(car, -1);
            if (closed || !DriverSeated()) return false;
            nextImpairmentPulse = After(8);
            slowerCruise = false;
            NativeFunction.Natives.TASK_VEHICLE_DRIVE_WANDER(driver, car,
                (options.StopSpeedThresholdMph + 10) * 0.44704f, 786603);
            return true;
        }
    }
}
