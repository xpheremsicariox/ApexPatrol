// Clean-room compile-only signatures. Never shipped; players supply LSPDFR.
using Rage;
namespace LSPD_First_Response.Mod.API
{
    public abstract class Plugin { public abstract void Initialize(); public virtual void InitializeAgain() {} public abstract void Finally(); }
    public class LHandle { }
    public static class Functions
    {
        public delegate void OnDutyStateChangedEventHandler(bool onDuty);
        public static event OnDutyStateChangedEventHandler OnOnDutyStateChanged { add {} remove {} }
        public static LHandle GetActivePursuit() { return null; }
        public static bool IsPursuitStillRunning(LHandle pursuit) { return false; }
        public static Ped[] GetPursuitCops(LHandle pursuit) { return new Ped[0]; }
        public static Ped[] GetPursuitPeds(LHandle pursuit) { return new Ped[0]; }
        public static LHandle CreatePursuit() { return null; }
        public static void AddPedToPursuit(LHandle pursuit, Ped ped) {}
        public static void SetPursuitIsActiveForPlayer(LHandle pursuit, bool active) {}
        public static bool IsPedArrested(Ped ped) { return false; }
    }
}
