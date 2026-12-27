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

        private readonly PatrolSettings options;
        private readonly OwnedEntityRegistry registry;
        private readonly DistrictPatrolManager districts;
        private readonly List<PatrolUnit> units = new List<PatrolUnit>();
        private readonly Random random = new Random();
        private readonly ModelCatalog catalog;
        private string selectedCar, selectedOfficer;
        private PatrolAgency selectedAgency;
        internal int ActiveCount { get { return units.Count; } }
        private long nextSpawn;
        private long requestStarted;
        private uint requestedVehicle;
        private uint requestedOfficer;
        private bool closed;

        internal PatrolFleet(PatrolSettings options, OwnedEntityRegistry registry, DistrictPatrolManager districts, ModelCatalog catalog)
        {
            this.options = options;
            this.registry = registry;
            this.districts = districts;
            this.catalog = catalog;
        }

        internal void Update(PatrolPlan plan, bool admissionAllowed, bool underPressure)
        {
            if (closed) return;
            Ped player = Game.LocalPlayer.Character;
            bool validPlayer = player != null && player.Exists() && !player.IsDead;
            long now = Stopwatch.GetTimestamp();

            for (int i = units.Count - 1; i >= 0; i--)
            {
                PatrolUnit unit = units[i];
                try
                {
                    if (ForeignOccupant(unit) || CommonServices.IsInCustody(unit.Officer))
                    {
                        Transfer(unit);
                        units.RemoveAt(i);
                        continue;
                    }
                    bool valid = registry.Owns(unit.OfficerId) && registry.Owns(unit.VehicleId)
                        && unit.Officer.Exists() && unit.Vehicle.Exists()
                        && !unit.Officer.IsDead && !unit.Vehicle.IsDead;
                    bool tooFar = valid && validPlayer &&
                        DistanceSquared(player.Position, unit.Vehicle.Position) >
                        options.PatrolDespawnRadius * options.PatrolDespawnRadius;
                    bool wrongDistrict = plan != null && unit.District != plan.District;
                    bool excess = plan != null && units.Count > plan.TargetUnits;
                    if (!valid || !validPlayer || !options.EnableAmbientPatrols ||
                        (!unit.Busy && (tooFar || wrongDistrict || excess)))
                    {
                        Retire(unit);
                        units.RemoveAt(i);
                        continue;
                    }
                    if (!registry.Retain(unit.OfficerId, 60) || !registry.Retain(unit.VehicleId, 60))
                    {
                        Retire(unit);
                        units.RemoveAt(i);
                        continue;
                    }
                    if (!unit.Busy && !underPressure && validPlayer && !MaintainDriving(unit, now))
                    {
                        Retire(unit);
                        units.RemoveAt(i);
                    }
                }
                catch (Exception ex)
                {
                    // If ownership cannot be determined, relinquish rather than retask.
                    Transfer(unit);
                    units.RemoveAt(i);
                    Game.LogTrivial("[ApexPatrol] Unit relinquished: " + ex.Message);
                }
            }

            if (!options.EnableAmbientPatrols || !validPlayer || !admissionAllowed ||
                plan == null || !plan.CanSpawn || units.Count >= plan.TargetUnits ||
                !registry.HasCapacity(2))
            {
                ReleaseModels();
                return;
            }
            if (now < nextSpawn) return;

            bool keepStreaming = false;
            try
            {
                var agency = plan.District.Agency;
                if (agency != PatrolAgency.LSPD && agency != PatrolAgency.LSSD) return;
                if (requestStarted != 0 && selectedAgency != agency) ReleaseModels();
                if (requestStarted == 0)
                {
                    selectedAgency = agency;
                    string fallbackCar = agency == PatrolAgency.LSSD ? options.SheriffVehicle : options.CityVehicle;
                    string fallbackPed = agency == PatrolAgency.LSSD ? options.SheriffOfficer : options.CityOfficer;
                    selectedCar = catalog.PoliceCar(agency.ToString(), random, fallbackCar);
                    selectedOfficer = catalog.PolicePed(agency.ToString(), random, fallbackPed);
                }
                string car = selectedCar, officer = selectedOfficer;
                uint carHash = NativeFunction.Natives.GET_HASH_KEY<uint>(car);
                uint officerHash = NativeFunction.Natives.GET_HASH_KEY<uint>(officer);
                if (!PrepareModels(carHash, officerHash, now))
                {
                    keepStreaming = requestStarted != 0 && now - requestStarted < 10L * Stopwatch.Frequency;
                    return;
                }

                Vector3 position;
                float heading;
                if (FindSpawn(player.Position, plan.District, out position, out heading))
                    Spawn(car, officer, position, heading, plan.District);
                else Game.LogTrivial("[ApexPatrol] No clear off-screen patrol spawn point.");
            }
            catch (Exception ex)
            {
                Game.LogTrivial("[ApexPatrol] Patrol creation failed: " + ex.Message);
            }
            finally
            {
                // Retain outstanding streaming requests only while waiting for the models.
                if (!keepStreaming)
                {
                    ReleaseModels();
                    nextSpawn = now + (long)options.PatrolSpawnIntervalSeconds * Stopwatch.Frequency;
                }
            }
        }
    }
}
