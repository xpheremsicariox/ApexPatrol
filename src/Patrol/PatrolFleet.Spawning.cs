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
        private bool PrepareModels(uint car, uint officer, long now)
        {
            if (!NativeFunction.Natives.IS_MODEL_IN_CDIMAGE<bool>(car) ||
                !NativeFunction.Natives.IS_MODEL_A_VEHICLE<bool>(car) ||
                !NativeFunction.Natives.IS_MODEL_IN_CDIMAGE<bool>(officer) ||
                !NativeFunction.Natives.IS_MODEL_A_PED<bool>(officer))
                throw new InvalidOperationException("Configured patrol model is invalid.");
            if (requestStarted != 0 && (requestedVehicle != car || requestedOfficer != officer))
                ReleaseModels();
            if (requestStarted == 0)
            {
                requestedVehicle = car;
                requestedOfficer = officer;
                requestStarted = now;
            }
            NativeFunction.Natives.REQUEST_MODEL(car);
            NativeFunction.Natives.REQUEST_MODEL(officer);
            if (ModelsLoaded()) return true;
            if (now - requestStarted >= 10L * Stopwatch.Frequency)
                Game.LogTrivial("[ApexPatrol] Patrol model streaming timeout.");
            return false;
        }

        private bool ModelsLoaded()
        {
            return requestStarted != 0 &&
                NativeFunction.Natives.HAS_MODEL_LOADED<bool>(requestedVehicle) &&
                NativeFunction.Natives.HAS_MODEL_LOADED<bool>(requestedOfficer);
        }

        private void ReleaseModels()
        {
            if (requestStarted == 0) return;
            uint car = requestedVehicle, officer = requestedOfficer;
            requestStarted = 0;
            requestedVehicle = requestedOfficer = 0;
            selectedCar = selectedOfficer = null;
            try { NativeFunction.Natives.SET_MODEL_AS_NO_LONGER_NEEDED(car); }
            catch (Exception ex) { Game.LogTrivial("[ApexPatrol] Vehicle model release: " + ex.Message); }
            try { NativeFunction.Natives.SET_MODEL_AS_NO_LONGER_NEEDED(officer); }
            catch (Exception ex) { Game.LogTrivial("[ApexPatrol] Officer model release: " + ex.Message); }
        }

        private bool FindSpawn(Vector3 origin, DistrictProfile district, out Vector3 position, out float heading)
        {
            position = default(Vector3);
            heading = 0f;
            for (int attempt = 0; attempt < 4; attempt++)
            {
                double angle = random.NextDouble() * Math.PI * 2.0;
                double radius = options.PatrolSpawnMinRadius + random.NextDouble() *
                    (options.PatrolSpawnMaxRadius - options.PatrolSpawnMinRadius);
                float x = origin.X + (float)(Math.Cos(angle) * radius);
                float y = origin.Y + (float)(Math.Sin(angle) * radius);
                Vector3 node = default(Vector3);
                float nodeHeading = 0f;
                if (!NativeFunction.Natives.GET_CLOSEST_VEHICLE_NODE_WITH_HEADING<bool>(
                    x, y, origin.Z, out node, out nodeHeading, 1, 3f, 0)) continue;
                float distance = DistanceSquared(origin, node);
                if (distance < options.PatrolSpawnMinRadius * options.PatrolSpawnMinRadius ||
                    distance > options.PatrolSpawnMaxRadius * options.PatrolSpawnMaxRadius ||
                    Math.Abs(origin.Z - node.Z) > 35f) continue;
                if (!districts.MatchesDistrict(node, district)) continue;
                if (NativeFunction.Natives.IS_SPHERE_VISIBLE<bool>(node.X, node.Y, node.Z, 8f)) continue;
                if (NativeFunction.Natives.IS_ANY_VEHICLE_NEAR_POINT<bool>(node.X, node.Y, node.Z, 9f)) continue;
                if (NativeFunction.Natives.IS_ANY_PED_NEAR_POINT<bool>(node.X, node.Y, node.Z, 5f)) continue;
                position = node;
                heading = nodeHeading;
                return true;
            }
            return false;
        }

        private void Spawn(string car, string officer, Vector3 pos, float heading, DistrictProfile district)
        {
            if (closed || !registry.HasCapacity(2)) return;
            var unit = new PatrolUnit { District = district };
            bool admitted = false;
            try
            {
                if (!registry.TrySpawn(() => unit.Vehicle = new Vehicle(new Model(car), pos, heading),
                    60, out unit.VehicleId)) return;
                unit.Vehicle.IsPersistent = true;
                if (closed || !registry.HasCapacity(1)) return;
                // Spawn slightly beside the new cruiser; immediately seat the officer.
                Vector3 pedPos = new Vector3(pos.X + 1.5f, pos.Y, pos.Z);
                if (!registry.TrySpawn(() => unit.Officer = new Ped(new Model(officer), pedPos, heading),
                    60, out unit.OfficerId)) return;
                unit.Officer.IsPersistent = true;
                unit.Officer.WarpIntoVehicle(unit.Vehicle, -1);
                if (closed || !registry.Owns(unit.OfficerId) || !registry.Owns(unit.VehicleId) ||
                    !IsDriver(unit)) return;
                BeginDriving(unit, Stopwatch.GetTimestamp());
                units.Add(unit);
                admitted = true;
                Game.LogTrivial("[ApexPatrol] Ambient " + district.Agency + " patrol spawned.");
            }
            finally
            {
                if (!admitted) Retire(unit);
            }
        }
    }
}
