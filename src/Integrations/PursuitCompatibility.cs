using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading;
using ApexCommon;
using ApexPatrol.Configuration;
using ApexPatrol.Infrastructure;
using LSPD_First_Response.Mod.API;
using Rage;

namespace ApexPatrol.Integrations
{
    // Native LSPDFR pursuit ownership is authoritative. Do not rely on static
    // ApexSuiteBus values being shared across RPH application domains.
    internal sealed class PursuitCompatibility
    {
        private readonly PatrolSettings options;
        private HashSet<uint> protectedHandles = new HashSet<uint>();
        private long resumeAfter;
        private string lastStatus;

        internal bool Active { get; private set; }
        internal bool Reliable { get; private set; } = true;
        internal bool BlocksAdmission
        {
            get { return !Reliable || Active || Stopwatch.GetTimestamp() < resumeAfter; }
        }

        internal PursuitCompatibility(PatrolSettings options) { this.options = options; }

        internal void Refresh()
        {
            if (!options.RespectLspdfrPursuits)
            {
                Active = false; Reliable = true; resumeAfter = 0; protectedHandles.Clear();
                Report("Disabled by configuration");
                return;
            }
            try
            {
                var pursuit = Functions.GetActivePursuit();
                bool running = pursuit != null && Functions.IsPursuitStillRunning(pursuit);
                var next = new HashSet<uint>();
                if (running)
                {
                    var cops = Functions.GetPursuitCops(pursuit);
                    var suspects = Functions.GetPursuitPeds(pursuit);
                    if (cops == null || suspects == null)
                        throw new InvalidOperationException("Pursuit membership unavailable");
                    AddParticipants(next, cops);
                    AddParticipants(next, suspects);
                    resumeAfter = Stopwatch.GetTimestamp() +
                        (long)options.PursuitResumeSeconds * Stopwatch.Frequency;
                }
                protectedHandles = next;
                Active = running;
                Reliable = true;
                Report(running ? "Yielding to active LSPDFR pursuit" :
                    BlocksAdmission ? "Post-pursuit cooldown" : "Normal ambient patrol");
            }
            catch (ThreadAbortException) { throw; }
            catch (Exception)
            {
                // Preserve the last known member set. No new scene or AI task
                // is issued until the pursuit API responds successfully again.
                Reliable = false;
                Report("Pursuit state uncertain; ambient work paused");
            }
        }

        private static void AddParticipants(HashSet<uint> handles, Ped[] participants)
        {
            foreach (Ped ped in participants)
            {
                if (!CommonServices.IsValid(ped)) continue;
                handles.Add(ped.Handle.Value);
                if (ped.IsInAnyVehicle(false) && CommonServices.IsValid(ped.CurrentVehicle))
                    handles.Add(ped.CurrentVehicle.Handle.Value);
            }
        }

        internal bool Protects(Entity entity)
        {
            return CommonServices.IsValid(entity) && (!Reliable || protectedHandles.Contains(entity.Handle.Value));
        }

        private void Report(string status)
        {
            if (lastStatus == status) return;
            lastStatus = status;
            SafeExecution.TryInvoke("ApexPatrol.PursuitCompatibility", () =>
                SuiteDiagnostics.SetIntegrationStatus("ApexPatrol", "ApexTactics / LSPDFR priority", status));
        }
    }
}
