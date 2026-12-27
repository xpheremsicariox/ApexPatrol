using System;
using ApexPatrol.Configuration;

namespace ApexPatrol.Behavior
{
    internal enum DriverResponse { Cooperate, Hesitate, Flee }
    internal enum EncounterOutcome { None, Warning, Citation, AssistanceRequired, Fled, SimulatedDetention, MedicalRequested, HandedOff, Aborted }

    // Stable per-encounter fictional traits. Never infer from model, gender, ethnicity or district.
    internal sealed class DriverProfile
    {
        internal readonly bool Nervous;
        internal readonly bool Impaired;
        internal readonly bool Wanted;
        internal readonly DriverResponse Response;

        private DriverProfile(bool nervous, bool impaired, bool wanted, DriverResponse response)
        {
            Nervous = nervous;
            Impaired = impaired;
            Wanted = wanted;
            Response = response;
        }

        internal static DriverProfile Create(Random random, PatrolSettings settings)
        {
            if (!settings.EnableCivilianBehavior)
                return new DriverProfile(false, false, false, DriverResponse.Cooperate);
            bool nervous = random.Next(100) < settings.NervousChance;
            bool impaired = random.Next(100) < settings.ImpairedChance;
            bool wanted = random.Next(100) < settings.WarrantChance;
            bool flee = random.Next(100) < settings.FleeChance;
            return new DriverProfile(nervous, impaired, wanted, flee ? DriverResponse.Flee :
                (nervous || impaired ? DriverResponse.Hesitate : DriverResponse.Cooperate));
        }

        internal EncounterOutcome ResolveContact(Random random, int warningChance)
        {
            if (Wanted || Impaired) return EncounterOutcome.AssistanceRequired;
            // Nervous behavior alone is not grounds for a harsher result.
            return random.Next(100) < warningChance ? EncounterOutcome.Warning : EncounterOutcome.Citation;
        }
    }
}
