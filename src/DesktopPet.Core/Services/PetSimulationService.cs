using DesktopPet.Core.Models;

namespace DesktopPet.Core.Services;

public sealed class PetSimulationService
{
    public const double SatietyDecayPerHour = 4.0;
    public const double BaseHappinessDecayPerHour = 3.0;
    public const double ExtraHappinessDecayPerHour = 3.0;
    public const double StarvationHealthDecayPerHour = 3.0;
    public const double SicknessHealthDecayPerHour = 4.0;
    public const double NaturalHealthRecoveryPerHour = 2.0;
    public const double StarvationSicknessMinutes = 360.0; // 6 hours at 0 satiety
    public const double PassiveExpPerMinute = 1.0; // +60 EXP/hour passive growth over time (CR-021)

    public static readonly TimeSpan MiddleAgeStartsAt = TimeSpan.FromHours(24);
    public static readonly TimeSpan SeniorAgeStartsAt = TimeSpan.FromHours(48);
    public static readonly TimeSpan LifespanAfterAdulthood = TimeSpan.FromHours(72);

    public void SimulateElapsed(PetEntity pet, DateTimeOffset nowUtc, bool agePet = true)
    {
        ArgumentNullException.ThrowIfNull(pet);

        if (!pet.IsAlive)
        {
            return;
        }

        var elapsed = nowUtc - pet.LastUpdatedAtUtc;
        if (elapsed <= TimeSpan.Zero)
        {
            // Clock rolled back or no elapsed time (EX-006): skip decay and normalize timestamp
            pet.LastUpdatedAtUtc = nowUtc;
            return;
        }

        if (pet.Stage == GrowthStage.Egg)
        {
            // Egg stage is immune to decay, sickness, and death (BR-002)
            pet.ZeroSatietyMinutes = 0.0;
            pet.IsSick = false;
            pet.LastUpdatedAtUtc = nowUtc;
            return;
        }

        var simTime = pet.LastUpdatedAtUtc;
        while (simTime < nowUtc)
        {
            bool advancesAge = agePet && PetCareService.UsesAdultSprites(pet.Stage);
            var stepTicks = Math.Min(TimeSpan.TicksPerMinute, (nowUtc - simTime).Ticks);
            if (advancesAge)
            {
                stepTicks = Math.Min(stepTicks, Math.Max(0, (LifespanAfterAdulthood - pet.TimeSinceAdulthood).Ticks));
            }

            var step = TimeSpan.FromTicks(stepTicks);
            var dtMinutes = step.TotalMinutes;
            var dtHours = step.TotalHours;
            simTime += step;

            var age = LifeStageProfile.For(pet.Stage);
            pet.Satiety = ClampStat(pet.Satiety - SatietyDecayPerHour * age.HungerRate * dtHours);

            // 2. Happiness decay (BR-003; halved when resting cozily inside Pet House or on Sleep Bed)
            var happinessDecayRate = (pet.IsInHouse || pet.IsOnSleepBed)
                ? BaseHappinessDecayPerHour * 0.5
                : BaseHappinessDecayPerHour;
            if (pet.Satiety < 20.0 || pet.IsSick)
            {
                happinessDecayRate += ExtraHappinessDecayPerHour;
            }
            pet.Happiness = ClampStat(pet.Happiness - happinessDecayRate * dtHours);

            // 3. Track continuous zero satiety & check sickness trigger (BR-004)
            if (pet.Satiety <= 0.0)
            {
                pet.ZeroSatietyMinutes += dtMinutes;
            }
            else
            {
                pet.ZeroSatietyMinutes = 0.0;
            }

            if (!pet.IsSick &&
                (pet.ZeroSatietyMinutes >= StarvationSicknessMinutes - 1e-9 ||
                 (pet.Satiety <= 10.0 && pet.Happiness <= 20.0)))
            {
                pet.IsSick = true;
            }

            // 4. Health decay or recovery (BR-005)
            double healthDelta = 0.0;
            if (pet.Satiety <= 0.0)
            {
                healthDelta -= StarvationHealthDecayPerHour * dtHours;
            }

            if (pet.IsSick)
            {
                healthDelta -= SicknessHealthDecayPerHour * dtHours;
            }

            if (!pet.IsSick && pet.IsInHouse && pet.Satiety >= 40.0)
            {
                healthDelta += NaturalHealthRecoveryPerHour * 2.0 * dtHours;
            }
            else if (!pet.IsSick && pet.IsOnSleepBed && pet.Satiety >= 40.0)
            {
                healthDelta += NaturalHealthRecoveryPerHour * 1.5 * dtHours;
            }
            else if (!pet.IsSick && pet.Satiety >= 60.0 && pet.Happiness >= 60.0)
            {
                healthDelta += NaturalHealthRecoveryPerHour * dtHours;
            }

            if (healthDelta > 0) healthDelta *= age.RecoveryRate;
            pet.Health = ClampStat(pet.Health + healthDelta);

            if (advancesAge)
            {
                pet.TimeSinceAdulthood += step;
                if (pet.TimeSinceAdulthood >= SeniorAgeStartsAt)
                    pet.Stage = GrowthStage.Senior;
                else if (pet.Stage == GrowthStage.Adult && pet.TimeSinceAdulthood >= MiddleAgeStartsAt)
                    pet.Stage = GrowthStage.MiddleAged;
            }

            bool reachedLifespan = advancesAge && pet.TimeSinceAdulthood >= LifespanAfterAdulthood;
            if (pet.Health <= 0.0 || reachedLifespan)
            {
                pet.DiedOfOldAge = reachedLifespan && pet.Health > 0.0;
                pet.Health = 0.0;
                pet.IsAlive = false;
                pet.IsInHouse = false;
                pet.IsOnSleepBed = false;
                pet.DiedAtUtc = simTime;
                pet.LastUpdatedAtUtc = nowUtc;
                return;
            }

            // 6. Passive EXP & automatic one-way growth over time when alive & healthy (CR-021)
            if (!pet.IsSick && pet.Satiety > 0.0)
            {
                pet.PassiveExpRemainder += PassiveExpPerMinute * dtMinutes;
                if (pet.PassiveExpRemainder >= 1.0)
                {
                    var wholeExp = (int)Math.Floor(pet.PassiveExpRemainder);
                    pet.PassiveExpRemainder -= wholeExp;
                    pet.Exp = Math.Max(0, pet.Exp + wholeExp);

                    PetCareService.ApplyEvolutionIfNeeded(pet, simTime);
                }
            }

        }

        pet.LastUpdatedAtUtc = nowUtc;
    }

    public void SimulateAll(AppState state, DateTimeOffset nowUtc, bool agePet = true)
    {
        ArgumentNullException.ThrowIfNull(state);

        foreach (var pet in state.Pets)
        {
            SimulateElapsed(pet, nowUtc, agePet);
        }
    }

    private static double ClampStat(double value) => Math.Clamp(value, 0.0, 100.0);
}
