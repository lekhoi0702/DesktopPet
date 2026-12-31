using System.Windows;
using System.Windows.Media;
using DesktopPet.Core.Models;
using DesktopPet.Core.Services;

namespace DesktopPet.App.Rendering;

public partial class PetVisualControl
{
    private readonly MatrixTransform _leftStep = new(), _rightStep = new(), _torso = new();
    private double _previousX, _previousY, _stridePhase, _strideSpeed;
    private long _strideTick;

    private bool UpdateStride(PetEntity pet, PetRuntimeState runtime, long tick, double size)
    {
        if (PepeMotionSpriteLoader.IsActiveFor(pet) || HazenMotionSpriteLoader.IsActiveFor(pet))
        {
            LeftFoot.Visibility = RightFoot.Visibility = Visibility.Collapsed;
            SpriteImage.RenderTransform = Transform.Identity;
            _strideSpeed = 0;
            _previousX = pet.PositionX;
            _previousY = pet.PositionY;
            _strideTick = tick;
            return false;
        }

        var dx = pet.PositionX - _previousX;
        var dy = pet.PositionY - _previousY;
        var distance = Math.Sqrt(dx * dx + dy * dy);
        var dt = (tick - _strideTick) / 1000.0;
        _previousX = pet.PositionX;
        _previousY = pet.PositionY;
        _strideTick = tick;

        var walking = runtime.AnimationState == PetAnimationState.Walk && !runtime.IsFlying;
        var eligible = runtime.Gesture is (WindowGesture.None or WindowGesture.Chase or WindowGesture.Yield) &&
            !runtime.IsFlying && runtime.LadderFrame == 0 && runtime.Pose == RidePose.None && pet.IsAlive && pet.Stage != GrowthStage.Egg &&
            (walking || runtime.AnimationState == PetAnimationState.Idle);
        // Never interpret a drag, teleport or resume as an enormous step.
        if (!eligible || dt > 0.25 || distance > 48)
            _strideSpeed = 0;
        else if (dt > 0)
        {
            var target = walking ? Math.Min(190, distance / dt) : 0;
            _strideSpeed += (target - _strideSpeed) * (1 - Math.Exp(-dt * 22));
            if (walking)
            {
                var stepLength = LifeStageProfile.For(pet.Stage).StepLength;
                _stridePhase = AdultStride.Advance(_stridePhase, distance / stepLength, _strideSpeed);
            }
        }

        var facing = runtime.FacingRight;
        if (StudioSpriteLoader.UsesOutfitSprite(pet.OutfitId, pet.Species, pet.Stage))
        {
            LeftFoot.Visibility = RightFoot.Visibility = Visibility.Collapsed;
            SpriteImage.RenderTransform = Transform.Identity;
            if (walking && _strideSpeed >= 2)
            {
                bool secondStep = Math.Sin(_stridePhase) < 0;
                if (StudioSpriteLoader.OutfitWalkStep(pet.OutfitId, pet.Species, pet.Stage, secondStep, facing) is { } outfitStep)
                {
                    SpriteImage.Source = outfitStep;
                    return true;
                }
            }
            return false;
        }

        if (AgeIllustration.HasDrawing(pet.Stage))
        {
            LeftFoot.Visibility = RightFoot.Visibility = Visibility.Collapsed;
            SpriteImage.RenderTransform = Transform.Identity;
            if (walking && _strideSpeed >= 2)
            {
                bool secondStep = Math.Sin(_stridePhase) < 0;
                if (StudioSpriteLoader.AgeWalkStep(pet.Species, pet.Stage, secondStep, facing) is { } step)
                {
                    SpriteImage.Source = step;
                    return true;
                }
            }
            return false;
        }

        if (!PetCareService.UsesAdultSprites(pet.Stage) && _strideSpeed >= 2)
        {
            LeftFoot.Visibility = RightFoot.Visibility = Visibility.Collapsed;
            var beat = Math.Sin(_stridePhase);
            var frame = Math.Abs(beat) < 0.48 ? 0 : beat > 0 ? 1 : 2;
            if (StudioSpriteLoader.YoungStep(pet.Species,frame,facing) is { } step)
            {
                SpriteImage.Source = step;
                SpriteImage.RenderTransform = Transform.Identity;
                return true;
            }
        }
        if (!PetCareService.UsesAdultSprites(pet.Stage) || _strideSpeed < 2 ||
            StudioSpriteLoader.LoadAdultPart(pet.Species, "body", facing) is not { } body ||
            StudioSpriteLoader.LoadAdultPart(pet.Species, "left", facing) is not { } left ||
            StudioSpriteLoader.LoadAdultPart(pet.Species, "right", facing) is not { } right)
        {
            LeftFoot.Visibility = RightFoot.Visibility = Visibility.Collapsed;
            SpriteImage.RenderTransform = Transform.Identity;
            return false;
        }

        LeftFoot.Visibility = RightFoot.Visibility = Visibility.Visible;
        LeftFoot.Source = left;
        RightFoot.Source = right;
        SpriteImage.Source = body;
        LeftFoot.RenderTransform = _leftStep;
        RightFoot.RenderTransform = _rightStep;
        SpriteImage.RenderTransform = _torso;
        double dir = facing ? 1 : -1;
        var stride = AdultStride.Sample(_stridePhase, _strideSpeed);
        var center = size / 2;
        var ground = size * 0.95;
        var torso = Matrix.Identity;
        torso.RotateAt(dir * stride.Lean, center, ground - size * 0.20);
        torso.Translate(0, -stride.Rise);
        _torso.Matrix = torso;

        // In a left-facing drawing the left foot starts behind its resting point.
        var legPivot = size * 0.10;
        var legLength = size * 0.175;
        _leftStep.Matrix = Foot(-stride.Reach, stride.LeftLift, center + dir * legPivot);
        _rightStep.Matrix = Foot(stride.Reach, stride.RightLift, center - dir * legPivot);
        Matrix Foot(double reach, double lift, double pivot)
        {
            var m = Matrix.Identity;
            m.RotateAt(-dir * lift * 1.6, pivot, ground);
            // Keep the top of the leg tucked under the hem while the toe travels.
            var shear = dir * reach / legLength;
            m.Append(new Matrix(1, 0, shear, 1, -shear * (ground - legLength), 0));
            m.Translate(0, -lift);
            return m;
        }
        return true;
    }
}









