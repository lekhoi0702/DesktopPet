using DesktopPet.Core.Models;

namespace DesktopPet.Core.Services;

public sealed partial class DesktopWorldEngine
{
    public (double X, double Y)? WindowCursor { get; set; }

    private static bool SameFrame(WindowPlatformRect a, WindowPlatformRect b) =>
        a.Id != 0 || b.Id != 0 ? a.Id == b.Id :
        Math.Abs(a.Origin - b.Origin) < 24 && Math.Abs(a.Top - b.Top) <= 18;

    // Keep the physical frame origin independent of the exposed parts of its top.
    private IReadOnlyList<WindowPlatformRect> FreeLedges(IReadOnlyList<WindowPlatformRect> frames,
        PetEntity pet, IReadOnlyList<PetEntity> pets, WorkAreaRect area)
    {
        if (frames.Count == 0) return [];
        var size = GetPetSize(pet);
        var ledges = new List<WindowPlatformRect>(frames.Count);
        var parts = new List<(double Left, double Right)>();
        void Cut(double x, double right)
        {
            for (int j = parts.Count - 1; j >= 0; j--)
            {
                var part = parts[j];
                if (part.Right <= x || part.Left >= right) continue;
                parts.RemoveAt(j);
                if (x > part.Left) parts.Add((part.Left, x));
                if (right < part.Right) parts.Add((right, part.Right));
            }
        }

        for (int i = 0; i < frames.Count; i++)
        {
            var frame = frames[i];
            if (frame.OccluderOnly || frame.Top < area.Top + size - 6 || frame.Top > area.Bottom - 6) continue;
            parts.Clear();
            parts.Add((Math.Max(area.Left, frame.Left), Math.Min(area.Right, frame.Right)));
            for (int j = 0; j < i && parts.Count != 0; j++)
            {
                var front = frames[j];
                if (front.Top <= frame.Top + 5 && front.Top + front.Height > frame.Top - size)
                    Cut(front.Left, front.Right);
            }
            foreach (var other in pets)
            {
                if (other.Id == pet.Id || !other.IsAlive || !_runtimes.TryGetValue(other.Id, out var peer)) continue;
                var width = GetPetSize(other);
                if (peer.Support is { } support && SameFrame(frame, support))
                {
                    // Project peers not yet advanced to this sample before testing collision.
                    var x = other.PositionX + TranslationX(support, frame);
                    Cut(x + 6, x + width - 6);
                }
                if (peer.DestinationWindow is { } goal && SameFrame(frame, goal))
                    Cut(peer.DestinationX + 6, peer.DestinationX + width - 6);
            }
            foreach (var (left, right) in parts)
                if (right - left >= size + 16)
                    ledges.Add(frame with { Left = left, Width = right - left, FrameLeft = frame.Left, FrameWidth = frame.Width });
        }
        return ledges;
    }

    private static double TranslationX(WindowPlatformRect old, WindowPlatformRect next) =>
        old.Id != 0 && Math.Abs(next.Span - old.Span) < 1 ? next.Origin - old.Origin : 0;

    private static WindowPlatformRect? TrackSupport(IReadOnlyList<WindowPlatformRect> ledges,
        PetEntity pet, PetRuntimeState rt, double size)
    {
        if (rt.Support is not { Id: not 0 } old)
            return FindTrackedPerchWindow(ledges, rt, pet.PositionX + size / 2);
        foreach (var w in ledges)
        {
            if (w.Id != old.Id) continue;
            var dx = TranslationX(old, w);
            var dy = w.Top - old.Top;
            var distance = Math.Sqrt(dx * dx + dy * dy);
            var seconds = Math.Clamp((w.SampleMs - old.SampleMs) / 1000.0, .032, .15);
            if (distance > Math.Max(size * .8, seconds * 2100)) return null;
            var x = pet.PositionX + dx;
            var bound = Math.Clamp(x, w.Left + 8, w.Right - size - 8);
            if (Math.Abs(bound - x) > size * .32) continue;
            if (distance > .5 || Math.Abs(w.Span - old.Span) > .5)
            {
                rt.BalanceSeconds = .28;
                rt.WindowLean = Math.Clamp(-dx / seconds * .018, -14, 14);
                rt.WindowBounce = Math.Clamp(dy / seconds * .012, -7, 7);
                rt.GestureSeconds = 0;
                rt.VelocityX = rt.TargetVelocityX = rt.HopOffsetY = 0;
            }
            // Take a short step away from a shrinking edge before it reaches the feet.
            if (w.Span < old.Span && Math.Abs(x - bound) < .5)
            {
                var inset = Math.Min(12, (w.Width - size - 16) / 2);
                if (w.Origin > old.Origin) bound = Math.Max(bound, w.Left + 8 + inset);
                if (w.Origin + w.Span < old.Origin + old.Span) bound = Math.Min(bound, w.Right - size - 8 - inset);
            }
            pet.PositionX = bound;
            return w;
        }
        return null;
    }

