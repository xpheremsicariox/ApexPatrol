using System;
using ApexPatrol.Configuration;
using ApexPatrol.Patrol;

namespace ApexPatrol.Incidents
{
    internal enum IncidentKind { Disturbance, SuspiciousPerson, RoadsideBreakdown }

    internal static class IncidentSelector
    {
        internal static bool TrySelect(Random random, PatrolSettings options, PatrolPlan plan, out IncidentKind kind)
        {
            int disturbance = options.DisturbanceWeight * plan.CommunityWeight;
            int suspicious = options.SuspiciousPersonWeight * plan.CrimeWeight;
            int breakdown = options.BreakdownWeight * plan.TrafficWeight;
            int total = disturbance + suspicious + breakdown;
            kind = IncidentKind.Disturbance;
            if (total == 0) return false;
            // District activity influences selection and probability of a new encounter.
            int probability = Math.Min(100, Math.Max(plan.CrimeWeight,
                Math.Max(plan.CommunityWeight, plan.TrafficWeight)));
            if (random.Next(100) >= probability) return false;
            int roll = random.Next(total);
            if (roll < disturbance) return true;
            kind = roll < disturbance + suspicious ? IncidentKind.SuspiciousPerson : IncidentKind.RoadsideBreakdown;
            return true;
        }
    }
}
