using ApexPatrol.Districts;

namespace ApexPatrol.Patrol
{
    internal sealed class PatrolPlan
    {
        internal readonly DistrictProfile District;
        internal readonly string Zone;
        internal readonly int TargetUnits;
        internal readonly int CrimeWeight;
        internal readonly int TrafficWeight;
        internal readonly int CommunityWeight;
        internal readonly bool CanSpawn;

        internal PatrolPlan(DistrictProfile district, string zone, int target, int crime,
            int traffic, int community, bool canSpawn)
        {
            District = district;
            Zone = zone;
            TargetUnits = target;
            CrimeWeight = crime;
            TrafficWeight = traffic;
            CommunityWeight = community;
            CanSpawn = canSpawn;
        }
    }
}
