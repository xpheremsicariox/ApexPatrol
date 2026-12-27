using System;
using System.Diagnostics;
using ApexPatrol.Configuration;
using ApexPatrol.Assistance;
using ApexPatrol.Records;
using ApexPatrol.Districts;
using ApexPatrol.Entities;
using ApexPatrol.Patrol;
using Rage;
using ApexPatrol.Infrastructure;
using Rage.Native;

namespace ApexPatrol.Incidents
{
    internal sealed partial class AmbientIncident
    {

        private enum Stage { Streaming, Waiting, Responding, Exiting, Contact, AwaitingAssistance, MedicalWait, Returning }
        private readonly IncidentKind kind;
        private readonly DistrictProfile district;
        internal readonly Vector3 Site;
        private readonly Vector3 roadside;
        private readonly float heading;
        private readonly PatrolSettings options;
        private readonly OwnedEntityRegistry registry;
        private readonly PatrolFleet fleet;
        private readonly AssistanceCoordinator assistance;
        private readonly PatrolRecordStore records;
        private AssistanceTicket assistanceTicket;
        private readonly bool requestDisturbanceBackup;
        private readonly Guid incidentId = Guid.NewGuid();
        private Stage stage;
        private long deadline, stageDeadline;
        private Ped first, second;
        private Vehicle brokenCar;
        private Guid firstId, secondId, vehicleId;
        private PatrolUnit unit;
        private uint firstHash, secondHash;
        private bool modelsRequested;
        internal bool Finished { get; private set; }
        private const string FirstModel = "a_m_y_business_01";
        private const string SecondModel = "a_m_y_hipster_01";
        private const string CarModel = "asea";

        internal AmbientIncident(IncidentKind kind, DistrictProfile district, Vector3 site, Vector3 roadside,
            float heading, PatrolSettings options, OwnedEntityRegistry registry, PatrolFleet fleet,
            AssistanceCoordinator assistance, PatrolRecordStore records, bool requestDisturbanceBackup)
        {
            this.kind = kind; this.district = district; Site = site; this.roadside = roadside;
            this.heading = heading; this.options = options; this.registry = registry; this.fleet = fleet;
            this.assistance = assistance; this.records = records; this.requestDisturbanceBackup = requestDisturbanceBackup;
        }

        internal void Begin()
        {
            deadline = After(options.IncidentTimeoutSeconds);
            stageDeadline = After(10);
            firstHash = NativeFunction.Natives.GET_HASH_KEY<uint>(FirstModel);
            secondHash = kind == IncidentKind.Disturbance ? NativeFunction.Natives.GET_HASH_KEY<uint>(SecondModel) :
                kind == IncidentKind.RoadsideBreakdown ? NativeFunction.Natives.GET_HASH_KEY<uint>(CarModel) : 0;
            if (!NativeFunction.Natives.IS_MODEL_A_PED<bool>(firstHash) ||
                (kind == IncidentKind.Disturbance && !NativeFunction.Natives.IS_MODEL_A_PED<bool>(secondHash)) ||
                (kind == IncidentKind.RoadsideBreakdown && !NativeFunction.Natives.IS_MODEL_A_VEHICLE<bool>(secondHash)))
            { Close(false, "invalid model"); return; }
            modelsRequested = true;
            NativeFunction.Natives.REQUEST_MODEL(firstHash);
            if (secondHash != 0) NativeFunction.Natives.REQUEST_MODEL(secondHash);
        }

