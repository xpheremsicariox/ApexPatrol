using System;
using ApexCommon;
using Rage;

namespace ApexPatrol.Infrastructure
{
    // Shared services belong to ApexCommon; this facade adds only ApexPatrol's policy.
    internal static class CommonServices
    {
        internal static bool VerifyRequiredApi()
        {
            var assembly = typeof(DependencyChecker).Assembly;
            var custody = assembly.GetType("ApexCommon.CustodyBridge", false);
            var lifetime = assembly.GetType("ApexCommon.PluginLifetime", false);
            var diagnostics = assembly.GetType("ApexCommon.SuiteDiagnostics", false);
            var backup = assembly.GetType("ApexCommon.BackupDispatchBridge", false);
            var voice = assembly.GetType("ApexCommon.VoiceDispatchBridge", false);
            var pr = assembly.GetType("ApexCommon.PolicingRedefinedBridge", false);
            return voice != null && voice.GetMethod("UpdatePttState", Type.EmptyTypes) != null &&
                voice.GetProperty("ActiveProvider") != null &&
                pr != null && pr.GetProperty("IsAvailable") != null &&
                diagnostics != null && diagnostics.GetMethod("SetIntegrationStatus", new[] { typeof(string), typeof(string), typeof(string) }) != null &&
                backup != null && backup.GetMethod("RequestPatrol", new[] { typeof(Vector3), typeof(string).MakeByRefType() }) != null &&
                backup.GetMethod("RequestAmbulance", new[] { typeof(Vector3), typeof(string).MakeByRefType() }) != null &&
                custody != null && custody.GetMethod("IsArrested", new[] { typeof(Ped) }) != null &&
                custody.GetMethod("IsEscorted", new[] { typeof(Ped) }) != null &&
                lifetime != null && lifetime.GetConstructor(new[] { typeof(string) }) != null &&
                lifetime.GetMethod("OnDispose", new[] { typeof(Action) }) != null &&
                diagnostics != null && diagnostics.GetMethod("SetPluginStatus", new[] { typeof(string), typeof(string), typeof(string) }) != null;
        }

        internal static bool IsValid(Entity entity)
        {
            return SafeExecution.IsValidEntity(entity);
        }

        internal static bool IsInCustody(Ped ped)
        {
            return IsValid(ped) && (CustodyBridge.IsArrested(ped) || CustodyBridge.IsEscorted(ped));
        }

        internal static bool UnderPressure(bool enabled, float fps, float threshold)
        {
            return enabled && fps > 1f && fps < threshold;
        }

        internal static void PublishStatus(string status)
        {
            SafeExecution.TryInvoke("ApexPatrol.Status", () =>
                SuiteDiagnostics.SetPluginStatus("ApexPatrol", "0.1.0-dev", status));
        }
    }
}
