using DesktopPet.Core.Models;

namespace DesktopPet.Core.Services;

public enum Ride { Swing, Slide, Seesaw }

public readonly record struct Ambience(bool Night, bool Rain, bool Morning, bool Snow)
{
    public static Ambience At(DateTimeOffset local, SeasonThemeMode? season, bool enabled)
    {
        if (!enabled || season is null or SeasonThemeMode.Off) return default;
        var hour = local.Hour;
        bool winter = season == SeasonThemeMode.Winter;
        return new(hour >= 19 || hour < 5, false, hour is >= 5 and < 9, winter);
    }
}

public static class Temperament
{
    public static string Of(Guid id) => (unchecked((uint)id.GetHashCode()) % 5) switch
    {
        0 => "Tinh nghịch", 1 => "Nhút nhát", 2 => "Tò mò", 3 => "Thích ngủ", _ => "Thân thiện"
    };
}

public sealed class PlaySession(Ride kind, PetEntity first, PetEntity? second)
{
    public Ride Kind { get; } = kind;
    public PetEntity First { get; } = first;
    public PetEntity? Second { get; } = second;
    public double Time { get; internal set; }
    internal bool Mounted { get; set; }
    internal double ApproachSeconds { get; set; }
    public bool Contains(PetEntity pet) => First == pet || Second == pet;
    public const double Summit = 1.8, PushOff = 2.48, Exit = 3.85, Landing = 4.18;
    public double Duration => Kind == Ride.Slide ? 4.68 : 7;
    public RidePose Pose => Kind switch
    {
        Ride.Slide when Time < Summit => RidePose.None,
        Ride.Slide when Time < PushOff => RidePose.Seated,
        Ride.Slide when Time < Landing => RidePose.Sliding,
        Ride.Slide => RidePose.Landing,
        _ when Time < .18 => RidePose.None,
        _ when Time > Duration - .24 => RidePose.Landing,
        _ => RidePose.Seated
    };
    public double Progress => Math.Clamp((Time - PushOff)/(Exit - PushOff), 0, 1);
    public double Angle => Kind == Ride.Slide ? 0 :
        (Kind == Ride.Swing ? 19 : 13) * Math.Sin(Time * Math.Tau * 3 / Duration)
            * Math.Clamp(Math.Min(Time,Duration-Time) * 1.8,0,1);

    public const double ToyBaseWidth = 180.0;
    public const double ToyBaseHeight = 116.0;
    public const double ToySizeFactor = 0.65;

    public static double Scale(WorkAreaRect area) => Math.Clamp((area.Width - 690) / 570, 0.62, 1) * ToySizeFactor;
    public static double ToyWidth(WorkAreaRect area) => ToyBaseWidth * Scale(area);
    public static double ToyHeight(WorkAreaRect area) => ToyBaseHeight * Scale(area);
    public static double Center(Ride kind, WorkAreaRect area) =>
        area.Left + area.Width * 0.47 + ((int)kind - 1) * 191 * Scale(area);
    public static (double Left, double Top) DefaultPosition(Ride kind, WorkAreaRect area)
    {
        var w = ToyWidth(area);
        var h = ToyHeight(area);
        var left = Math.Clamp(Center(kind, area) - w / 2, area.Left, Math.Max(area.Left, area.Right - w));
        var top = Math.Max(area.Top, area.Bottom - h);
        return (left, top);
    }
    // Coordinates in the same 180-unit illustration space as the WPF controls.
    public (double X, double Height) Seat(bool second)
    {
        double rad = Angle * Math.PI / 180;
        double side = second ? 71 : -71;
        double mount = Math.Clamp(Math.Min(Time, Duration-Time) * 2, 0, 1);
        mount = mount * mount * (3 - 2 * mount);
        if (Kind == Ride.Swing)
            return (-74 * Math.Sin(rad), (96 - 74 * Math.Cos(rad)) * mount);
        if (Kind == Ride.Seesaw)
            return (side * Math.Cos(rad), (39 - side * Math.Sin(rad)) * mount);
        // Four stair treads, a pause at the lip, acceleration down the chute and a short runout.
        double step = Math.Min(Time / Summit, 1) * 4;
        double fraction = step - Math.Floor(step);
        double climb = (Math.Floor(step) + fraction * fraction * (3 - 2 * fraction)) / 4;
        double slide = Progress * Progress * (2 - Progress);
        double slope = Math.Clamp((slide - .04) / .76, 0, 1);
        double glide = slope * slope * (3 - 2 * slope);
        double outwards = Math.Clamp((Time - Exit)/(Landing - Exit),0,1);
        // Align the planted paw with the narrow ladder before crossing to the lip.
        double cross = Math.Clamp((Time - 1.49) / .31, 0, 1);
        return (-66 + 23 * climb + 10 * cross * cross * (3 - 2 * cross) + 112 * slide + 16 * outwards,
            84 * climb + 3 * Math.Sin(Math.PI * fraction) - 69 * glide - 15 * outwards * outwards);
    }
}

