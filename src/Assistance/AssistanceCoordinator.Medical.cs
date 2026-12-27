using System;
using System.Diagnostics;
using System.Threading;
using ApexCommon;
using ApexPatrol.Infrastructure;
using Rage;
using Rage.Native;

namespace ApexPatrol.Assistance
{
    internal sealed partial class AssistanceCoordinator
    {
        private long nextMedicalAllowed;

        internal bool TryRequestMedical(Ped patient, bool pressure)
        {
            if (closed || !options.EnableOfficerAssistance || !options.EnableMedicalAssistance ||
                pressure || Stopwatch.GetTimestamp() < nextMedicalAllowed ||
                !CommonServices.IsValid(patient) || patient.IsDead ||
                CommonServices.IsInCustody(patient)) return false;
            try
            {
                int health = NativeFunction.Natives.GET_ENTITY_HEALTH<int>(patient);
                int max = NativeFunction.Natives.GET_PED_MAX_HEALTH<int>(patient);
                if (health <= 0 || max <= 100 || health >= 100 + (max - 100) * 0.5f) return false;
                Ped player = Game.LocalPlayer.Character;
                if (!CommonServices.IsValid(player) ||
                    Distance(player.Position, patient.Position) > options.PlayerAssistanceRadius) return false;
                // Set cooldown before provider invocation: do not retry a possibly submitted request.
                nextMedicalAllowed = After(options.AssistanceCooldownSeconds);
                if (options.NotifyPlayerAssistance && dispatch.CanNotify())
                    NotificationHelper.DisplayWarning("ApexPatrol", "Nearby injured person requires medical assistance.");
                if (!options.EnableExternalBackup) return false;
                string provider;
                BackupRequestStatus result = dispatch.RequestMedical(patient.Position, out provider);
                Game.LogTrivial("[ApexPatrol] Medical request: " + (provider ?? "None") + " / " + result);
                return result == BackupRequestStatus.Accepted || result == BackupRequestStatus.Submitted ||
                    result == BackupRequestStatus.Unconfirmed;
            }
            catch (ThreadAbortException) { throw; }
            catch (Exception ex)
            {
                Game.LogTrivial("[ApexPatrol] Medical dispatch failed: " + ex.Message);
                return false;
            }
        }
    }
}
