using System;
using Rage;
using ApexPatrol.Districts;

namespace ApexPatrol.Patrol
{
    internal sealed class PatrolUnit
    {
        internal Guid OfficerId;
        internal Guid VehicleId;
        internal Ped Officer;
        internal Vehicle Vehicle;
        internal DistrictProfile District;
        internal long StationarySince;
        internal long NextTaskAt;
        internal int RecoveryAttempts;
        // Later encounter controllers must claim a unit before overriding its driving task.
        internal bool Busy;
    }
}
