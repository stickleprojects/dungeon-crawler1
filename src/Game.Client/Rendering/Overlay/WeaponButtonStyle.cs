using System;
using Game.Core.Combat;
using Microsoft.Xna.Framework;

namespace Game.Client.Rendering.Overlay;

/// <summary>How a weapon's HUD button looks: its icon, the icon's two colours and whether the instant cast is marked on it.</summary>
public readonly record struct WeaponButtonStyle(UiIcon Icon, Color MainColour, Color SecondColour, bool TakesInstantCastMark)
{
    // RGB 0..255; changing a colour changes the screenshots.
    static readonly Color _swordMainColour = new(215, 225, 240);
    static readonly Color _swordSecondColour = new(160, 100, 50);
    static readonly Color _fireballMainColour = new(255, 140, 30);
    static readonly Color _fireballSecondColour = new(255, 235, 150);

    public static WeaponButtonStyle Of(WeaponKind weapon) => weapon switch
    {
        WeaponKind.Melee => new(UiIcon.Sword, _swordMainColour, _swordSecondColour, TakesInstantCastMark: false),
        WeaponKind.Fireball => new(UiIcon.Fireball, _fireballMainColour, _fireballSecondColour, TakesInstantCastMark: true),
        _ => throw new ArgumentOutOfRangeException(nameof(weapon), weapon, "this weapon has no button style"),
    };
}
