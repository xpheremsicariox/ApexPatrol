using System;
using System.Collections.Generic;
using System.Drawing;
using Rage;
using Rage.Native;

namespace ApexPatrol.Patrol
{
    internal sealed class PatrolBlipController
    {
        private readonly Dictionary<uint, Blip> blips = new Dictionary<uint, Blip>();

        internal void Sync(IEnumerable<Vehicle> activePatrolVehicles, bool enabled, float scale = 0.55f, int alpha = 140)
        {
            if (!enabled)
            {
                Clear();
                return;
            }

            var aliveHandles = new HashSet<uint>();
            if (activePatrolVehicles != null)
            {
                foreach (var veh in activePatrolVehicles)
                {
                    if (veh == null || !veh.Exists())
                        continue;

                    uint handle = veh.Handle.Value;
                    aliveHandles.Add(handle);

                    if (!blips.TryGetValue(handle, out Blip blip) || blip == null || !blip.Exists())
                    {
                        blip = veh.AttachBlip();
                        if (blip != null && blip.Exists())
                        {
                            blip.IsFriendly = true;
                            NativeFunction.Natives.SET_BLIP_AS_SHORT_RANGE(blip, true);
                            blip.Scale = Math.Max(0.35f, Math.Min(1.2f, scale));
                            blip.Color = Color.CornflowerBlue;
                            blip.Alpha = Math.Max(30, Math.Min(255, alpha)) / 255.0f;
                            blips[handle] = blip;
                        }
                    }
                }
            }

            var stale = new List<uint>();
            foreach (var pair in blips)
            {
                if (!aliveHandles.Contains(pair.Key) || pair.Value == null || !pair.Value.Exists())
                {
                    try
                    {
                        if (pair.Value != null && pair.Value.Exists())
                            NativeFunction.Natives.REMOVE_BLIP(pair.Value);
                    }
                    catch
                    {
                        // Ignore cleanup errors on already-removed entities.
                    }
                    stale.Add(pair.Key);
                }
            }

            foreach (uint key in stale)
                blips.Remove(key);
        }

        internal void Clear()
        {
            foreach (var pair in blips)
            {
                try
                {
                    if (pair.Value != null && pair.Value.Exists())
                        NativeFunction.Natives.REMOVE_BLIP(pair.Value);
                }
                catch
                {
                    // Safe teardown.
                }
            }
            blips.Clear();
        }
    }
}
