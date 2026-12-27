using System;
using System.Diagnostics;
using System.Threading;
using ApexCommon;
using ApexPatrol.Configuration;
using ApexPatrol.Infrastructure;
using ApexPatrol.Integrations;
using ApexPatrol.Patrol;
using Rage;
using Rage.Native;

namespace ApexPatrol.Assistance
{
    internal enum AssistanceStatus { EnRoute, OnScene, ProviderRequested, Unavailable, TimedOut, Released }

    // One session-owned request at a time. Never adopts external backup entities.
    internal sealed class AssistanceTicket
    {
        internal readonly PatrolUnit Primary;
        internal readonly Vector3 Destination;
        internal readonly long Deadline;
        internal PatrolUnit Backup;
        internal AssistanceStatus Status;
        internal AssistanceTicket(PatrolUnit primary, Vector3 destination, long deadline)
        {
            Primary = primary; Destination = destination; Deadline = deadline;
            Status = AssistanceStatus.Unavailable;
        }
    }

    internal sealed partial class AssistanceCoordinator
    {
        private readonly PatrolSettings options;
        private readonly PatrolFleet fleet;
        private readonly DispatchIntegration dispatch;
        private AssistanceTicket active;
        private long nextAllowed;
        private bool closed;

        internal AssistanceCoordinator(PatrolSettings options, PatrolFleet fleet, DispatchIntegration dispatch)
        { this.options = options; this.fleet = fleet; this.dispatch = dispatch; }

        internal AssistanceTicket Request(PatrolUnit primary, Vector3 destination, string reason, bool pressure)
        {
            if (closed || !options.EnableOfficerAssistance || pressure || primary == null ||
                !fleet.OwnsPair(primary) || !primary.Busy || active != null ||
                Stopwatch.GetTimestamp() < nextAllowed) return null;
            var ticket = new AssistanceTicket(primary, destination, After(options.AssistanceTimeoutSeconds));
            active = ticket;
            nextAllowed = After(options.AssistanceCooldownSeconds);
            Game.LogTrivial("[ApexPatrol] Officer assistance requested: " + reason);
            try
            {
                Ped player = Game.LocalPlayer.Character;
                bool playerNearby = CommonServices.IsValid(player) &&
                    Distance(player.Position, destination) <= options.PlayerAssistanceRadius;
                if (options.NotifyPlayerAssistance && playerNearby && dispatch.CanNotify())
                    NotificationHelper.DisplayWarning("ApexPatrol", "Nearby officer requests assistance: " + reason);
                // Internal responders use a bounded, normal driving task. They stay seated.
                var backup = fleet.FindNearestAvailableUnit(primary.District, destination, 220f);
                if (backup != null)
                {
                    backup.Busy = true;
                    ticket.Backup = backup;
                    ticket.Status = AssistanceStatus.EnRoute;
                    NativeFunction.Natives.TASK_VEHICLE_DRIVE_TO_COORD_LONGRANGE(backup.Officer,
                        backup.Vehicle, destination.X, destination.Y, destination.Z, 12f, 786603, 18f);
                    return ticket;
                }
                // Ultimate Backup is player-centered. Only permit the shared bridge near the player.
                if (options.EnableExternalBackup && playerNearby)
                {
                    string provider;
                    var result = dispatch.RequestPatrol(destination, out provider);
                    if (closed || active != ticket) return ticket;
                    Game.LogTrivial("[ApexPatrol] External backup: " + (provider ?? "None") + " / " + result);
                    // An invoked provider may already have dispatched. Never issue another request.
                    if (result != BackupRequestStatus.Unavailable && result != BackupRequestStatus.Declined)
                    { ticket.Status = AssistanceStatus.ProviderRequested; return ticket; }
                }
                active = null;
                return ticket;
            }
            catch (ThreadAbortException) { throw; }
            catch (Exception ex)
            {
                Game.LogTrivial("[ApexPatrol] Assistance request failed: " + ex.Message);
                Release(ticket, false);
                return ticket;
            }
        }

        internal void Update()
        {
            var ticket = active;
            if (closed || ticket == null) return;
            try
            {
                if (!fleet.OwnsPair(ticket.Primary))
                { Release(ticket, true); return; }
                if (Stopwatch.GetTimestamp() >= ticket.Deadline && ticket.Status != AssistanceStatus.OnScene)
                {
                    Release(ticket, false);
                    ticket.Status = AssistanceStatus.TimedOut;
                    return;
                }
                if (ticket.Backup == null) return;
                if (!fleet.HasDriver(ticket.Backup))
                { Release(ticket, true); return; }
                if (ticket.Status == AssistanceStatus.EnRoute &&
                    Distance(ticket.Backup.Vehicle.Position, ticket.Destination) <= 28f &&
                    ticket.Backup.Vehicle.Speed < 2f)
                {
                    ticket.Status = AssistanceStatus.OnScene;
                    Game.LogTrivial("[ApexPatrol] Local backup on scene.");
                }
            }
            catch (ThreadAbortException) { throw; }
            catch (Exception ex)
            {
                Game.LogTrivial("[ApexPatrol] Assistance update failed: " + ex.Message);
                Release(ticket, true);
            }
        }

        internal void Release(AssistanceTicket ticket, bool handoff)
        {
            if (ticket == null || active != ticket) return;
            active = null;
            ticket.Status = AssistanceStatus.Released;
            var backup = ticket.Backup;
            ticket.Backup = null;
            if (backup != null && fleet.Contains(backup))
                SafeExecution.TryInvoke("ApexPatrol.BackupRelease", () => fleet.ReleaseStopClaim(backup, handoff));
        }

        internal void SuspendForPursuit()
        {
            // Fleet claims have already been retired or transferred.
            Release(active, true);
        }

        internal void Close()
        {
            if (closed) return;
            closed = true;
            Release(active, false);
        }

        private static long After(int seconds) { return Stopwatch.GetTimestamp() + (long)seconds * Stopwatch.Frequency; }
        private static float Distance(Vector3 a, Vector3 b)
        {
            float x = a.X - b.X, y = a.Y - b.Y, z = a.Z - b.Z;
            return (float)Math.Sqrt(x * x + y * y + z * z);
        }
    }
}
