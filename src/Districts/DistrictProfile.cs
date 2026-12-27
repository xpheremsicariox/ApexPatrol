using System;

namespace ApexPatrol.Districts
{
    internal enum PatrolAgency { None, LSPD, LSSD, HighwayPatrol }

    internal sealed class DistrictProfile
    {
        internal readonly string Id;
        internal readonly PatrolAgency Agency;
        internal readonly int Units;
        internal readonly int CrimeWeight;
        internal readonly int TrafficWeight;
        internal readonly int CommunityWeight;

        internal DistrictProfile(string id, PatrolAgency agency, int units, int crime, int traffic, int community)
        {
            Id = id;
            Agency = agency;
            Units = Clamp(units, 0, 12);
            CrimeWeight = Clamp(crime, 0, 100);
            TrafficWeight = Clamp(traffic, 0, 100);
            CommunityWeight = Clamp(community, 0, 100);
        }

        private static int Clamp(int value, int min, int max)
        {
            return Math.Max(min, Math.Min(max, value));
        }
    }
}
