using System;
using System.Diagnostics;
using ApexPatrol.Infrastructure;
using ApexPatrol.Interaction;
using Rage;
using Rage.Native;

namespace ApexPatrol.Incidents
{
    internal sealed partial class AmbientIncident : IPlayerScene
    {
        private long responseUntil;
        private bool nearbyOfferUsed, interviewed, explicitlyAccepted;
        private bool PlayerHolding => Stopwatch.GetTimestamp() < responseUntil;
        public Guid SceneId => incidentId;
        public string Title => kind == IncidentKind.RoadsideBreakdown ? "Motorist assistance" :
            kind == IncidentKind.Disturbance ? "Public disturbance" : "Suspicious person";
        public bool IsAvailable => !Finished && stage != Stage.Streaming && stage != Stage.Returning &&
            stage != Stage.MedicalWait && ValidActors();
        public bool IsAccepted => explicitlyAccepted && PlayerHolding;
        public bool IsUrgent => stage == Stage.AwaitingAssistance || kind == IncidentKind.Disturbance;
        public Vector3 Location => Site;

        private void OfferNearbyContact(Ped player)
        {
            if (!nearbyOfferUsed && Distance(player.Position, Site) <= 18f)
            {
                nearbyOfferUsed = true;
                if (!PlayerHolding) responseUntil = After(25);
            }
        }

        public string Execute(SceneAction action, Ped player)
        {
            if (!IsAvailable || !CommonServices.IsValid(player) || player.IsDead) return "Scene no longer available.";
            if (VehicleOccupied() || CommonServices.IsInCustody(first) || CommonServices.IsInCustody(second))
                return "Scene already controlled by another officer.";
            if (action == SceneAction.Respond)
            {
                if (IsAccepted) return "Response already accepted.";
                responseUntil = After(120); nearbyOfferUsed = true; explicitlyAccepted = true;
                deadline = Math.Max(deadline, responseUntil);
                return "Responding. GPS route set; approach the scene.";
            }
            if (action == SceneAction.Decline)
            { responseUntil = 0; explicitlyAccepted = false; nearbyOfferUsed = true; stageDeadline = Math.Max(stageDeadline, After(5)); return "Response cancelled."; }
            if (action == SceneAction.JoinPursuit || action == SceneAction.Citation) return "Not applicable to this incident.";
            if (Distance(player.Position, Site) > 10f || player.IsInAnyVehicle(false))
                return "Approach the incident on foot (within 10 m).";
            if (!PlayerHolding) { responseUntil = After(45); deadline = Math.Max(deadline, responseUntil); }
            if (action == SceneAction.Briefing)
                return unit == null ? "Dispatch: " + Title + ". No AI officer on scene yet." :
                    "Officer report: " + Title + ". Please check the civilian.";
            if (action == SceneAction.Interview)
            {
                if (Distance(player.Position, first.Position) > 5f &&
                    (!CommonServices.IsValid(second) || Distance(player.Position, second.Position) > 5f))
                    return "Move within 5 m of a civilian.";
                interviewed = true;
                return kind == IncidentKind.RoadsideBreakdown ? "Motorist: My car stopped running. I need roadside assistance." :
                    kind == IncidentKind.Disturbance ? "Witness: We had an argument. Nobody has reported an injury." :
                    "Civilian: I'm waiting here for a friend. No offence has been established.";
            }
            if (action == SceneAction.TakeOver)
            { Close(true, "player accepted scene takeover", true); return "Scene handed over to you. Use your policing tools."; }
            if (action == SceneAction.Resolve)
            {
                if (!interviewed) return "Speak with a civilian before clearing the incident.";
                if (kind == IncidentKind.RoadsideBreakdown)
                {
                    // Simulated roadside aid: restore engine operation only on our own stationary car.
                    if (!registry.Owns(vehicleId) || !CommonServices.IsValid(brokenCar) ||
                        brokenCar.IsDead || brokenCar.Speed > 0.5f || VehicleOccupied())
                        return "Vehicle cannot be safely assisted. Take over using your policing tools.";
                    NativeFunction.Natives.SET_VEHICLE_ENGINE_HEALTH(brokenCar, 1000f);
                    NativeFunction.Natives.SET_VEHICLE_UNDRIVEABLE(brokenCar, false);
                    NativeFunction.Natives.SET_VEHICLE_ENGINE_ON(brokenCar, true, true, false);
                }
                responseUntil = 0; explicitlyAccepted = false;
                if (unit != null && fleet.OwnsPair(unit)) FinishContact();
                else Close(false, "completed");
                return kind == IncidentKind.RoadsideBreakdown ? "Motorist assisted; incident cleared." : "Incident resolved by player.";
            }
            return "Action unavailable.";
        }
    }
}
