using System;
using System.Diagnostics;
using System.Threading;
using ApexCommon;
using ApexPatrol.Configuration;
using Rage;

namespace ApexPatrol.Integrations
{
    // Session-scoped policy over ApexCommon's actual provider bridges.
    // The voice bridge is radio awareness, not a live-dispatch incident API.
    internal sealed class DispatchIntegration
    {
        private readonly PatrolSettings options;
        private long nextDiagnostics;
        private string lastVoice, lastTraffic;
        private bool closed;

        internal DispatchIntegration(PatrolSettings options)
        {
            this.options = options;
        }

        internal void Update()
        {
            if (closed || !options.EnableDispatchIntegration) return;
            if (options.EnableRadioAwareness)
                SafeExecution.TryInvoke("ApexPatrol.Radio", () => VoiceDispatchBridge.UpdatePttState());
            long now = Stopwatch.GetTimestamp();
            if (now < nextDiagnostics) return;
            nextDiagnostics = now + 10L * Stopwatch.Frequency;
            SafeExecution.TryInvoke("ApexPatrol.IntegrationStatus", () =>
            {
                string voice = options.EnableRadioAwareness ?
                    VoiceDispatchBridge.ActiveProvider.ToString() + " (radio detection only)" : "Disabled";
                string traffic = PolicingRedefinedBridge.IsAvailable ?
                    "Traffic API detected; no automatic area requests" : "Traffic API unavailable";
                if (voice != lastVoice)
                {
                    SuiteDiagnostics.SetIntegrationStatus("ApexPatrol", "Voice dispatch", voice);
                    lastVoice = voice;
                }
                if (traffic != lastTraffic)
                {
                    SuiteDiagnostics.SetIntegrationStatus("ApexPatrol", "Policing Redefined", traffic);
                    lastTraffic = traffic;
                }
            });
        }

        internal bool CanNotify()
        {
            if (closed) return false;
            if (!options.EnableDispatchIntegration || !options.EnableRadioAwareness ||
                !options.DeferDuringRadio) return true;
            try { return !VoiceDispatchBridge.UpdatePttState(); }
            catch (ThreadAbortException) { throw; }
            catch (Exception ex)
            {
                Game.LogTrivial("[ApexPatrol] Radio state unavailable: " + ex.Message);
                return false;
            }
        }

        internal BackupRequestStatus RequestPatrol(Vector3 destination, out string provider)
        {
            return Request(destination, false, out provider);
        }

        internal BackupRequestStatus RequestMedical(Vector3 destination, out string provider)
        {
            return Request(destination, true, out provider);
        }

        private BackupRequestStatus Request(Vector3 destination, bool medical, out string provider)
        {
            provider = null;
            if (closed || !options.EnableDispatchIntegration || !options.EnableExternalBackup ||
                !Finite(destination.X) || !Finite(destination.Y) || !Finite(destination.Z))
                return BackupRequestStatus.Unavailable;

            // Sample radio state immediately before invoking a provider. Suppressed requests
            // are not queued or retried; a later encounter can make a new request.
            if (!CanNotify())
            {
                Report(medical, "Suppressed: radio busy or unavailable");
                return BackupRequestStatus.Unavailable;
            }

            BackupRequestStatus status;
            try
            {
                // Provider preference, signature checks and fallback remain in ApexCommon.
                status = medical ? BackupDispatchBridge.RequestAmbulance(destination, out provider) :
                    BackupDispatchBridge.RequestPatrol(destination, out provider);
            }
            catch (ThreadAbortException) { throw; }
            catch (Exception ex)
            {
                // Failure may have occurred after dispatch; never issue a second request.
                Game.LogTrivial("[ApexPatrol] External dispatch outcome unknown: " + ex.Message);
                status = BackupRequestStatus.Unconfirmed;
            }
            Report(medical, (provider ?? "No confirmed provider") + ": " + status);
            return status;
        }

        private static void Report(bool medical, string message)
        {
            SafeExecution.TryInvoke("ApexPatrol.DispatchStatus", () =>
                SuiteDiagnostics.SetIntegrationStatus("ApexPatrol", medical ? "Medical dispatch" : "Patrol dispatch", message));
        }

        internal void Close() { closed = true; }

        private static bool Finite(float value)
        { return !float.IsNaN(value) && !float.IsInfinity(value); }
    }
}
