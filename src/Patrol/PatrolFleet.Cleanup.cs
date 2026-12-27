using System;
using System.Collections.Generic;
using System.Diagnostics;
using ApexPatrol.Configuration;
using ApexPatrol.Districts;
using ApexPatrol.Entities;
using Rage;
using ApexPatrol.Infrastructure;
using ApexPatrol.Integrations;
using Rage.Native;

namespace ApexPatrol.Patrol
{
    internal sealed partial class PatrolFleet
    {
        private void Transfer(PatrolUnit unit)
        {
            registry.Transfer(unit.OfficerId);
            registry.Transfer(unit.VehicleId);
        }

        private void Retire(PatrolUnit unit)
        {
            registry.RequestRelease(unit.OfficerId);
            registry.RequestRelease(unit.VehicleId);
        }

        internal void SuspendForPursuit(PursuitCompatibility compatibility)
        {
            if (closed) return;
            ReleaseModels();
            foreach (PatrolUnit unit in units)
            {
                try
                {
                    if (compatibility.Protects(unit.Officer) || compatibility.Protects(unit.Vehicle) ||
                        ForeignOccupant(unit) || CommonServices.IsInCustody(unit.Officer))
                        Transfer(unit);
                    else Retire(unit);
                }
                catch { Transfer(unit); }
            }
            units.Clear();
        }

        internal void Close()
        {
            if (closed) return;
            closed = true;
            ReleaseModels();
            foreach (PatrolUnit unit in units)
            {
                try
                {
                    if (ForeignOccupant(unit) || CommonServices.IsInCustody(unit.Officer)) Transfer(unit);
                    else Retire(unit);
                }
                catch { Transfer(unit); }
            }
            units.Clear();
        }

        private static float DistanceSquared(Vector3 a, Vector3 b)
        {
            float x = a.X - b.X, y = a.Y - b.Y, z = a.Z - b.Z;
            return x * x + y * y + z * z;
        }
    }
}
