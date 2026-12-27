using System;
using ApexCommon;
using Rage;

namespace ApexPatrol.Integrations
{
    internal static class CommonBridgeExtensions
    {
        public static bool IsProtectedUnit(Ped ped)
        {
            if (ped == null || !ped.Exists())
                return false;

            try
            {
                if (PolicingRedefinedBridge.IsAvailable)
                {
                    if (PolicingRedefinedBridge.IsPedPartner(ped) || PolicingRedefinedBridge.IsPedBackupPed(ped))
                        return true;
                }
            }
            catch
            {
                // Keep patrol safety checks non-fatal if optional bridge state is unavailable.
            }

            return false;
        }

        public static bool TrySilenceVehicleOnExit(Vehicle vehicle, bool keepLightingActive = true)
        {
            if (vehicle == null || !vehicle.Exists())
                return false;

            try
            {
                if (ElsCompatibilityBridge.IsElsAsiInstalled && ElsCompatibilityBridge.IsElsControlledVehicle(vehicle))
                {
                    return ElsCompatibilityBridge.TrySilencePlayerVehicleOnExit(vehicle, vehicle.IsSirenOn && !vehicle.IsSirenSilent, vehicle.IsSirenOn);
                }
            }
            catch
            {
                // Fallback to caller-handled siren logic.
            }

            return false;
        }
    }
}