public sealed partial class DesktopWorldEngine
{
    private void Meet(PetEntity a, PetEntity b, PetRuntimeState ra, PetRuntimeState rb, WorkAreaRect area)
    {
        static void Remember(PetEntity p, PetEntity other)
        {
            p.Meetings = p.FriendId == other.Id ? p.Meetings + 1 : 1;
            p.FriendId = other.Id;
        }
        Remember(a,b);
        Remember(b,a);
        var familiar = a.Meetings > 1 && b.Meetings > 1;
        bool nap = familiar && (Sky.Night || a.Meetings % 3 == 0 ||
            Temperament.Of(a.Id) == "Thích ngủ" || Temperament.Of(b.Id) == "Thích ngủ");
        bool gentle = a.Stage is GrowthStage.Newborn or GrowthStage.Senior ||
                      b.Stage is GrowthStage.Newborn or GrowthStage.Senior;
        bool play = familiar && !gentle && !nap &&
                    (a.Meetings % 2 == 0 || a.Stage == GrowthStage.Teen || b.Stage == GrowthStage.Teen);
        string Line(PetEntity p, PetEntity other) => p.Stage switch
        {
            GrowthStage.Newborn => "Ôm mình với…",
            GrowthStage.Juvenile => "Có gì ở đằng kia nhỉ?",
            GrowthStage.Teen => "Đua đến kia nhé!",
            GrowthStage.MiddleAged => "Đi dạo cùng mình nhé?",
            GrowthStage.Senior => "Ngồi bên mình một lát nhé.",
            _ => Temperament.Of(p.Id) switch
            {
                "Nhút nhát" => familiar ? "Mình nhớ bạn!" : "Chào bạn…",
                "Tinh nghịch" => "Chơi đuổi bắt nhé!",
                "Tò mò" => "Đi khám phá nhé?",
                "Thích ngủ" => "Nghỉ chút nhé?",
                _ => $"Chào {other.Name}!"
            }
        };
        foreach (var p in new[]{a,b})
        {
            var r = GetOrCreateRuntime(p);
            r.VelocityX = r.VelocityY = r.TargetVelocityX = r.TargetVelocityY = r.HopOffsetY = 0;
            r.NuzzleSeconds = !nap && familiar && !play ? 2 : 0;
            r.Playmate = play ? (p == a ? b.Id : a.Id) : null;
            r.PlayDirection = p == a ? 1 : -1;
            var floorY = Math.Max(area.Top, area.Bottom - GetPetSize(p));
            if (nap && p.PositionY < floorY - 2.0)
            {
                WalkPetToGroundSleep(p, r, floorY, 5.0, p == a ? "Ngủ cùng nhé!" : "Zzz…");
            }
            else
            {
                TriggerActionAnimation(p.Id,nap ? PetAnimationState.Sleep : PetAnimationState.Happy,nap ? 5 : play ? 3 : 2);
                if (!nap && p.Species == PetSpecies.Pepe)
                {
                    StartPepeActivityInternal(p, r, play ? PepeActivity.LaughMood : PepeActivity.GreetWave, play ? 2.6 : 2.2);
                }
                else if (!nap && p.Species == PetSpecies.Hazen)
                {
                    StartHazenActivityInternal(p, r, play ? HazenActivity.LaughMood : HazenActivity.GreetWave, play ? 2.6 : 2.2);
                }
            }
        }
        TriggerSpeech(a.Id,nap ? "Ngủ cùng nhé!" : play ? "Nhảy cùng mình!" : Line(a,b), "heart",2);
        TriggerSpeech(b.Id,nap ? "Zzz…" : play ? "Một, hai, ba!" : familiar ? "Lại gặp nhau rồi!" : Line(b,a),"heart",2);
    }

