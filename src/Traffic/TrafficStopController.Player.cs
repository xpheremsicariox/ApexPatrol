using System;
using System.Diagnostics;
using System.Threading;
using ApexPatrol.Behavior;
using ApexPatrol.Infrastructure;
using ApexPatrol.Interaction;
using LSPD_First_Response.Mod.API;
using Rage;
using Rage.Native;

namespace ApexPatrol.Traffic
{
    internal sealed partial class TrafficStopController : IPlayerScene
    {
        private Guid sceneId;
        private long responseUntil;
        private bool nearbyOfferUsed;
        private bool interviewed, explicitlyAccepted;
        private bool InteractionReady => state == State.Contact || state == State.AwaitingAssistance;
        private bool PlayerHolding => Stopwatch.GetTimestamp() < responseUntil;

        public Guid SceneId => sceneId;
        public string Title => state == State.Fleeing ? "AI pursuit - fleeing suspect" :
            boloReturn ? "BOLO vehicle - traffic stop" :
            state == State.AwaitingAssistance ? "Officer requests backup" : "AI traffic stop";
        public bool IsAvailable => !closed && claimed && sceneId != Guid.Empty &&
            (state == State.Fleeing || InteractionReady || state == State.Approaching || state == State.PullingOver ||
             state == State.Hesitating || state == State.ParkingOfficer) &&
            fleet.OwnsPair(unit) && registry.Owns(driverId) && registry.Owns(carId) &&
            CommonServices.IsValid(driver) && CommonServices.IsValid(car);
        public bool IsAccepted => explicitlyAccepted && PlayerHolding;
        public bool IsUrgent => state == State.Fleeing || state == State.AwaitingAssistance || boloReturn ||
            (InteractionReady && profile != null && (profile.Wanted || profile.Impaired));
        public Vector3 Location => car.Position;

        private void OfferNearbyContact(Ped player)
        {
            if (!nearbyOfferUsed && InteractionReady && Distance(player.Position, car.Position) <= 18f)
            {
                nearbyOfferUsed = true;
                if (!PlayerHolding) responseUntil = After(25);
            }
        }

        public string Execute(SceneAction action, Ped player)
        {
            if (!IsAvailable || !CommonServices.IsValid(player) || player.IsDead) return "Scene no longer available.";
            if (CommonServices.IsInCustody(driver) || ForeignOccupant()) return "Scene is controlled by another officer.";
            if (action == SceneAction.Respond)
            {
                if (IsAccepted) return "Response already accepted.";
                responseUntil = After(120);
                explicitlyAccepted = true;
                nearbyOfferUsed = true;
                return "Responding. GPS route set; approach the scene.";
            }
            if (action == SceneAction.Decline)
            { responseUntil = 0; explicitlyAccepted = false; nearbyOfferUsed = true; return "Response cancelled. AI resumes handling the scene."; }
            if (action == SceneAction.JoinPursuit)
            {
                if (state != State.Fleeing || !DriverSeated() || Distance(player.Position, car.Position) > 100f)
                    return "Get within 100 m of an active fleeing suspect.";
                var current = Functions.GetActivePursuit();
                if (current != null && Functions.IsPursuitStillRunning(current)) return "Another native pursuit is active.";
                Ped suspect = driver;
                // Relinquish all scripted tasks and ownership before native pursuit registration.
                End(true, "player requested native pursuit", true);
                try
                {
                    var pursuit = Functions.CreatePursuit();
                    Functions.AddPedToPursuit(pursuit, suspect);
                    Functions.SetPursuitIsActiveForPlayer(pursuit, true);
                    return "Native LSPDFR pursuit started. Take over the chase.";
                }
                catch (ThreadAbortException) { throw; }
                catch (Exception ex)
                {
                    Game.LogTrivial("[ApexPatrol] Native pursuit transfer uncertain: " + ex.Message);
                    return "Pursuit transfer unconfirmed. Use LSPDFR controls; no duplicate request issued.";
                }
            }
            if (!InteractionReady || car.Speed > 1f || Distance(player.Position, car.Position) > 8f ||
                player.IsInAnyVehicle(false)) return "Approach the stopped vehicle on foot (within 8 m).";
            if (!PlayerHolding) responseUntil = After(45);
            if (action == SceneAction.Briefing)
                return "Officer: observed speeding. " + (boloReturn ? "Vehicle matches our outstanding BOLO." : "Driver stopped for investigation.");
            if (action == SceneAction.Interview)
            {
                if (Distance(player.Position, driver.Position) > 5f) return "Move closer to the driver.";
                interviewed = true;
                return "Driver interview: " + (profile.Nervous ? "appears nervous. " : "cooperative. ") +
                    (profile.Impaired ? "Possible impairment. " : "No simulated impairment flag. ") +
                    (profile.Wanted || boloReturn ? "Simulated records: wanted/BOLO match." : "Simulated records: clear.");
            }
            if (action == SceneAction.TakeOver)
            {
                End(true, "player accepted scene takeover", true);
                return "Scene handed over. Use your LSPDFR or policing tools to continue.";
            }
            if (action == SceneAction.Resolve || action == SceneAction.Citation)
            {
                if (!interviewed) return "Interview the driver before resolving the stop.";
                if (profile.Wanted || profile.Impaired || boloReturn)
                    return "Possible impairment or wanted match: take over for further investigation.";
                outcome = action == SceneAction.Citation ? EncounterOutcome.Citation : EncounterOutcome.Warning;
                responseUntil = 0; explicitlyAccepted = false;
                BeginReturn();
                return action == SceneAction.Citation ? "Simulated citation recorded; officer returning to patrol." :
                    "Warning recorded; officer returning to patrol.";
            }
            return "Action unavailable.";
        }

        private void ResetPlayerScene()
        {
            sceneId = Guid.Empty; responseUntil = 0; nearbyOfferUsed = false; interviewed = false; explicitlyAccepted = false;
        }
    }
}