    private static WindowPlatformRect? FindMatchingLedge(IReadOnlyList<WindowPlatformRect>? ledges, WindowPlatformRect goal, double x, double size)
    {
        if (ledges == null) return null;
        foreach (var w in ledges)
            if (SameFrame(goal, w) && Math.Abs(w.Top - goal.Top) < 1 &&
                Math.Abs(w.Origin - goal.Origin) < 1 && Math.Abs(w.Span - goal.Span) < 1 &&
                x >= w.Left + 7.99 && x + size <= w.Right - 7.99) return w;
        return null;
    }

    private static bool HasLanding(IReadOnlyList<WindowPlatformRect>? ledges, WindowPlatformRect goal, double x, double size) =>
        FindMatchingLedge(ledges, goal, x, size).HasValue;

    private static bool SideClear(IReadOnlyList<WindowPlatformRect> frames, WindowPlatformRect w,
        int side, double y, double size, WorkAreaRect area)
    {
        var edge = side < 0 ? w.Origin : w.Origin + w.Span;
        if (Math.Abs(edge - (side < 0 ? w.Left : w.Right)) > .5) return false;
        var left = side < 0 ? edge - size : edge;
        if (left < area.Left || left + size > area.Right) return false;
        foreach (var front in frames)
        {
            if (SameFrame(w, front)) break;
            if (front.Left < left + size && front.Right > left &&
                front.Top < y + size && front.Top + front.Height > w.Top - size) return false;
        }
        return true;
    }

    private void GrabEdge(PetEntity pet, PetRuntimeState rt, WindowPlatformRect w, int side, WorkAreaRect area)
    {
        var size = GetPetSize(pet);
        WalkPetToWindow(pet, rt, w, area);
        rt.DestinationX = side < 0 ? w.Left + 8 : w.Right - size - 8;
        rt.ClimbSide = side;
        rt.ClimbProgress = 0;
        rt.PepeMantleProgress = 0;
        rt.PepeLastSlipCycle = 0;
        rt.PepeLastClimbSide = side;
        rt.PepeWalkingToWallEdge = false;
        rt.PepeTargetWallSide = 0;
        ClearPepeActivity(rt);
        rt.HazenMantleProgress = 0;
        rt.HazenLastSlipCycle = 0;
        rt.HazenLastClimbSide = side;
        rt.HazenWalkingToWallEdge = false;
        rt.HazenTargetWallSide = 0;
        ClearHazenActivity(rt);
        rt.FacingRight = side < 0;
        rt.Gesture = WindowGesture.Climb;
        rt.AnimationState = PetAnimationState.Idle;
    }