    private readonly PlaySession?[] _rides = new PlaySession?[3];
    private PlaygroundState? _playground;
    public PlaySession? CurrentRide => _rides[0] ?? _rides[1] ?? _rides[2];
    public PlaySession? Occupant(Ride kind) => _rides[(int)kind];
    private bool Reserved(PetEntity p) => _rides[0]?.Contains(p) == true ||
        _rides[1]?.Contains(p) == true || _rides[2]?.Contains(p) == true;

    public static PlaygroundToyState GetToyState(PlaygroundState playground, Ride kind) => kind switch
    {
        Ride.Swing => playground.Swing,
        Ride.Slide => playground.Slide,
        _ => playground.Seesaw
    };

    public void EnsurePlaygroundPlaced(PlaygroundState playground, WorkAreaRect area)
    {
        ArgumentNullException.ThrowIfNull(playground);
        _playground = playground;
        var w = PlaySession.ToyWidth(area);
        var h = PlaySession.ToyHeight(area);
        var maxX = Math.Max(area.Left, area.Right - w);
        var maxY = Math.Max(area.Top, area.Bottom - h);
        foreach (var kind in Enum.GetValues<Ride>())
        {
            var toy = GetToyState(playground, kind);
            if (toy.PositionX < 0 || toy.PositionY < 0)
            {
                var (left, top) = PlaySession.DefaultPosition(kind, area);
                toy.PositionX = left;
                toy.PositionY = top;
            }
            else
            {
                toy.PositionX = Math.Clamp(toy.PositionX, area.Left, maxX);
                toy.PositionY = Math.Clamp(toy.PositionY, area.Top, maxY);
            }
        }
    }

    public void MovePlaygroundToy(PlaygroundState playground, Ride kind, double x, double y, WorkAreaRect area)
    {
        ArgumentNullException.ThrowIfNull(playground);
        _playground = playground;
        var w = PlaySession.ToyWidth(area);
        var h = PlaySession.ToyHeight(area);
        var maxX = Math.Max(area.Left, area.Right - w);
        var maxY = Math.Max(area.Top, area.Bottom - h);
        var toy = GetToyState(playground, kind);
        toy.PositionX = Math.Clamp(x, area.Left, maxX);
        toy.PositionY = Math.Clamp(y, area.Top, maxY);
        if (Occupant(kind) is { } active)
        {
            StopRide(area, false, active);
        }
    }

    public void ResetPlaygroundLayout(PlaygroundState playground, WorkAreaRect area)
    {
        ArgumentNullException.ThrowIfNull(playground);
        StopRide(area, false);
        playground.Swing.PositionX = playground.Swing.PositionY = -1;
        playground.Slide.PositionX = playground.Slide.PositionY = -1;
        playground.Seesaw.PositionX = playground.Seesaw.PositionY = -1;
        EnsurePlaygroundPlaced(playground, area);
    }

