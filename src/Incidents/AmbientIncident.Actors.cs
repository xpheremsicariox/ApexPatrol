using System;
using System.Diagnostics;
using ApexPatrol.Configuration;
using ApexPatrol.Districts;
using ApexPatrol.Entities;
using ApexPatrol.Patrol;
using Rage;
using ApexPatrol.Infrastructure;
using Rage.Native;

namespace ApexPatrol.Incidents
{
    internal sealed partial class AmbientIncident
    {
        private bool Spawn()
        {
            if (!registry.TrySpawn(() => first = new Ped(new Model(FirstModel), Site, heading), 60, out firstId)) return false;
            first.IsPersistent = true;
            if (kind == IncidentKind.Disturbance)
            {
                Vector3 other = new Vector3(Site.X + 1.2f, Site.Y, Site.Z);
                if (!registry.TrySpawn(() => second = new Ped(new Model(SecondModel), other, heading), 60, out secondId)) return false;
                second.IsPersistent = true;
                NativeFunction.Natives.TASK_TURN_PED_TO_FACE_ENTITY(first, second, 1500);
                NativeFunction.Natives.TASK_TURN_PED_TO_FACE_ENTITY(second, first, 1500);
                NativeFunction.Natives.TASK_START_SCENARIO_IN_PLACE(first, "WORLD_HUMAN_HANG_OUT_STREET", 0, true);
                NativeFunction.Natives.TASK_START_SCENARIO_IN_PLACE(second, "WORLD_HUMAN_HANG_OUT_STREET", 0, true);
            }
            else if (kind == IncidentKind.RoadsideBreakdown)
            {
                if (!registry.TrySpawn(() => brokenCar = new Vehicle(new Model(CarModel), roadside, heading),
                    60, out vehicleId)) return false;
                brokenCar.IsPersistent = true;
                NativeFunction.Natives.SET_VEHICLE_ENGINE_ON(brokenCar, false, true, true);
                NativeFunction.Natives.SET_VEHICLE_INDICATOR_LIGHTS(brokenCar, 0, true);
                NativeFunction.Natives.SET_VEHICLE_INDICATOR_LIGHTS(brokenCar, 1, true);
                NativeFunction.Natives.TASK_START_SCENARIO_IN_PLACE(first, "WORLD_HUMAN_STAND_MOBILE", 0, true);
            }
            else NativeFunction.Natives.TASK_START_SCENARIO_IN_PLACE(first, "WORLD_HUMAN_STAND_IMPATIENT", 0, true);
            return true;
        }
    }
}
