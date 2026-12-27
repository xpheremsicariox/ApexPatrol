using System;
using ApexCommon;
using LSPD_First_Response.Mod.API;
using Rage;
using ApexPatrol.Configuration;
using ApexPatrol.Runtime;
using ApexPatrol.Infrastructure;

namespace ApexPatrol
{
    public sealed class Main : Plugin
    {
        private readonly DutySession session = new DutySession();
        private bool subscribed;
        public override void Initialize()
        {
            try
            {
                Functions.OnOnDutyStateChanged += OnDutyChanged;
                subscribed = true;
                Game.LogTrivial("[ApexPatrol] Plugin initialized.");
            }
            catch (Exception ex)
            {
                Game.LogTrivial("[ApexPatrol] Initialization failed: " + ex);
                Finally();
            }
        }

        public override void Finally()
        {
            if (subscribed)
            {
                Functions.OnOnDutyStateChanged -= OnDutyChanged;
                subscribed = false;
            }
            session.Stop();
        }

        private void OnDutyChanged(bool onDuty)
        {
            if (!onDuty) { session.Stop(); return; }
            if (session.IsActive) return;
            try
            {
                if (!DependencyChecker.VerifyMinimumApexCommonVersion("ApexPatrol", new Version(1, 3, 0, 0)))
                {
                    Game.LogTrivial("[ApexPatrol] ApexCommon dependency check failed.");
                    return;
                }
                if (!CommonServices.VerifyRequiredApi())
                {
                    var commonFileVer = System.Diagnostics.FileVersionInfo.GetVersionInfo(typeof(DependencyChecker).Assembly.Location).FileVersion;
                Game.LogTrivial("[ApexPatrol] ApexCommon 1.6.0+ required (detected FileVersion=" + (commonFileVer ?? "unknown") + ").");
                    return;
                }
                PatrolSettings settings = PatrolSettings.Load();
                if (!settings.Enabled) return;
                session.Start(settings);
            }
            catch (Exception ex)
            {
                session.Stop();
                Game.LogTrivial("[ApexPatrol] Duty startup failed: " + ex);
            }
        }
    }
}