    public (double Left, double Top, double Width, double Height, double CenterX, double BottomY) GetToyBounds(Ride kind, WorkAreaRect area)
    {
        var w = PlaySession.ToyWidth(area);
        var h = PlaySession.ToyHeight(area);
        if (_playground is not null)
        {
            var toy = GetToyState(_playground, kind);
            if (toy.PositionX >= 0 && toy.PositionY >= 0)
            {
                var left = Math.Clamp(toy.PositionX, area.Left, Math.Max(area.Left, area.Right - w));
                var top = Math.Clamp(toy.PositionY, area.Top, Math.Max(area.Top, area.Bottom - h));
                return (left, top, w, h, left + w / 2, top + h);
            }
        }
        var (defLeft, defTop) = PlaySession.DefaultPosition(kind, area);
        return (defLeft, defTop, w, h, defLeft + w / 2, defTop + h);
    }

    // A slide needs clear space beyond its runout. Do not start neighboring rides
    // when toys are close enough that riders could overlap.
    private bool Busy(Ride kind, WorkAreaRect area)
    {
        if (Occupant(kind) != null) return true;
        var scale = PlaySession.Scale(area);
        if (scale / PlaySession.ToySizeFactor < .9 && CurrentRide != null) return true;
        var target = GetToyBounds(kind, area);
        foreach (var other in _rides)
        {
            if (other == null) continue;
            var ob = GetToyBounds(other.Kind, area);
            var minGap = (kind == Ride.Slide || other.Kind == Ride.Slide) ? 250 * scale : 190 * scale;
            if (Math.Abs(target.BottomY - ob.BottomY) < 130 * scale &&
                Math.Abs(target.CenterX - ob.CenterX) < minGap)
                return true;
        }
        return false;
    }

    private void KeepClear(PetEntity pet, PetRuntimeState r, WorkAreaRect area, bool dropped, double dt = 0)
    {
        var size = GetPetSize(pet);
        double center = pet.PositionX + size/2;
        double target = center;
        var scale = PlaySession.Scale(area);
        foreach (var ride in _rides)
        {
            if (ride == null) continue;
            var bounds = GetToyBounds(ride.Kind, area);
            if (!dropped && (pet.PositionY + size < bounds.Top - 52 || pet.PositionY > bounds.BottomY + 24)) continue;
            double toy = bounds.CenterX;
            double clearance = 100 * scale + size/2 + 6;
            if (Math.Abs(target-toy) >= clearance) continue;
            target = toy + (target < toy ? -clearance : clearance);
            if (target > area.Right-size/2) target = toy-clearance;
            if (target < area.Left+size/2) target = toy+clearance;
        }
        if (Math.Abs(target-center) < .01) return;
        double direction = Math.Sign(target-center);
        double movement = dropped ? Math.Abs(target-center) : Math.Min(Math.Abs(target-center), 150 * dt);
        pet.PositionX = Math.Clamp(pet.PositionX + direction * movement, area.Left, Math.Max(area.Left,area.Right-size));
        r.VelocityX = r.TargetVelocityX = direction * 38;
        r.FacingRight = direction > 0;
        r.AnimationState = PetAnimationState.Walk;
    }
    public Ambience Sky { get; set; }
    private double _nextRide = 16;
    private Ride _nextToy;
    private double _nextWeatherReaction = 9;

    private bool Available(PetEntity pet, IReadOnlyList<PetEntity> pets)
    {
        var r = GetOrCreateRuntime(pet);
        for(int i = 0; i < pets.Count; i++)
            if (GetOrCreateRuntime(pets[i]).StackedOnPetId == pet.Id) return false;
        return pet.IsAlive && !pet.IsSick && !pet.IsInHouse && !pet.IsOnSleepBed &&
            pet.Stage != GrowthStage.Egg && !r.IsDragging && !r.IsFalling && !r.IsThrown &&
            !r.IsWallSplatted && !r.IsFloorSkidding && !r.IsBathing && !r.PairSceneId.HasValue &&
            !r.StackedOnPetId.HasValue && !r.IsPerchedOnWindow && r.DestinationKind != PetDestinationKind.WindowPerch;
    }

