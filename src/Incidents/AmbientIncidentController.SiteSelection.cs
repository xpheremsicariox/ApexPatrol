using System;
using System.Collections.Generic;
using System.Diagnostics;
using ApexPatrol.Configuration;
using ApexPatrol.Districts;
using ApexPatrol.Entities;
using ApexPatrol.Patrol;
using Rage;
using Rage.Native;

namespace ApexPatrol.Incidents
{
    internal sealed partial class AmbientIncidentController
    {
        private bool FindSite(Vector3 player, Vector3 officer, DistrictProfile district, IncidentKind kind,
            out Vector3 site, out Vector3 roadside, out float heading)
        {
            site = default(Vector3); roadside = default(Vector3); heading = 0f;
            for (int i = 0; i < 4; i++)
            {
                double angle = random.NextDouble() * Math.PI * 2;
                float x = officer.X + (float)Math.Cos(angle) * 75f;
                float y = officer.Y + (float)Math.Sin(angle) * 75f;
                Vector3 node = default(Vector3), edge = default(Vector3), pedSite = default(Vector3); float h = 0f;
                if (!NativeFunction.Natives.GET_CLOSEST_VEHICLE_NODE_WITH_HEADING<bool>(
                    x, y, officer.Z, out node, out h, 1, 3f, 0)) continue;
                if (!NativeFunction.Natives.GET_ROAD_BOUNDARY_USING_HEADING<bool>(
                    node.X, node.Y, node.Z, h, out edge)) continue;
                if (!NativeFunction.Natives.GET_SAFE_COORD_FOR_PED<bool>(
                    edge.X, edge.Y, edge.Z, true, out pedSite, 0)) continue;
                float playerDistance = AmbientIncident.Distance(player, pedSite);
                if (playerDistance < 90f || playerDistance > options.PatrolDespawnRadius - 50f ||
                    AmbientIncident.Distance(officer, pedSite) > 140f ||
                    AmbientIncident.Distance(edge, pedSite) > 12f ||
                    Math.Abs(pedSite.Z - officer.Z) > 12f ||
                    !districts.MatchesDistrict(pedSite, district)) continue;
                if (NativeFunction.Natives.IS_SPHERE_VISIBLE<bool>(pedSite.X, pedSite.Y, pedSite.Z, 12f) ||
                    NativeFunction.Natives.IS_ANY_PED_NEAR_POINT<bool>(pedSite.X, pedSite.Y, pedSite.Z, 7f) ||
                    NativeFunction.Natives.IS_ANY_VEHICLE_NEAR_POINT<bool>(edge.X, edge.Y, edge.Z, 9f)) continue;
                bool overlaps = false;
                foreach (var incident in active)
                    if (!incident.Finished && AmbientIncident.Distance(incident.Site, pedSite) < 50f) overlaps = true;
                if (overlaps) continue;
                site = pedSite; roadside = edge; heading = h;
                return true;
            }
            return false;
        }
    }
}
