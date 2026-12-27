using System;
using System.Diagnostics;
using ApexPatrol.Configuration;
using ApexPatrol.Behavior;
using ApexPatrol.Assistance;
using ApexPatrol.Records;
using ApexPatrol.Entities;
using ApexPatrol.Patrol;
using Rage;
using ApexPatrol.Infrastructure;
using Rage.Native;

namespace ApexPatrol.Traffic
{
    // One independently managed encounter per duty session. Only spawned actors are tasked.
    internal sealed partial class TrafficStopController
    {

        private enum State { Idle, Streaming, Observing, Hesitating, PullingOver, ParkingOfficer, Approaching, Contact, AwaitingAssistance, Returning, Fleeing, Surrendering, Detaining, MedicalWait }
        private readonly PatrolSettings options;
        private readonly OwnedEntityRegistry registry;
        private readonly PatrolFleet fleet;
        private readonly DistrictPatrolManager districts;
        private readonly AssistanceCoordinator assistance;
        private AssistanceTicket assistanceTicket;
        private readonly PatrolRecordStore records;
        private string recordPlate = "";
        private bool boloReturn, escaped;
        private readonly Random random = new Random();
        private const string CarModel = "asea";
        private const string DriverModel = "a_m_y_business_01";
        private State state;
        internal string StatusText { get { return state.ToString(); } }
        private PatrolUnit unit;
        private Ped driver;
        private Vehicle car;
        private Guid driverId, carId;
        private long nextAttempt, deadline, speedingSince;
        private uint carHash, driverHash;
        private bool modelsRequested, lights;
        private Vector3 stopPoint;
        private float stopHeading;
        private bool closed;
        private bool pursuitSurrender;
        private long surrenderEligibleAt;
        private bool surrenderAttempted;
        private DriverProfile profile;
        private long nextImpairmentPulse;
        private bool slowerCruise;
        private EncounterOutcome outcome;
        internal EncounterOutcome LastOutcome { get; private set; }

        internal TrafficStopController(PatrolSettings options, OwnedEntityRegistry registry,
            PatrolFleet fleet, DistrictPatrolManager districts, AssistanceCoordinator assistance, PatrolRecordStore records, ModelCatalog catalog)
        {
            this.options = options;
            this.registry = registry;
            this.fleet = fleet;
            this.districts = districts;
            this.assistance = assistance;
            this.records = records;
            this.catalog = catalog;
            nextAttempt = After(options.StopIntervalSeconds);
        }