    private void ClimbEdge(PetEntity pet, PetRuntimeState rt, WindowPlatformRect w, WorkAreaRect area, double dt)
    {
        var size = GetPetSize(pet);
        var side = rt.ClimbSide;
        var outside = side < 0 ? w.Left - size : w.Right;
        var speed = CanFly(pet) ? 245 : pet.Species == PetSpecies.Cat ? 170 : 125;
        rt.IsFlying = CanFly(pet);
        rt.ClimbProgress += dt;
        var step = dt * speed;
        var y = rt.DestinationY;

        if (pet.Species is PetSpecies.Pepe or PetSpecies.Hazen)
        {
            bool isHazen = pet.Species == PetSpecies.Hazen;
            var grabIntro = isHazen ? HazenPoseResolver.WallGrabIntroSeconds : PepePoseResolver.WallGrabIntroSeconds;
            var cycleSeconds = isHazen ? HazenPoseResolver.WallCycleSeconds : PepePoseResolver.WallCycleSeconds;
            var prevClimb = Math.Max(0.0, rt.ClimbProgress - dt - grabIntro);
            var currClimb = Math.Max(0.0, rt.ClimbProgress - grabIntro);
            // Crawl with short pulls followed by a longer upward spring. Integrate
            // the distance curve over the step so contacts do not depend on FPS.
            step = PepeAscent(currClimb) - PepeAscent(prevClimb);

            // Occasional playful hand slip on tall window climbs (checked once per cycle)
            var floorY = Math.Max(area.Top, area.Bottom - size);
            int cycle = (int)Math.Floor(currClimb / cycleSeconds);
            int lastSlipCycle = isHazen ? rt.HazenLastSlipCycle : rt.PepeLastSlipCycle;
            if (cycle >= 1 && cycle != lastSlipCycle)
            {
                if (isHazen) rt.HazenLastSlipCycle = cycle;
                else rt.PepeLastSlipCycle = cycle;

                if (pet.PositionY < floorY - 90.0 && pet.PositionY > y + 80.0 && _random.NextDouble() < 0.12)
                {
                    if (isHazen) TriggerHazenWallSlip(pet, rt);
                    else TriggerPepeWallSlip(pet, rt);
                    return;
                }
            }

            // Begin mantling as soon as upper fingers reach w.Top so the pet never climbs past the top bar.
            var maxX = Math.Max(area.Left, area.Right - size);
            var winMinX = Math.Clamp(w.Left + 8.0, area.Left, maxX);
            var winMaxX = Math.Clamp(w.Right - size - 8.0, winMinX, maxX);
            var destX = Math.Clamp(rt.DestinationX, winMinX, winMaxX);
            rt.DestinationX = destX;

            var mantleTriggerY = Math.Clamp(w.Top - size * 0.05, y, floorY);
            double mantleProgress = isHazen ? rt.HazenMantleProgress : rt.PepeMantleProgress;
            var climbingEdge = mantleProgress <= 0.001 && pet.PositionY > mantleTriggerY + 1;
            if (climbingEdge)
            {
                var lateral = dt * speed * 4.0;
                pet.PositionX += Math.Clamp(outside - pet.PositionX, -lateral, lateral);
                pet.PositionY = Math.Max(mantleTriggerY, pet.PositionY - step);
                rt.Gesture = WindowGesture.Climb;
                if (isHazen) rt.HazenMantleProgress = 0;
                else rt.PepeMantleProgress = 0;
                rt.HopOffsetY = 0;
                return;
            }

            // Smooth 4-stage mantle over the top corner (climb 4 -> 5 -> 6 -> 7)
            // Keep hands & body inside the title bar bounds so the pet never overshoots outside the corner.
            rt.Gesture = WindowGesture.None;
            var m = Math.Min(1.0, mantleProgress + dt / 0.78);
            if (isHazen) rt.HazenMantleProgress = m;
            else rt.PepeMantleProgress = m;

            double xBlend = m < 0.25
                ? 0.76 + 0.07 * (m / 0.25)
                : m < 0.52
                    ? 0.83 + 0.07 * ((m - 0.25) / 0.27)
                    : m < 0.80
                        ? 0.90 + 0.06 * ((m - 0.52) / 0.28)
                        : 0.96 + 0.04 * ((m - 0.80) / 0.20);
            var mantleX = outside + (destX - outside) * xBlend;
            pet.PositionX = m >= 0.80
                ? Math.Clamp(mantleX, winMinX, winMaxX)
                : Math.Clamp(mantleX, area.Left, maxX);
            pet.PositionY = y;
            rt.AnimationState = PetAnimationState.Idle;
            rt.HopOffsetY = 0;
            if (m >= 1.0)
            {
                PerchPetOnWindow(pet, rt, w, area);
            }
            return;
        }

        var climbing = pet.PositionY > y + 1;
        var x = climbing ? outside : rt.DestinationX;
        if (!climbing) rt.Gesture = WindowGesture.None;
        var lateralStep = dt * speed * 1.8;
        pet.PositionX += Math.Clamp(x - pet.PositionX, -lateralStep, lateralStep);
        pet.PositionY = Math.Max(y, pet.PositionY - step);
        if (!climbing && !rt.IsFlying) rt.AnimationState = PetAnimationState.Walk;
        rt.HopOffsetY = 0;
        if (pet.PositionY <= y && Math.Abs(pet.PositionX - rt.DestinationX) < 1)
            PerchPetOnWindow(pet, rt, w, area);
    }

