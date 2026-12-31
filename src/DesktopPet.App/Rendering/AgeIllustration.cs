using DesktopPet.Core.Models;
using DesktopPet.Core.Sprites;

namespace DesktopPet.App.Rendering;

internal static class AgeIllustration
{
    public static bool HasDrawing(GrowthStage stage) =>
        LifecycleSpritePathResolver.HasAgePoseSuite(stage);

    public static bool UseIdleGesture(PetEntity pet, PetRuntimeState runtime) =>
        pet.IsAlive && HasDrawing(pet.Stage) && !runtime.IsFlying && !runtime.OnRide &&
        runtime.LadderFrame == 0 && runtime.Pose == RidePose.None &&
        runtime.AnimationState is PetAnimationState.Idle or PetAnimationState.Walk;
}