        internal void Update(Ped player, bool admission, bool pressure)
        {
            if (Finished) return;
            long now = Stopwatch.GetTimestamp();
            if (now >= deadline) { Close(stage == Stage.MedicalWait, "incident timeout"); return; }
            if (Distance(player.Position, Site) > options.PatrolDespawnRadius)
            { Close(false, "out of range"); return; }
            if (stage == Stage.Streaming)
            {
                if (!admission || now >= stageDeadline) { Close(false, "streaming ended"); return; }
                if (!NativeFunction.Natives.HAS_MODEL_LOADED<bool>(firstHash) ||
                    (secondHash != 0 && !NativeFunction.Natives.HAS_MODEL_LOADED<bool>(secondHash))) return;
                int slots = secondHash == 0 ? 1 : 2;
                if (!registry.HasCapacity(slots) || Distance(player.Position, Site) < 90f ||
                    NativeFunction.Natives.IS_SPHERE_VISIBLE<bool>(Site.X, Site.Y, Site.Z, 12f) ||
                    NativeFunction.Natives.IS_ANY_PED_NEAR_POINT<bool>(Site.X, Site.Y, Site.Z, 5f) ||
                    NativeFunction.Natives.IS_ANY_VEHICLE_NEAR_POINT<bool>(roadside.X, roadside.Y, roadside.Z, 8f))
                { Close(false, "spawn site no longer clear"); return; }
                if (!Spawn()) { Close(false, "partial scene creation"); return; }
                ReleaseModels();
                stage = Stage.Waiting;
                stageDeadline = After(35);
                Game.LogTrivial("[ApexPatrol] Ambient incident " + incidentId + " started: " + kind);
                return;
            }

            if (CommonServices.IsInCustody(first) || CommonServices.IsInCustody(second))
            { Close(true, "custody handoff"); return; }
            if (VehicleOccupied())
            { Close(true, "possible player or outside intervention"); return; }
            if (!ValidActors() || !Renew())
            { Close(stage == Stage.MedicalWait, "actors unavailable"); return; }
            OfferNearbyContact(player);
            if (PlayerHolding && (stage == Stage.Waiting || stage == Stage.Contact || stage == Stage.AwaitingAssistance))
            { deadline = Math.Max(deadline, responseUntil); return; }
            if (stage == Stage.MedicalWait)
            {
                if (now >= stageDeadline) Close(true, "medical provider requested; arrival unconfirmed");
                return;
            }
            if (options.EnableEscalation && stage != Stage.Returning &&
                (assistance.TryRequestMedical(first, pressure) ||
                 assistance.TryRequestMedical(second, pressure)))
            {
                stage = Stage.MedicalWait;
                stageDeadline = After(options.MedicalWaitSeconds);
                // Allow a bounded provider wait before the overall scene deadline.
                deadline = Math.Max(deadline, stageDeadline);
                return;
            }
            if (now >= stageDeadline && stage != Stage.Contact && stage != Stage.AwaitingAssistance)
            { Close(false, "stage timeout: " + stage); return; }

            if (stage == Stage.Waiting)
            {
                if (!admission) return;
                var candidate = fleet.FindAvailableUnit(district);
                if (candidate == null || Distance(candidate.Vehicle.Position, Site) > 220f) return;
                unit = candidate; unit.Busy = true;
                NativeFunction.Natives.TASK_VEHICLE_DRIVE_TO_COORD_LONGRANGE(unit.Officer, unit.Vehicle,
                    roadside.X, roadside.Y, roadside.Z, 12f, 786603, 12f);
                stage = Stage.Responding; stageDeadline = After(45);
                return;
            }

            if (unit == null || !fleet.OwnsPair(unit))
            { Close(false, "assigned unit unavailable"); return; }
            switch (stage)
            {
                case Stage.Responding:
                    if (!fleet.HasDriver(unit)) { Close(true, "officer no longer driving"); return; }
                    if (Distance(unit.Vehicle.Position, Site) < 22f && unit.Vehicle.Speed < 2f)
                    {
                        NativeFunction.Natives.TASK_LEAVE_VEHICLE(unit.Officer, unit.Vehicle, 0);
                        stage = Stage.Exiting; stageDeadline = After(20);
                        approachIssued = false;
                    }
                    break;
                case Stage.Exiting:
                    if (fleet.HasDriver(unit)) break;
                    if (!approachIssued)
                    {
                        NativeFunction.Natives.TASK_GO_TO_ENTITY(unit.Officer, first, 16000, 2.5f, 1f, 0f, 0);
                        approachIssued = true;
                    }
                    if (Distance(unit.Officer.Position, first.Position) < 4f)
                    {
                        NativeFunction.Natives.TASK_TURN_PED_TO_FACE_ENTITY(unit.Officer, first, 2000);
                        if (kind == IncidentKind.Disturbance)
                        {
                            NativeFunction.Natives.TASK_STAND_STILL(first, 12000);
                            NativeFunction.Natives.TASK_STAND_STILL(second, 12000);
                        }
                        stage = Stage.Contact; stageDeadline = After(12);
                    }
                    break;
                case Stage.Contact:
                    if (now >= stageDeadline)
                    {
                        if (kind == IncidentKind.Disturbance && requestDisturbanceBackup)
                        {
                            assistanceTicket = assistance.Request(unit, Site, "public disturbance", pressure);
                            if (assistanceTicket != null &&
                                (assistanceTicket.Status == AssistanceStatus.EnRoute ||
                                 assistanceTicket.Status == AssistanceStatus.ProviderRequested))
                            {
                                stage = Stage.AwaitingAssistance;
                                stageDeadline = After(options.AssistanceTimeoutSeconds);
                                break;
                            }
                        }
                        FinishContact();
                    }
                    break;
                case Stage.AwaitingAssistance:
                    if (now >= stageDeadline || assistanceTicket == null ||
                        assistanceTicket.Status != AssistanceStatus.EnRoute &&
                        assistanceTicket.Status != AssistanceStatus.ProviderRequested)
                        FinishContact();
                    break;
                case Stage.Returning:
                    if (fleet.HasDriver(unit)) Close(false, "completed");
                    break;
            }
        }

        private bool approachIssued;

        private void FinishContact()
        {
            Game.LogTrivial("[ApexPatrol] Ambient incident " + incidentId + " resolved: " +
                (kind == IncidentKind.RoadsideBreakdown ? "simulated motorist assistance" :
                 kind == IncidentKind.Disturbance ? "parties calmed" : "simulated welfare contact"));
            NativeFunction.Natives.TASK_ENTER_VEHICLE(unit.Officer, unit.Vehicle, 18000, -1, 1f, 1, 0);
            stage = Stage.Returning; stageDeadline = After(20);
        }
    }
}