        internal void Update(PatrolPlan plan, bool admission, bool pressure)
        {
            if (closed) return;
            try
            {
                Ped player = Game.LocalPlayer.Character;
                if (player == null || !player.Exists() || player.IsDead || !options.EnableAiTrafficStops)
                {
                    if (state != State.Idle) End(false, "disabled or player unavailable");
                    return;
                }
                long now = Stopwatch.GetTimestamp();
                if (state == State.Idle)
                {
                    if (now < nextAttempt || pressure || !admission || plan == null ||
                        plan.TrafficWeight <= 0 || !registry.HasCapacity(2)) return;
                    nextAttempt = After(options.StopIntervalSeconds);
                    if (random.Next(100) >= plan.TrafficWeight) return;
                    unit = fleet.FindAvailableUnit(plan.District);
                    if (unit == null) return;
                    SelectEncounterModels();
                    carHash = NativeFunction.Natives.GET_HASH_KEY<uint>(selectedCarModel);
                    driverHash = NativeFunction.Natives.GET_HASH_KEY<uint>(selectedDriverModel);
                    if (!NativeFunction.Natives.IS_MODEL_A_VEHICLE<bool>(carHash) ||
                        !NativeFunction.Natives.IS_MODEL_A_PED<bool>(driverHash)) { unit = null; return; }
                    state = State.Streaming;
                    modelsRequested = true;
                    NativeFunction.Natives.REQUEST_MODEL(carHash);
                    NativeFunction.Natives.REQUEST_MODEL(driverHash);
                    deadline = After(10);
                    return;
                }
                if (unit == null || !fleet.OwnsPair(unit))
                {
                    End(true, "patrol unit no longer managed");
                    return;
                }
                if (state == State.Streaming)
                {
                    if (pressure || !admission || plan == null || plan.District != unit.District ||
                        !registry.HasCapacity(2) || now >= deadline || unit.Busy ||
                        !fleet.HasDriver(unit)) { End(false, "spawn admission ended"); return; }
                    if (!NativeFunction.Natives.HAS_MODEL_LOADED<bool>(carHash) ||
                        !NativeFunction.Natives.HAS_MODEL_LOADED<bool>(driverHash)) return;
                    Vector3 node = default(Vector3);
                    float heading = 0f;
                    if (!FindCivilianSpawn(player, out node, out heading))
                    { End(false, "no suitable civilian spawn"); return; }
                    profile = DriverProfile.Create(random, options);
                    escaped = false;
                    outcome = EncounterOutcome.None;
                    pursuitSurrender = false;
                    surrenderAttempted = false;
                    if (!SpawnCivilian(node, heading))
                    { End(false, "civilian spawn failed"); return; }
                    ReleaseModels();
                    state = State.Observing;
                    deadline = After(25);
                    return;
                }

                if (CommonServices.IsInCustody(driver))
                { End(true, "custody handoff"); return; }
                if (!registry.Owns(driverId) || !registry.Owns(carId) ||
                    driver == null || car == null || !driver.Exists() || !car.Exists() ||
                    driver.IsDead || car.IsDead)
                { End(false, "civilian unavailable"); return; }
                if (ForeignOccupant())
                { End(true, "possible player or external intervention"); return; }
                if ((!DriverSeated() && state != State.Surrendering && state != State.Detaining &&
                    state != State.MedicalWait && !(state == State.Returning && pursuitSurrender)) ||
                    Distance(player.Position, car.Position) > options.PatrolDespawnRadius ||
                    Distance(unit.Vehicle.Position, car.Position) > 150f)
                {
                    escaped = state == State.Fleeing && DriverSeated();
                    End(false, "encounter separated"); return;
                }
                if (!registry.Retain(driverId, 60) || !registry.Retain(carId, 60))
                { End(false, "retention unavailable"); return; }
                if (claimed && options.EnableEscalation && state != State.MedicalWait &&
                    state != State.Returning && assistance.TryRequestMedical(driver, pressure))
                {
                    outcome = EncounterOutcome.MedicalRequested;
                    state = State.MedicalWait;
                    deadline = After(options.MedicalWaitSeconds);
                    return;
                }
                if (state == State.MedicalWait)
                {
                    if (now >= deadline) End(true, "medical provider requested; arrival unconfirmed");
                    return;
                }
                if (state == State.Surrendering || state == State.Detaining)
                {
                    UpdateDetention(now);
                    return;
                }
                if (state == State.Observing && (pressure || plan == null ||
                    plan.District != unit.District || unit.Busy || !fleet.HasDriver(unit)))
                { End(false, "observation ended"); return; }

                if (state == State.Observing)
                {
                    if (now >= deadline) { End(false, "no violation observed"); return; }
                    if (profile.Impaired && now >= nextImpairmentPulse)
                    {
                        // Simulate inconsistent speed without forcing steering, collisions or unsafe tasks.
                        slowerCruise = !slowerCruise;
                        NativeFunction.Natives.TASK_VEHICLE_DRIVE_WANDER(driver, car,
                            (options.StopSpeedThresholdMph + (slowerCruise ? -5 : 10)) * 0.44704f, 786603);
                        nextImpairmentPulse = After(8);
                    }
                    bool observed = car.Speed * 2.236936f >= options.StopSpeedThresholdMph &&
                        Distance(unit.Vehicle.Position, car.Position) <= 85f &&
                        NativeFunction.Natives.HAS_ENTITY_CLEAR_LOS_TO_ENTITY<bool>(unit.Officer, car, 17);
                    if (!observed) { speedingSince = 0; return; }
                    if (speedingSince == 0) { speedingSince = now; return; }
                    if (now - speedingSince < 2L * Stopwatch.Frequency) return;
                    // A successful observation triggers a single stable response decision.
                    if (profile.Response != DriverResponse.Flee && !FindStopPoint())
                    { End(false, "no clear roadside position"); return; }
                    unit.Busy = true;
                    claimed = true;
                    sceneId = Guid.NewGuid();
                    lights = true;
                    NativeFunction.Natives.SET_VEHICLE_SIREN(unit.Vehicle, true);
                    NativeFunction.Natives.TASK_VEHICLE_FOLLOW(unit.Officer, unit.Vehicle, car,
                        12f, 786603, 12);
                    Game.LogTrivial("[ApexPatrol] AI traffic stop initiated: observed speeding; response " + profile.Response);
                    if (profile.Response == DriverResponse.Flee)
                    {
                        outcome = EncounterOutcome.Fled;
                        BeginPursuit();
                    }
                    else if (profile.Response == DriverResponse.Hesitate)
                    {
                        state = State.Hesitating;
                        deadline = After(options.HesitationSeconds);
                    }
                    else BeginPullOver();
                    return;
                }
                OfferNearbyContact(player);
                if (InteractionReady && PlayerHolding) return;
                if (state == State.Fleeing)
                {
                    if (PlayerHolding && now >= deadline) deadline = responseUntil;
                    UpdatePursuit(now, pressure);
                    return;
                }
                if (state == State.Hesitating)
                {
                    if (!fleet.HasDriver(unit)) { End(false, "officer unavailable"); return; }
                    if (now >= deadline)
                    {
                        if (!FindStopPoint()) { End(false, "no safe delayed stop point"); return; }
                        BeginPullOver();
                    }
                    return;
                }
                if (now >= deadline && state != State.Contact && state != State.AwaitingAssistance)
                { End(false, "traffic stop stage timed out: " + state); return; }

                switch (state)
                {
                    case State.PullingOver:
                        if (car.Speed < 0.8f && Distance(car.Position, stopPoint) < 8f)
                        {
                            Vector3 behind = NativeFunction.Natives.GET_OFFSET_FROM_ENTITY_IN_WORLD_COORDS<Vector3>(
                                car, 0f, -11f, 0f);
                            if (NativeFunction.Natives.IS_ANY_VEHICLE_NEAR_POINT<bool>(behind.X, behind.Y, behind.Z, 4f))
                            { End(false, "cruiser parking space occupied"); return; }
                            Park(unit.Officer, unit.Vehicle, behind, stopHeading);
                            state = State.ParkingOfficer;
                            deadline = After(25);
                        }
                        break;
                    case State.ParkingOfficer:
                        if (unit.Vehicle.Speed < 0.8f && Distance(unit.Vehicle.Position, car.Position) < 18f)
                        {
                            NativeFunction.Natives.TASK_LEAVE_VEHICLE(unit.Officer, unit.Vehicle, 0);
                            state = State.Approaching;
                            deadline = After(18);
                            approachIssued = false;
                        }
                        break;
                    case State.Approaching:
                        if (fleet.HasDriver(unit)) break;
                        if (!approachIssued)
                        {
                            NativeFunction.Natives.TASK_GO_TO_ENTITY(unit.Officer, driver, 14000, 2.3f, 1.0f, 0f, 0);
                            approachIssued = true;
                        }
                        if (Distance(unit.Officer.Position, driver.Position) < 4f)
                        {
                            NativeFunction.Natives.TASK_TURN_PED_TO_FACE_ENTITY(unit.Officer, driver, 2000);
                            state = State.Contact;
                            deadline = After(options.StopContactSeconds + (profile.Response == DriverResponse.Hesitate ? options.HesitationSeconds : 0));
                        }
                        break;
                    case State.Contact:
                        if (now >= deadline)
                        {
                            if (pursuitSurrender)
                            {
                                BeginDetention();
                                break;
                            }
                            outcome = boloReturn ? EncounterOutcome.AssistanceRequired : profile.ResolveContact(random, options.StopWarningChance);
                            if (outcome == EncounterOutcome.AssistanceRequired)
                            {
                                assistanceTicket = assistance.Request(unit, car.Position,
                                    boloReturn ? "simulated BOLO match" : profile.Wanted ? "simulated warrant contact" : "suspected impairment", pressure);
                                if (assistanceTicket != null &&
                                    (assistanceTicket.Status == AssistanceStatus.EnRoute ||
                                     assistanceTicket.Status == AssistanceStatus.ProviderRequested))
                                {
                                    state = State.AwaitingAssistance;
                                    deadline = After(options.AssistanceTimeoutSeconds);
                                    break;
                                }
                            }
                            else Game.LogTrivial("[ApexPatrol] AI traffic stop resolved: " + outcome);
                            BeginReturn();
                        }
                        break;
                    case State.AwaitingAssistance:
                        if (now >= deadline || assistanceTicket == null ||
                            assistanceTicket.Status != AssistanceStatus.EnRoute &&
                            assistanceTicket.Status != AssistanceStatus.ProviderRequested)
                        {
                            Game.LogTrivial("[ApexPatrol] Assistance wait ended: " +
                                (assistanceTicket == null ? "no ticket" : assistanceTicket.Status.ToString()));
                            if (options.EnableEscalation && (profile.Wanted || boloReturn) && assistanceTicket != null &&
                                assistanceTicket.Status == AssistanceStatus.OnScene)
                            {
                                pursuitSurrender = true;
                                BeginDetention();
                            }
                            else BeginReturn();
                        }
                        break;
                    case State.Returning:
                        if (fleet.HasDriver(unit)) End(false, "completed");
                        break;
                }
            }
            catch (Exception ex)
            {
                Game.LogTrivial("[ApexPatrol] Traffic stop failed: " + ex.Message);
                End(true, "uncertain ownership or native failure");
            }
        }

        private bool claimed, approachIssued;

        private void BeginReturn()
        {
            NativeFunction.Natives.TASK_ENTER_VEHICLE(unit.Officer, unit.Vehicle, 18000, -1, 1f, 1, 0);
            state = State.Returning;
            deadline = After(20);
        }

        private void BeginPullOver()
        {
            Park(driver, car, stopPoint, stopHeading);
            state = State.PullingOver;
            deadline = After(35);
        }
    }
}
