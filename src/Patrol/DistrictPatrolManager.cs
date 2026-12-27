using System;
using System.Diagnostics;
using ApexPatrol.Configuration;
using ApexPatrol.Districts;
using Rage;
using Rage.Native;

namespace ApexPatrol.Patrol
{
    internal sealed class DistrictPatrolManager
    {
        private readonly DistrictCatalog catalog;
        private readonly PatrolSettings options;
        private long nextSample;
        private string lastLoggedDistrict;
        private DistrictProfile confirmed;
        private DistrictProfile candidate;
        private int samples;
        internal PatrolPlan Current { get; private set; }

        internal DistrictPatrolManager(PatrolSettings options)
        {
            this.options = options;
            catalog = new DistrictCatalog();
        }

        internal void Update(bool admissionAllowed)
        {
            if (!options.EnableDistrictPatrol) { Current = null; return; }
            long now = Stopwatch.GetTimestamp();
            if (!admissionAllowed && Current != null && Current.CanSpawn)
                Current = new PatrolPlan(Current.District, Current.Zone, Current.TargetUnits,
                    Current.CrimeWeight, Current.TrafficWeight, Current.CommunityWeight, false);
            if (now < nextSample) return;
            nextSample = now + (long)options.DistrictRefreshSeconds * Stopwatch.Frequency;

            try
            {
                Ped player = Game.LocalPlayer.Character;
                if (player == null || !player.Exists() || player.IsDead) { Invalidate(); return; }
                Vector3 pos = player.Position;
                string zone = NativeFunction.Natives.GET_NAME_OF_ZONE<string>(pos.X, pos.Y, pos.Z);
                int hour = NativeFunction.Natives.GET_CLOCK_HOURS<int>();
                DistrictProfile observed = catalog.Resolve(zone);
                if (observed == DistrictCatalog.Unknown) { Invalidate(); return; }

                if (candidate != observed) { candidate = observed; samples = 1; }
                else samples = Math.Min(2, samples + 1);
                if (samples >= 2) confirmed = observed;
                // Suspend new units at district boundaries until the location is stable.
                if (samples < 2 || confirmed != observed) { Current = null; return; }

                bool night = hour >= 22 || hour < 6;
                int cap = Math.Min(options.MaxPatrolUnits, options.MaxOwnedEntities / 2);
                int target = Math.Min(cap, Scale(confirmed.Units, options.ActivityPercent, 100));
                int crime = Scale(confirmed.CrimeWeight, options.ActivityPercent, night ? 120 : 100);
                int traffic = Scale(confirmed.TrafficWeight, options.ActivityPercent, night ? 65 : 100);
                int community = Scale(confirmed.CommunityWeight, options.ActivityPercent, night ? 70 : 100);
                Current = new PatrolPlan(confirmed, zone, target, crime, traffic, community,
                    admissionAllowed && target > 0);
                if (lastLoggedDistrict != confirmed.Id)
                {
                    lastLoggedDistrict = confirmed.Id;
                    Game.LogTrivial("[ApexPatrol] District: " + confirmed.Id + " / " +
                        confirmed.Agency + " / target patrol units: " + target);
                }
            }
            catch (Exception ex)
            {
                Invalidate();
                Game.LogTrivial("[ApexPatrol] District sample unavailable: " + ex.Message);
            }
        }

        internal bool MatchesDistrict(Vector3 position, DistrictProfile profile)
        {
            string zone = NativeFunction.Natives.GET_NAME_OF_ZONE<string>(position.X, position.Y, position.Z);
            return catalog.Resolve(zone) == profile;
        }

        private void Invalidate()
        {
            Current = null;
            confirmed = null;
            candidate = null;
            samples = 0;
        }

        private static int Scale(int value, int activity, int timeFactor)
        {
            return Math.Min(100, (int)Math.Round(value * activity * timeFactor / 10000.0,
                MidpointRounding.AwayFromZero));
        }
    }
}
