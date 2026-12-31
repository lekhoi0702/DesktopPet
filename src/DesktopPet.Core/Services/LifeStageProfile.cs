using DesktopPet.Core.Models;

namespace DesktopPet.Core.Services;

public readonly record struct LifeStageProfile(
    string Disposition, double Pace, double StepLength, double Bounce,
    double RestBias, double HungerRate, double RecoveryRate)
{
    public static LifeStageProfile For(GrowthStage stage) => stage switch
    {
        GrowthStage.Newborn => new("Bám bạn, thích ngủ", .42, .48, .16, .32, 1.18, 1.2),
        GrowthStage.Baby => new("Hay bắt chước", 1, .8, .85, 0, 1, 1),
        GrowthStage.Juvenile => new("Tò mò, thích khám phá", 1.08, .92, 1.15, -.06, 1.08, 1.15),
        GrowthStage.Teen => new("Hiếu động, thích thi đua", 1.18, 1.08, 1.3, -.09, 1.12, 1.1),
        GrowthStage.MiddleAged => new("Điềm đạm, thích ở bên bạn", .82, .85, .65, .07, .95, .9),
        GrowthStage.Senior => new("Thích yên tĩnh, hay nghỉ", .55, .58, .28, .21, .9, .65),
        _ => new("Tự lập", 1, 1, 1, 0, 1, 1)
    };
}