    private static double PepeAscent(double seconds)
    {
        var cycleLen = PepePoseResolver.WallCycleSeconds;
        var cycle = Math.Floor(seconds / cycleLen);
        var phase = (seconds - cycleLen * cycle) / cycleLen;
        static double Pull(double t)
        {
            t = Math.Clamp(t, 0, 1);
            return t * t * (3 - 2 * t);
        }
        return cycle * 215 + 42 * Pull(phase / .27) + 43 * Pull((phase - .27) / .27)
            + 130 * Pull((phase - .62) / .29);
    }

    private static void LeaveWindow(PetEntity pet, PetRuntimeState rt, double floorY, bool soft)
    {
        ClearDestination(rt);
        rt.IsPerchedOnWindow = false;
        rt.VelocityX = rt.VelocityY = rt.TargetVelocityX = rt.TargetVelocityY = rt.HopOffsetY = 0;
        rt.IsFlying = CanFly(pet) && pet.IsAlive && !pet.IsSick;
        if (rt.IsFlying) rt.TargetVelocityY = 65;
        rt.IsFalling = !rt.IsFlying && pet.PositionY < floorY;
        rt.SkipInitialLanding = rt.IsFalling;
        bool effectiveSoft = soft && pet.Species is not (PetSpecies.Pepe or PetSpecies.Hazen);
        rt.FallStartY = effectiveSoft ? floorY : pet.PositionY;
        rt.AnimationState = rt.IsFlying || effectiveSoft ? PetAnimationState.Idle : PetAnimationState.Dragged;
        rt.AiNextActionInSeconds = .6;
    }


    public static WindowGesture RestGesture(PetSpecies species) => species switch
    {
        PetSpecies.Cat or PetSpecies.Otter or PetSpecies.Capybara or PetSpecies.Panda => WindowGesture.Lounge,
        PetSpecies.Bird or PetSpecies.Owl or PetSpecies.Fox or PetSpecies.RedPanda or PetSpecies.Axolotl => WindowGesture.Peek,
        PetSpecies.Pepe or PetSpecies.Hazen => WindowGesture.Sit,
        _ => WindowGesture.Sit
    };

