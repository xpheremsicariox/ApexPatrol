using System;
using Rage;

namespace ApexPatrol.Interaction
{
    internal enum SceneAction { Respond, Decline, Briefing, Interview, Resolve, Citation, TakeOver, JoinPursuit }

    internal interface IPlayerScene
    {
        Guid SceneId { get; }
        string Title { get; }
        bool IsAvailable { get; }
        bool IsAccepted { get; }
        bool IsUrgent { get; }
        Vector3 Location { get; }
        string Execute(SceneAction action, Ped player);
    }
}