    public bool StartRide(Ride kind, IReadOnlyList<PetEntity> pets, WorkAreaRect area, PetEntity? preferred = null)
    {
        if (Busy(kind,area) || Ball.IsActive || Laser.IsActive) return false;
        var center = GetToyBounds(kind, area).CenterX;
        var riders = pets.Where(p => !Reserved(p) && Available(p,pets) && GetOrCreateRuntime(p).ActionLockRemainingSeconds <= 0)
            .OrderBy(p => p == preferred ? -1 : Math.Abs(p.PositionX + GetPetSize(p)/2 - center)).Take(2).ToArray();
        if (preferred != null && !riders.Contains(preferred)) return false;
        if (riders.Length < (kind == Ride.Seesaw ? 2 : 1)) return false;
        if (kind == Ride.Seesaw && riders[0].PositionX > riders[1].PositionX)
            (riders[0],riders[1]) = (riders[1],riders[0]);
        _rides[(int)kind] = new(kind, riders[0], kind == Ride.Seesaw ? riders[1] : null);
        ClearDestination(GetOrCreateRuntime(riders[0]));
        if (kind == Ride.Seesaw) ClearDestination(GetOrCreateRuntime(riders[1]));
        _nextRide = 48;
        return true;
    }

    private void FindFreeGround(PetEntity pet, IReadOnlyList<PetEntity> pets, WorkAreaRect area, Ride requested)
    {
        // The nearest free interval starts at a screen, toy or pet boundary.
        var width = GetPetSize(pet);
        var scale = PlaySession.Scale(area);
        var blocks = new List<(double Left, double Right)>();
        foreach (var kind in Enum.GetValues<Ride>())
        {
            if (kind != requested && Occupant(kind) == null) continue;
            var bounds = GetToyBounds(kind, area);
            if (kind != requested && Math.Abs(bounds.BottomY - (pet.PositionY + width)) > 110 * scale) continue;
            var x = bounds.CenterX;
            var radius = 102 * scale + 6;
            blocks.Add((x - radius - width, x + radius));
        }
        foreach (var other in pets)
        {
            if (other == pet || other.IsInHouse || other.PositionY >= area.Bottom) continue;
            var size = GetPetSize(other);
            if (other.PositionY + size > pet.PositionY)
                blocks.Add((other.PositionX - width - 4, other.PositionX + size + 4));
        }
        var origin = pet.PositionX;
        var best = double.PositiveInfinity;
        void Consider(double x)
        {
            var distance = Math.Abs(x - origin);
            if (distance >= best || x < area.Left || x + width > area.Right) return;
            foreach (var block in blocks)
                if (x > block.Left && x < block.Right) return;
            pet.PositionX = x;
            best = distance;
        }
        Consider(origin);
        Consider(area.Left);
        Consider(area.Right - width);
        foreach (var block in blocks)
        {
            Consider(block.Left);
            Consider(block.Right);
        }
    }

    public bool DropOnToy(PetEntity pet, IReadOnlyList<PetEntity> pets, WorkAreaRect area)
    {
        var r = GetOrCreateRuntime(pet);
        var size = GetPetSize(pet);
        if (!r.IsDragging || HasPendingFastThrow(r)) return false;
        var scale = PlaySession.Scale(area);
        foreach (var kind in Enum.GetValues<Ride>())
        {
            var bounds = GetToyBounds(kind, area);
            if (pet.PositionY + size < bounds.Top - 10 || pet.PositionY > bounds.BottomY + 12) continue;
            if (Math.Abs(pet.PositionX + size / 2 - bounds.CenterX) > 90 * scale) continue;
            r.IsDragging = false;
            if (StartRide(kind,pets,area,pet))
            {
                r.DynamicTiltDegrees = r.DragSmoothVelocityX = 0;
                return true;
            }
            if (Busy(kind,area) || kind == Ride.Seesaw)
            {
                r.DynamicTiltDegrees = r.DragSmoothVelocityX = 0;
                pet.PositionY = Math.Max(area.Top, area.Bottom-size);
                double center = bounds.CenterX;
                pet.PositionX = Math.Clamp(center + (pet.PositionX + size / 2 < center ? -1 : 1)
                    * (102 * scale + size / 2 + 6) - size / 2, area.Left, Math.Max(area.Left, area.Right-size));
                KeepClear(pet,r,area,true);
                FindFreeGround(pet, pets, area, kind);
                TriggerSpeech(pet.Id,"Mình đợi lượt nhé!",null,1.5);
                return true;
            }
            r.IsDragging = true;
        }
        return false;
    }

