using System;
using System.Linq;
using Game.Client.Rendering.Overlay;
using Game.Core.Combat;
using Xunit;

namespace Game.Client.Tests.Rendering.Overlay;

public class WeaponButtonStyleTests
{
    // Breaks if a button shows the other weapon's picture.
    [Theory]
    [InlineData(WeaponKind.Melee, UiIcon.Sword)]
    [InlineData(WeaponKind.Fireball, UiIcon.Fireball)]
    public void Each_weapon_shows_its_own_icon(WeaponKind weapon, UiIcon icon)
    {
        Assert.Equal(icon, WeaponButtonStyle.Of(weapon).Icon);
    }

    // Breaks if the instant cast is marked on a weapon it does not speed up, or not on the fireball.
    [Fact]
    public void Only_the_fireball_button_takes_the_instant_cast_mark()
    {
        var marked = Enum.GetValues<WeaponKind>().Where(weapon => WeaponButtonStyle.Of(weapon).TakesInstantCastMark);
        Assert.Equal([WeaponKind.Fireball], marked);
    }

    // Breaks if a new weapon is silently drawn as another one.
    [Fact]
    public void A_weapon_without_a_style_throws_and_names_it()
    {
        var weapon = (WeaponKind)Enum.GetValues<WeaponKind>().Length;
        var thrown = Assert.Throws<ArgumentOutOfRangeException>(() => WeaponButtonStyle.Of(weapon));
        Assert.Equal(nameof(weapon), thrown.ParamName);
        Assert.Equal(weapon, thrown.ActualValue);
    }
}
