using System;
using System.Threading;
using System.Diagnostics;
using ApexCommon;
using ApexPatrol.Infrastructure;
using ApexPatrol.Configuration;
using ApexPatrol.Entities;
using ApexPatrol.Patrol;
using ApexPatrol.Traffic;
using ApexPatrol.Incidents;
using ApexPatrol.Assistance;
using ApexPatrol.Integrations;
using ApexPatrol.UI;
using ApexPatrol.Records;
using ApexPatrol.Interaction;
using Rage;

namespace ApexPatrol.Runtime
{
    internal sealed class DutySession
    {
        internal DutyTelemetry Telemetry { get; } = new DutyTelemetry();
        private int generation;
        private bool active;
        private OwnedEntityRegistry registry;
        private PatrolSettings settings;
        private DistrictPatrolManager districts;
        private IDisposable lifetime;
        private PerformanceGovernor governor;
        internal PatrolPlan CurrentPlan { get { return active && districts != null ? districts.Current : null; } }
        internal bool IsActive { get { return active; } }
        internal OwnedEntityRegistry Entities { get { return active ? registry : null; } }

        // Future spawn controllers must check this before entering TrySpawn.
        internal bool CanSpawn
        {
            get { return active && registry != null && registry.CanSpawn && governor != null && !governor.UnderPressure; }
        }

        internal void Start(PatrolSettings options)
        {
            if (active) return;
            int token = Interlocked.Increment(ref generation);
            settings = options;
            governor = new PerformanceGovernor(options);
            var scope = new PluginLifetime("ApexPatrol.Duty");
            lifetime = scope;
            try
            {
                var catalog = new ModelCatalog();
                var records = new PatrolRecordStore(options);
                scope.OnDispose(records.Close);
                var compatibility = new PursuitCompatibility(options);
                var owned = new OwnedEntityRegistry(options.MaxOwnedEntities, options.MaxRetentionSeconds, options.ReleaseRetries, compatibility.Protects);
                scope.OnDispose(owned.Close);
                var manager = new DistrictPatrolManager(options);
                var patrol = new PatrolFleet(options, owned, manager, catalog);
                scope.OnDispose(patrol.Close);
                var dispatch = new DispatchIntegration(options);
                scope.OnDispose(dispatch.Close);
                var assistance = new AssistanceCoordinator(options, patrol, dispatch);
                scope.OnDispose(assistance.Close);
                var stops = new TrafficStopController(options, owned, patrol, manager, assistance, records, catalog);
                scope.OnDispose(stops.Close);
                var events = new AmbientIncidentController(options, owned, patrol, manager, assistance, records);
                scope.OnDispose(events.Close);
                var response = new PlayerResponseCoordinator(stops, events, dispatch);
                scope.OnDispose(response.Close);
                // Runs before scene cleanup on off-duty or unload.
                scope.OnDispose(() =>
                {
                    compatibility.Refresh();
                    if (compatibility.Active || !compatibility.Reliable)
                    {
                        patrol.SuspendForPursuit(compatibility);
                        stops.SuspendForPursuit(compatibility);
                        events.SuspendForPursuit(compatibility);
                        assistance.SuspendForPursuit();
                    }
                });
                districts = manager;
                registry = owned;
                governor.Sample();
                active = true;
                GameFiber.StartNew(() => Run(options, owned, manager, patrol, stops, events, assistance, dispatch, records, compatibility, response, token));
                if (options.EnableManagementMenu)
                {
                    // Menu failures must not stop the duty simulation.
                    SafeExecution.TryInvoke("ApexPatrol.Menu", () =>
                    {
                        var menu = new PatrolManagementMenu(options, owned, manager, patrol, stops, events, records, response,
                            () => active && token == Volatile.Read(ref generation));
                        scope.OnDispose(menu.Close);
                        menu.Start();
                    });
                }
                CommonServices.PublishStatus("On duty");
                Game.LogTrivial("[ApexPatrol] Duty session started.");
            }
            catch { Stop(); throw; }
        }

        internal void Stop()
        {
            Interlocked.Increment(ref generation);
            bool wasActive = active;
            active = false;
            var scope = lifetime;
            lifetime = null;
            registry = null;
            districts = null;
            settings = null;
            governor = null;
            try { if (scope != null) scope.Dispose(); }
            finally
            {
                if (wasActive)
                {
                    CommonServices.PublishStatus("Off duty");
                    Game.LogTrivial("[ApexPatrol] Duty session stopped.");
                }
            }
        }

        private void Run(PatrolSettings options, OwnedEntityRegistry owned, DistrictPatrolManager manager, PatrolFleet patrol, TrafficStopController stops, AmbientIncidentController events, AssistanceCoordinator assistance, DispatchIntegration dispatch, PatrolRecordStore records, PursuitCompatibility compatibility, PlayerResponseCoordinator response, int token)
        {
            try
            {
                while (active && token == Volatile.Read(ref generation))
                {
                    var perf = governor;
                    if (perf == null) break;
                    long cycleStarted = Stopwatch.GetTimestamp();
                    perf.Sample();
                    bool pressure = perf.UnderPressure;
                    // Cleanup remains active even when spawning is suspended.
                    compatibility.Refresh();
                    if (response.Update(compatibility.Reliable && !compatibility.Active && !compatibility.BlocksAdmission))
                        compatibility.Refresh(); // A player command may have created a native pursuit.
                    if (!compatibility.Reliable)
                    {
                        // Do not issue new tasks or release potentially claimed actors.
                        records.Tick(pressure);
                        perf.ObserveCycle(cycleStarted);
                        GameFiber.Sleep(perf.SleepMilliseconds);
                        continue;
                    }
                    if (compatibility.Active)
                    {
                        patrol.SuspendForPursuit(compatibility);
                        stops.SuspendForPursuit(compatibility);
                        events.SuspendForPursuit(compatibility);
                        assistance.SuspendForPursuit();
                    }
                    else
                    {
                        bool admission = CanSpawn && !compatibility.BlocksAdmission;
                        manager.Update(admission);
                        patrol.Update(manager.Current, CanSpawn && !compatibility.BlocksAdmission, pressure);
                        dispatch.Update();
                        assistance.Update();
                        stops.Update(manager.Current, CanSpawn && !compatibility.BlocksAdmission, pressure);
                        events.Update(manager.Current, CanSpawn && !compatibility.BlocksAdmission, pressure);
                    }
                    if (!active || token != Volatile.Read(ref generation)) break;
                    owned.Sweep(pressure ? Math.Min(8, options.MaxOwnedEntities) : options.MaxOwnedEntities);
                    records.Tick(pressure);
                    perf.ObserveCycle(cycleStarted);
                    GameFiber.Sleep(perf.SleepMilliseconds);
                }
            }
            catch (ThreadAbortException) { throw; }
            catch (Exception ex)
            {
                Game.LogTrivial("[ApexPatrol] Duty loop stopped after error: " + ex);
            }
            finally
            {
                if (token == Volatile.Read(ref generation)) Stop();
            }
        }
    }
}