    private bool WindowActivity(PetEntity pet, PetRuntimeState rt, IReadOnlyList<PetEntity> pets,
        WindowPlatformRect w, IReadOnlyList<WindowPlatformRect> ledges, WorkAreaRect area, double dt)
    {
        var size = GetPetSize(pet);
        var min = w.Left + 8;
        var max = w.Right - size - 8;
        rt.PerchAge += dt;
        rt.DodgeCooldown = Math.Max(0, rt.DodgeCooldown - dt);
        rt.GestureSeconds = Math.Max(0, rt.GestureSeconds - dt);
        rt.BalanceSeconds = Math.Max(0, rt.BalanceSeconds - dt);
        rt.Gesture = WindowGesture.None;
        if (rt.ActionLockRemainingSeconds > 0) return true;
        if (rt.BalanceSeconds > 0)
        {
            rt.Gesture = WindowGesture.Balance;
            rt.AnimationState = PetAnimationState.Idle;
            return true;
        }
        if (pet.IsSick || pet.Stage == GrowthStage.Newborn)
        {
            rt.AnimationState = pet.IsSick ? PetAnimationState.Sick : PetAnimationState.Idle;
            return true;
        }

        if (WindowCursor is { } cursor && rt.DodgeCooldown <= 0 &&
            cursor.Y >= w.Top - 12 && cursor.Y <= w.Top + 36 &&
            Math.Abs(cursor.X - pet.PositionX - size / 2) < size * .8 && max - min > 18)
        {
            ClearDestination(rt);
            var right = cursor.X < pet.PositionX + size / 2;
            if (right ? max - pet.PositionX < 16 : pet.PositionX - min < 16) right = !right;
            rt.TargetVelocityX = rt.VelocityX = right ? 145 : -145;
            rt.AiNextActionInSeconds = .62;
            rt.DodgeCooldown = 1.8;
            rt.GestureSeconds = 0;
        }
        if (rt.DodgeCooldown > 1.2)
        {
            rt.Gesture = WindowGesture.Yield;
            return false;
        }
        if (rt.DestinationWindow.HasValue) return false;

        bool hasRider = false;
        PetEntity? friend = null;
        double nearest = double.MaxValue;
        foreach (var other in pets)
        {
            if (other.Id == pet.Id || !_runtimes.TryGetValue(other.Id, out var peer)) continue;
            if (peer.StackedOnPetId == pet.Id) hasRider = true;
            bool sameLaunch = peer.IsJumpClimbing &&
                Math.Abs(peer.JumpStartY + GetPetSize(other) - GetWindowPerchOverlap(other) - w.Top) < 1 &&
                peer.JumpStartX >= w.Origin && peer.JumpStartX < w.Origin + w.Span;
            if (!sameLaunch && (peer.Support is not { } support || !SameFrame(w, support))) continue;
            var distance = Math.Abs(other.PositionX - pet.PositionX);
            if (distance < nearest) (friend, nearest) = (other, distance);
        }
        if (friend != null && !hasRider && rt.PerchAge > .6)
        {
            var peer = GetOrCreateRuntime(friend);
            var dir = friend.PositionX > pet.PositionX ? 1 : -1;
            // Leave space at the destination for the leader, then follow onto the same frame.
            if (peer.DestinationWindow is { } next && rt.PerchRemainingSeconds > 3 &&
                Math.Abs(next.Top - w.Top) <= MaxGroundJumpHeightPx)
            {
                foreach (var target in ledges)
                {
                    if (!SameFrame(next, target) || !CanReachFrom(pet, w, target)) continue;
                    WalkPetToWindow(pet, rt, target, area);
                    rt.DestinationArrivalSpeech = "Chờ mình với~";
                    rt.GestureSeconds = 0;
                    return false;
                }
            }
            if (peer.IsJumpClimbing) return false;
            if (nearest < (dir > 0 ? size : GetPetSize(friend)) + 22)
            {
                if (rt.TargetVelocityX * dir > 0 && peer.TargetVelocityX * dir < 0)
                {
                    rt.TargetVelocityX = -dir * 52;
                    rt.VelocityX = 0;
                    rt.Gesture = WindowGesture.Yield;
                    rt.AiNextActionInSeconds = .9;
                    return false;
                }
                if (rt.PerchAge < 3.6 && peer.PerchAge < 3.6)
                {
                    rt.FacingRight = dir > 0;
                    rt.Gesture = WindowGesture.Sit;
                    rt.AnimationState = PetAnimationState.Idle;
                    rt.VelocityX = rt.TargetVelocityX = rt.HopOffsetY = 0;
                    return true;
                }
            }
            else if (nearest < size * 3.5 && peer.VelocityX * dir > 12 && rt.PerchAge < 7)
            {
                rt.Gesture = WindowGesture.Chase;
                rt.TargetVelocityX = dir * 95;
                rt.AiNextActionInSeconds = .5;
                return false;
            }
        }
        if (rt.PerchAge >= 1 && rt.PerchAge - dt < 1 && rt.GestureSeconds <= 0)
            rt.GestureSeconds = pet.Species is PetSpecies.Capybara or PetSpecies.Panda ? 3.4
                : pet.Species is PetSpecies.Pepe or PetSpecies.Hazen ? 3.2 : 1.65;
        if (rt.GestureSeconds > 0)
        {
            rt.Gesture = hasRider ? WindowGesture.Sit : RestGesture(pet.Species);
            rt.AnimationState = PetAnimationState.Idle;
            rt.VelocityX = rt.TargetVelocityX = rt.HopOffsetY = 0;
            rt.AiNextActionInSeconds = 0;
            return true;
        }
        if (hasRider)
        {
            rt.AnimationState = PetAnimationState.Idle;
            rt.Gesture = WindowGesture.Sit;
            return true;
        }
        if (pet.Species == PetSpecies.Penguin && Math.Abs(rt.VelocityX) > 16)
            rt.Gesture = WindowGesture.Slide;
        return false;
    }

    private static bool CanReachFrom(PetEntity pet, WindowPlatformRect from, WindowPlatformRect to)
    {
        if (SameFrame(from, to)) return false;
        if (CanFly(pet)) return true;
        // A friend may temporarily stand between us and the launch point.
        var gap = Math.Max(to.Left - (from.Origin + from.Span), from.Origin - to.Right);
        return gap <= MaxGroundJumpHorizGapPx && Math.Abs(from.Top - to.Top) <= MaxGroundJumpHeightPx;
    }
}
