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
        internal bool Contains(PatrolUnit unit) { return !closed && units.Contains(unit); }

        internal bool OwnsPair(PatrolUnit unit)
        {
            return unit != null && Contains(unit) && registry.Owns(unit.OfficerId) && registry.Owns(unit.VehicleId) &&
                CommonServices.IsValid(unit.Officer) && !unit.Officer.IsDead &&
                CommonServices.IsValid(unit.Vehicle) && !unit.Vehicle.IsDead;
        }

        internal bool HasDriver(PatrolUnit unit) { return OwnsPair(unit) && IsDriver(unit); }

        internal PatrolUnit FindAvailableUnit(DistrictProfile district)
        {
            foreach (PatrolUnit unit in units)
            {
                if (!unit.Busy && unit.District == district && OwnsPair(unit) &&
                    unit.Officer.Exists() && !unit.Officer.IsDead && unit.Vehicle.Exists() &&
                    !unit.Vehicle.IsDead && IsDriver(unit) && !ForeignOccupant(unit)) return unit;
            }
            return null;
        }

        internal PatrolUnit FindNearestAvailableUnit(DistrictProfile district, Vector3 destination, float radius)
        {
            PatrolUnit nearest = null;
            float best = radius * radius;
            foreach (var unit in units)
            {
                if (unit.Busy || unit.District != district || !OwnsPair(unit) ||
                    !CommonServices.IsValid(unit.Officer) || unit.Officer.IsDead ||
                    !CommonServices.IsValid(unit.Vehicle) || unit.Vehicle.IsDead ||
                    CommonServices.IsInCustody(unit.Officer) || !IsDriver(unit) || ForeignOccupant(unit)) continue;
                float distance = DistanceSquared(unit.Vehicle.Position, destination);
                if (distance < best) { best = distance; nearest = unit; }
            }
            return nearest;
        }

        internal void ReleaseStopClaim(PatrolUnit unit, bool handoff)
        {
            if (!Contains(unit)) return;
            unit.Busy = false;
            if (handoff)
            {
                Transfer(unit);
                units.Remove(unit);
                return;
            }
            try
            {
                if (OwnsPair(unit) && IsDriver(unit) && !ForeignOccupant(unit) && !CommonServices.IsInCustody(unit.Officer))
                {
                    unit.RecoveryAttempts = 0;
                    BeginDriving(unit, Stopwatch.GetTimestamp());
                    return;
                }
                if (ForeignOccupant(unit) || CommonServices.IsInCustody(unit.Officer)) Transfer(unit);
                else Retire(unit);
            }
            catch { Transfer(unit); }
            units.Remove(unit);
        }
    }
}
