namespace MHWildsSaveUtils;

/// <summary>
/// The 14 weapon types, in the order the save data stores them, which is the historical Monster
/// Hunter order. Note that this is NOT the order the game displays them in, see
/// <see cref="WeaponTypeExtensions.DisplayOrder"/>.
/// </summary>
public enum WeaponType
{
    GreatSword = 0,
    SwordAndShield = 1,
    DualBlades = 2,
    LongSword = 3,
    Hammer = 4,
    HuntingHorn = 5,
    Lance = 6,
    Gunlance = 7,
    SwitchAxe = 8,
    ChargeBlade = 9,
    InsectGlaive = 10,
    Bow = 11,
    HeavyBowgun = 12,
    LightBowgun = 13,
}

public static class WeaponTypeExtensions
{
    /// <summary>
    /// Number of weapon types the game actually has.
    /// </summary>
    public const int Count = 14;

    /// <summary>
    /// The weapon types in the order the game's hunter profile displays them. The save data order
    /// differs: the profile shows the Long Sword second, whereas the save data keeps it fourth,
    /// and it shows the Light Bowgun before the Heavy Bowgun, whereas the save data stores the
    /// Heavy Bowgun first.
    /// </summary>
    public static readonly WeaponType[] DisplayOrder =
    [
        WeaponType.GreatSword,
        WeaponType.LongSword,
        WeaponType.SwordAndShield,
        WeaponType.DualBlades,
        WeaponType.Hammer,
        WeaponType.HuntingHorn,
        WeaponType.Lance,
        WeaponType.Gunlance,
        WeaponType.SwitchAxe,
        WeaponType.ChargeBlade,
        WeaponType.InsectGlaive,
        WeaponType.Bow,
        WeaponType.LightBowgun,
        WeaponType.HeavyBowgun,
    ];
}