    public void UpdateLeisure(IReadOnlyList<PetEntity> pets, WorkAreaRect area, double dt, bool visible)
    {
        if (!visible) StopRide(area, false);
        if (visible && CurrentRide == null && (_nextRide -= dt) <= 0)
        {
            _nextRide = 14;
            StartRide(_nextToy, pets, area);
            _nextToy = (Ride)(((int)_nextToy + 1) % 3);
        }

        if ((_nextWeatherReaction -= dt) > 0) return;
        _nextWeatherReaction = 65;
        if (Sky == default || Ball.IsActive || Laser.IsActive) return;
        var pet = pets.FirstOrDefault(p => Available(p,pets) && !Reserved(p) &&
            GetOrCreateRuntime(p).ActionLockRemainingSeconds <= 0);
        if (pet == null) return;
        bool nap = Sky.Night && pet.Species != PetSpecies.Owl;
        string weatherLine = Sky.Night
            ? (pet.Species == PetSpecies.Owl ? "Đêm nay trăng đẹp quá! Hú hú~" : "Ngủ ngon nhé!")
            : Sky.Morning ? "Chào buổi sáng!" : "Tuyết rơi kìa!";
        var floorY = Math.Max(area.Top, area.Bottom - GetPetSize(pet));
        if (nap && pet.PositionY < floorY - 2.0)
        {
            WalkPetToGroundSleep(pet, GetOrCreateRuntime(pet), floorY, 6.0, weatherLine);
        }
        else
        {
            TriggerSpeech(pet.Id, weatherLine, nap ? null : "sparkle");
            TriggerActionAnimation(pet.Id, nap ? PetAnimationState.Sleep : PetAnimationState.Happy, nap ? 6 : 1.8);
        }
    }

    private void AdvanceRide(IReadOnlyList<PetEntity> pets, WorkAreaRect area, double dt)
    {
        foreach (var ride in _rides)
            if (ride != null) AdvanceOne(ride,pets,area,dt);
    }

