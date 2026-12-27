using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading;
using ApexCommon;
using ApexPatrol.Infrastructure;
using ApexPatrol.Integrations;
using ApexPatrol.Traffic;
using ApexPatrol.Incidents;
using Rage;
using Rage.Native;

namespace ApexPatrol.Interaction
{
    // Menu callbacks enqueue one command; all scene mutations occur on the duty fiber.
    internal sealed class PlayerResponseCoordinator
    {
        private readonly TrafficStopController traffic;
        private readonly AmbientIncidentController incidents;
        private readonly DispatchIntegration dispatch;
        private IPlayerScene selected, responding;
        private Guid selectedId, responseId;
        private readonly HashSet<Guid> announced = new HashSet<Guid>();
        private SceneAction? pending;
        private Guid pendingId;
        private bool cycle, closed;
        private long nextAlert;
        private int blip;
        internal string Description { get; private set; } = "No active scenes.";
        internal PlayerResponseCoordinator(TrafficStopController traffic, AmbientIncidentController incidents, DispatchIntegration dispatch)
        { this.traffic = traffic; this.incidents = incidents; this.dispatch = dispatch; }

        internal void Cycle() { if (!closed) cycle = true; }
        internal void Queue(SceneAction action)
        {
            if (!closed && selectedId != Guid.Empty && !pending.HasValue)
            { pending = action; pendingId = selectedId; }
        }

        internal bool Update(bool allowActions)
        {
            if (closed) return false;
            bool nativePursuitRequested = false;
            try
            {
                if (!allowActions) { ResetSelection(); return false; }
                Ped player = Game.LocalPlayer.Character;
                if (!CommonServices.IsValid(player) || player.IsDead) { ResetSelection(); return false; }
                var scenes = new List<IPlayerScene>();
                if (traffic.IsAvailable) scenes.Add(traffic);
                scenes.AddRange(incidents.PlayerScenes());
                scenes = scenes.OrderBy(x => x.IsUrgent ? 0 : 1)
                    .ThenBy(x => Vector3.DistanceSquared(player.Position, x.Location)).ToList();

                responding = scenes.FirstOrDefault(x => x.SceneId == responseId && x.IsAccepted);
                if (responding == null) { responseId = Guid.Empty; ClearRoute(); }
                if (scenes.Count == 0) { ResetSelection(); return false; }

                int index = scenes.FindIndex(x => x.SceneId == selectedId);
                if (cycle) { index = (index + 1) % scenes.Count; cycle = false; }
                if (index < 0) index = 0;
                selected = scenes[index];
                selectedId = selected.SceneId;

                if (pending.HasValue)
                {
                    var action = pending.Value;
                    var target = scenes.FirstOrDefault(x => x.SceneId == pendingId);
                    pending = null;
                    if (target != null)
                    {
                        if (action == SceneAction.Respond && responding != null && responding.SceneId != target.SceneId)
                            NotificationHelper.DisplayWarning("ApexPatrol", "Cancel your current response first.");
                        else
                        {
                            nativePursuitRequested = action == SceneAction.JoinPursuit;
                            string result = target.Execute(action, player);
                            NotificationHelper.DisplayStatus("ApexPatrol", result, 6500);
                            if (action == SceneAction.Respond && target.IsAvailable && target.IsAccepted)
                            { responding = target; responseId = target.SceneId; }
                            if (responseId == target.SceneId && (!target.IsAvailable || !target.IsAccepted))
                            { responding = null; responseId = Guid.Empty; ClearRoute(); }
                        }
                    }
                    else NotificationHelper.DisplayStatus("ApexPatrol", "That scene is no longer available.");
                }

                if (responding != null && responding.IsAvailable && responding.IsAccepted)
                {
                    Vector3 pos = responding.Location;
                    if (blip == 0)
                    {
                        blip = NativeFunction.Natives.ADD_BLIP_FOR_COORD<int>(pos.X, pos.Y, pos.Z);
                        if (blip != 0) NativeFunction.Natives.SET_BLIP_ROUTE(blip, true);
                    }
                    else NativeFunction.Natives.SET_BLIP_COORDS(blip, pos.X, pos.Y, pos.Z);
                }
                else ClearRoute();

                // Retain only current scene IDs, bounded by existing active-scene caps.
                announced.RemoveWhere(id => !scenes.Any(x => x.SceneId == id));
                var offer = scenes.FirstOrDefault(x => !announced.Contains(x.SceneId));
                long now = Stopwatch.GetTimestamp();
                if (offer != null && responding == null && now >= nextAlert && dispatch.CanNotify())
                {
                    announced.Add(offer.SceneId);
                    nextAlert = now + 30L * Stopwatch.Frequency;
                    NotificationHelper.DisplayWarning("ApexPatrol", offer.Title + " nearby. Open management menu to respond.");
                }
                Description = selected.IsAvailable ? selected.Title + " | " +
                    Math.Round(Math.Sqrt(Vector3.DistanceSquared(player.Position, selected.Location))) + " m" +
                    (selected.IsAccepted ? " | Responding" : "") + "\nScene " + (index + 1) + "/" + scenes.Count +
                    (responding != null && responding.SceneId != selectedId ? "\nGPS: " + responding.Title : "") :
                    "Scene ended. Select another.";
            }
            catch (ThreadAbortException) { throw; }
            catch (Exception ex)
            {
                Game.LogTrivial("[ApexPatrol] Player response error: " + ex.Message);
                ResetSelection();
            }
            return nativePursuitRequested;
        }

        private void ClearRoute()
        {
            int owned = blip;
            blip = 0;
            if (owned == 0) return;
            SafeExecution.TryInvoke("ApexPatrol.ResponseBlip", () =>
            {
                if (!NativeFunction.Natives.DOES_BLIP_EXIST<bool>(owned)) return;
                NativeFunction.Natives.SET_BLIP_ROUTE(owned, false);
                NativeFunction.Natives.REMOVE_BLIP(ref owned);
            });
        }

        private void ResetSelection()
        {
            pending = null; cycle = false; announced.Clear();
            selected = responding = null;
            selectedId = responseId = Guid.Empty;
            Description = "No active scenes.";
            ClearRoute();
        }

        internal void Close() { if (closed) return; closed = true; ResetSelection(); }
    }
}
