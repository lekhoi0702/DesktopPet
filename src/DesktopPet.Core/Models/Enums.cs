namespace DesktopPet.Core.Models;

public enum PetSpecies
{
    Cat = 0,
    Dog = 1,
    Slime = 2,
    Bird = 3,
    Bunny = 4,
    Fox = 5,
    Dragon = 6,
    Panda = 7,
    Capybara = 8,
    Penguin = 9,
    Otter = 10,
    RedPanda = 11,
    Frog = 12,
    Axolotl = 13,
    Owl = 14,
    Pepe = 15,
    Hazen = 16
}

public enum GrowthStage
{
    Egg = 0,
    Baby = 1,
    Teen = 2,
    Adult = 3,
    Newborn = 4,
    Juvenile = 5,
    MiddleAged = 6,
    Senior = 7
}

public enum FoodType
{
    Kibble = 0,
    RiceBall = 1,
    FishTreat = 2,
    SweetCake = 3
}

public enum PetAnimationState
{
    Idle = 0,
    Walk = 1,
    Eat = 2,
    Happy = 3,
    Dragged = 4,
    Sick = 5,
    Sleep = 6,
    Dead = 7,
    Hurt = 8
}

public enum WindowLayerMode
{
    AlwaysOnTop = 0,
    DesktopBottom = 1
}

public enum PetFacingAngle
{
    Front = 0,
    ThreeQuarterFront = 1,
    Side = 2,
    Back = 3
}

public enum SeasonThemeMode
{
    Auto = 0,
    Spring = 1,
    Summer = 2,
    Autumn = 3,
    Winter = 4,
    Off = 5
}