    private void AdvanceOne(PlaySession ride,IReadOnlyList<PetEntity> pets, WorkAreaRect area, double dt)
    {
        bool Valid(PetEntity p) => pets.Contains(p) && Available(p,pets) && GetOrCreateRuntime(p).ActionLockRemainingSeconds <= 0;
        if (Ball.IsActive || Laser.IsActive || !Valid(ride.First) || (ride.Second != null && !Valid(ride.Second)))
        {
            StopRide(area,false,ride);
            return;
        }

        // Bound approach time even if the work area keeps changing.
        if (!ride.Mounted)
        {
            ride.ApproachSeconds += dt;
            if (ride.ApproachSeconds > 2 + area.Width/120 + area.Height/120)
            {
                StopRide(area,false,ride);
                return;
            }
        }
        else ride.Time = Math.Min(ride.Duration, ride.Time + dt);

        bool Move(PetEntity p, bool second)
        {
            var r = GetOrCreateRuntime(p);
            var seat = ride.Seat(second);
            var size = GetPetSize(p);
            var scale = PlaySession.Scale(area);
            var bounds = GetToyBounds(ride.Kind, area);
            var seatX = seat.X * scale;
            // On compact screens two seated adults still need room for their feet.
            if (ride.Kind == Ride.Seesaw)
                seatX = Math.CopySign(Math.Max(Math.Abs(seatX), size * .39), seatX);
            var x = Math.Clamp(bounds.CenterX + seatX - size/2,area.Left,Math.Max(area.Left,area.Right-size));
            var y = Math.Max(area.Top,bounds.BottomY-size-seat.Height*scale);
            var dx = x-p.PositionX;
            var dy = y-p.PositionY;
            var distance = Math.Sqrt(dx*dx+dy*dy);
            var approachSpeed = 135.0 * LifeStageProfile.For(p.Stage).Pace;
            bool arriving = !ride.Mounted && distance > dt*approachSpeed;
            var amount = arriving ? dt*approachSpeed/distance : 1;
            p.PositionX += dx*amount;
            p.PositionY += dy*amount;
            r.VelocityX = r.VelocityY = r.TargetVelocityX = r.TargetVelocityY = 0;
            r.HopOffsetY = 0;
            r.Pose = ride.Pose;
            bool climbing = ride.Mounted && ride.Kind == Ride.Slide && ride.Time < PlaySession.Summit;
            double cycle = ride.Time / PlaySession.Summit * 4;
            double grip = Math.Sin(cycle * Math.Tau);
            r.LadderFrame = climbing ? (grip > 0 ? 1 : 2) : 0;
            r.RideTilt = ride.Kind switch
            {
                Ride.Slide when climbing => 5 + 5 * grip,
                Ride.Slide when ride.Pose == RidePose.Sliding => 15 * Math.Sin(ride.Progress * Math.PI),
                Ride.Slide when ride.Pose == RidePose.Seated => -6 * Math.Sin((ride.Time-PlaySession.Summit)*Math.PI/.68),
                Ride.Swing => ride.Angle * 0.76,
                _ => ride.Angle * 0.42
            };
            r.RideBounce = ride.Kind == Ride.Slide && ride.Time is > PlaySession.Exit and < PlaySession.Landing
                ? 4 * Math.Sin((ride.Time - PlaySession.Exit) * Math.PI / .33) : 0;
            r.RideSquash = ride.Pose == RidePose.Landing ?
                Math.Sin(Math.PI * (ride.Duration - ride.Time) / (ride.Kind == Ride.Slide ? .50 : .24)) * .105 : 0;
            if (climbing) r.RideSquash = .032 * Math.Cos(cycle * Math.Tau);
            r.FacingRight = arriving ? dx>0 : !second;
            r.AnimationState = arriving || (ride.Kind==Ride.Slide && ride.Time<PlaySession.Summit) ?
                PetAnimationState.Walk : PetAnimationState.Idle;
            return !arriving;
        }

        var ready = Move(ride.First,false);
        if (ride.Second != null) ready &= Move(ride.Second,true);
        if (!ready) return;
        if (!ride.Mounted) TriggerSpeech(ride.First.Id, ride.Kind == Ride.Slide ? "Trượt nào!" : "Lên cao nào!", "heart",1.6);
        ride.Mounted = true;
        if (ride.Time >= ride.Duration) StopRide(area,true,ride);
    }

    public void StopRide(WorkAreaRect area,bool finished,PlaySession? ride = null)
    {
        if (ride == null)
        {
            foreach (var active in _rides)
                if (active != null) StopRide(area,finished,active);
            return;
        }
        _rides[(int)ride.Kind] = null;
        void Release(PetEntity p)
        {
            if (!_runtimes.TryGetValue(p.Id,out var r)) return;
            r.OnRide = false;
            r.LadderFrame = 0;
            r.Pose = RidePose.None;
            r.RideTilt = r.RideBounce = r.RideSquash = 0;
            if (r.IsDragging || r.IsBathing || p.IsInHouse || p.IsOnSleepBed || r.StackedOnPetId.HasValue) return;
            if (p.PositionY < area.Bottom-GetPetSize(p)-1)
            {
                r.IsFalling = true;
                r.FallStartY = area.Bottom;
            }
            if (!finished || !p.IsAlive) return;
            r.ActiveQuirkEffect = "sparkle";
            r.QuirkRemainingSeconds = 1.25;
            p.Happiness = Math.Min(100,p.Happiness+5);
            TriggerActionAnimation(p.Id,PetAnimationState.Happy,1.2);
            TriggerSpeech(p.Id,"Vui quá!", "heart",1.6);
        }
        Release(ride.First);
        if (ride.Second != null) Release(ride.Second);
    }
}
















