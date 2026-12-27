using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Threading;
using ApexCommon;
using ApexPatrol.Configuration;
using ApexPatrol.Entities;
using ApexPatrol.Patrol;
using ApexPatrol.Traffic;
using ApexPatrol.Incidents;
using ApexPatrol.Records;
using ApexPatrol.Interaction;
using Rage;
using Rage.Native;
using RAGENativeUI;
using RAGENativeUI.Elements;

namespace ApexPatrol.UI
{
    internal sealed class PatrolManagementMenu
    {
        private readonly PatrolSettings options;
        private readonly OwnedEntityRegistry registry;
        private readonly DistrictPatrolManager districts;
        private readonly PatrolFleet fleet;
        private readonly TrafficStopController traffic;
        private readonly AmbientIncidentController incidents;
        private readonly Func<bool> isCurrent;
        private readonly PatrolRecordStore records;
        private UIMenuItem recordStatus, sceneStatus;
        private readonly PlayerResponseCoordinator response;
        private MenuPool pool;
        private UIMenu menu;
        private UIMenuItem status, activity, unitLimit;
        private bool armed, closed;
        private const string BannerPath = "Plugins/LSPDFR/ApexPatrol/Assets/MenuBanner.png";
        private static Rage.Texture banner;
        private static bool bannerAttempted;
        private bool renderSubscribed;
        private long nextStatus;

        internal PatrolManagementMenu(PatrolSettings options, OwnedEntityRegistry registry,
            DistrictPatrolManager districts, PatrolFleet fleet, TrafficStopController traffic,
            AmbientIncidentController incidents, PatrolRecordStore records, PlayerResponseCoordinator response, Func<bool> isCurrent)
        {
            this.options = options; this.registry = registry; this.districts = districts;
            this.fleet = fleet; this.traffic = traffic; this.incidents = incidents; this.records = records; this.response = response; this.isCurrent = isCurrent;
        }

        internal void Start()
        {
            if (!options.EnableManagementMenu || closed) return;
            pool = new MenuPool();
            menu = new UIMenu("ApexPatrol", "PATROL MANAGEMENT");
            pool.Add(menu);
            ApplyBanner();
            status = new UIMenuItem("Current patrol status", "Live district, unit, event and entity counts.");
            menu.AddItem(status);
            sceneStatus = new UIMenuItem("Active incident / Next scene", "Select to cycle nearby incidents.");
            sceneStatus.Activated += (m, item) => { if (CanEdit()) response.Cycle(); };
            menu.AddItem(sceneStatus);
            AddSceneAction("Respond / GPS route", SceneAction.Respond);
            AddSceneAction("Decline / cancel response", SceneAction.Decline);
            AddSceneAction("Officer / dispatch briefing", SceneAction.Briefing);
            AddSceneAction("Interview civilian / check records", SceneAction.Interview);
            AddSceneAction("Resolve / issue warning / assist motorist", SceneAction.Resolve);
            AddSceneAction("Issue simulated citation", SceneAction.Citation);
            AddSceneAction("Take over scene with policing tools", SceneAction.TakeOver);
            AddSceneAction("Join fleeing suspect pursuit", SceneAction.JoinPursuit);
            recordStatus = new UIMenuItem("Encounter records & BOLOs", "Local fictional patrol records.");
            menu.AddItem(recordStatus);
            AddToggle("Ambient patrols", options.EnableAmbientPatrols, v => options.EnableAmbientPatrols = v,
                "Enable roaming patrol units.");
            AddToggle("AI traffic stops", options.EnableAiTrafficStops, v => options.EnableAiTrafficStops = v,
                "Enable independent traffic encounters.");
            AddToggle("Ambient events", options.EnableAmbientIncidents, v => options.EnableAmbientIncidents = v,
                "Enable dynamic incident scenes.");
            AddToggle("Officer assistance", options.EnableOfficerAssistance, v => options.EnableOfficerAssistance = v,
                "Enable new backup requests.");
            AddToggle("Civilian behavior", options.EnableCivilianBehavior, v => options.EnableCivilianBehavior = v,
                "Applies to newly generated civilian profiles.");
            AddToggle("Escalation", options.EnableEscalation, v => options.EnableEscalation = v,
                "Enable new surrender and medical escalation.");
            AddToggle("External backup", options.EnableExternalBackup, v => options.EnableExternalBackup = v,
                "Optional provider calls near the player. Requires compatible external plugin.");
            AddToggle("Radio protection", options.DeferDuringRadio, v => options.DeferDuringRadio = v,
                "Suppress new external requests and notifications while radio PTT is detected.");
            activity = new UIMenuItem("District activity", "Select to cycle 0–200% in steps of 25%. Updates future district plans.");
            activity.Activated += (m, item) =>
            {
                if (!CanEdit()) return;
                options.ActivityPercent = options.ActivityPercent >= 200 ? 0 :
                    Math.Min(200, (options.ActivityPercent / 25 + 1) * 25);
                RefreshLabels();
            };
            menu.AddItem(activity);
            unitLimit = new UIMenuItem("Maximum patrol units", "Select to cycle 0–12. Entity limits still apply.");
            unitLimit.Activated += (m, item) =>
            {
                if (!CanEdit()) return;
                options.MaxPatrolUnits = (options.MaxPatrolUnits + 1) % 13;
                RefreshLabels();
            };
            menu.AddItem(unitLimit);
            var save = new UIMenuItem("Save settings", "Write only these menu-managed settings to ApexPatrol.ini.");
            save.Activated += (m, item) =>
            {
                if (!CanEdit()) return;
                try
                {
                    options.SaveMenuSettings();
                    NotificationHelper.DisplayStatus("ApexPatrol", "Settings saved.");
                }
                catch (ThreadAbortException) { throw; }
                catch (Exception ex)
                {
                    Game.LogTrivial("[ApexPatrol] Menu save failed: " + ex.Message);
                    NotificationHelper.DisplayWarning("ApexPatrol", "Unable to save settings; check the log.");
                }
            };
            menu.AddItem(save);
            RefreshLabels();
            menu.RefreshIndex();
            GameFiber.StartNew(Run);
        }

        private bool CanEdit() { return !closed && isCurrent(); }

        private void AddSceneAction(string label, SceneAction action)
        {
            var item = new UIMenuItem(label, "Applies to the selected active scene. Get close for on-scene actions.");
            item.Activated += (m, selectedItem) => { if (CanEdit()) response.Queue(action); };
            menu.AddItem(item);
        }

        private void AddToggle(string text, bool initial, Action<bool> setter, string description)
        {
            var item = new UIMenuCheckboxItem(text, initial, description);
            item.CheckboxEvent += (sender, value) =>
            {
                if (CanEdit()) setter(value);
            };
            menu.AddItem(item);
        }

        private void RefreshLabels()
        {
            sceneStatus.Description = response.Description;
            recordStatus.Description = records.Summary();
            recordStatus.RightLabel = records.ActiveBoloCount + " open";
            activity.RightLabel = options.ActivityPercent + "%";
            unitLimit.RightLabel = options.MaxPatrolUnits.ToString();
            var plan = districts.Current;
            status.Description = (plan == null ? "District: unassigned" :
                "District: " + plan.District.Id + " / " + plan.District.Agency) +
                "\nPatrol units: " + fleet.ActiveCount + "\nTraffic stop: " + traffic.StatusText +
                "\nAmbient incidents: " + incidents.ActiveCount +
                "\nOwned entities: " + registry.Count + "/" + options.MaxOwnedEntities;
        }

        private void Run()
        {
            try
            {
                while (CanEdit())
                {
                    bool down = FriendlyInput.KeyDown(options.MenuKey, options.MenuModifier) ||
                        FriendlyController.ChordDown(options.MenuButtons);
                    bool allowed = !NativeFunction.Natives.IS_PAUSE_MENU_ACTIVE<bool>() &&
                        (!options.EnableRadioAwareness || (!down && !menu.Visible) || !VoiceDispatchBridge.UpdatePttState());
                    if (!allowed)
                    {
                        armed = false;
                        if (menu.Visible) menu.Visible = false;
                    }
                    else if (!down) armed = true;
                    else if (armed)
                    {
                        armed = false;
                        menu.Visible = !menu.Visible;
                        if (menu.Visible) RefreshLabels();
                    }
                    if (menu.Visible)
                    {
                        long now = Stopwatch.GetTimestamp();
                        if (now >= nextStatus)
                        {
                            nextStatus = now + Stopwatch.Frequency;
                            RefreshLabels();
                        }
                        pool.ProcessMenus();
                    }
                    if (menu.Visible) GameFiber.Yield();
                    else GameFiber.Sleep(25);
                }
            }
            catch (ThreadAbortException) { throw; }
            catch (Exception ex)
            {
                Game.LogTrivial("[ApexPatrol] Management menu stopped: " + ex.Message);
            }
            finally { Close(); }
        }

        private void ApplyBanner()
        {
            if (!bannerAttempted)
            {
                bannerAttempted = true;
                try
                {
                    string path = Path.GetFullPath(BannerPath);
                    if (File.Exists(path)) banner = Game.CreateTextureFromFile(path);
                    else Game.LogTrivial("[ApexPatrol] Menu banner missing; using red fallback.");
                }
                catch (Exception ex) { Game.LogTrivial("[ApexPatrol] Menu banner unavailable: " + ex.Message); }
            }
            if (banner != null)
            {
                menu.SetBannerType(banner);
                if (!renderSubscribed) { Game.RawFrameRender += DrawBanners; renderSubscribed = true; }
            }
            else menu.SetBannerType(Color.FromArgb(255, 115, 0, 12));
            menu.SubtitleBackgroundColor = Color.FromArgb(240, 30, 4, 8);
            menu.DescriptionSeparatorColor = Color.FromArgb(255, 180, 20, 30);
        }

        private void DrawBanners(object sender, Rage.GraphicsEventArgs e)
        {
            if (pool != null && menu != null && menu.Visible) pool.DrawBanners(e.Graphics);
        }

        internal void Close()
        {
            if (closed) return;
            closed = true;
            if (renderSubscribed) { Game.RawFrameRender -= DrawBanners; renderSubscribed = false; }
            if (menu != null) menu.Visible = false;
        }
    }
}
