using System;
using Game.Client.Rendering.Scene;
using Game.Client.Rendering.Sprites;
using Game.Client.Tests.Support;
using Game.Core.Tests.Support;
using Xunit;

namespace Game.Client.Tests.Rendering.Sprites;

/// <summary>The chest's pictures, with the real sprite sheets loaded on the private Xvfb.</summary>
[Collection(HeadlessCollection.Name)]
public sealed class SheetSpritesTests
{
    public SheetSpritesTests(HeadlessDisplay display) => ArgumentNullException.ThrowIfNull(display);

    static void WithSprites(Action<SheetSprites, Sheets> test) =>
        SheetsLoader.With(sheets => test(new SheetSprites(sheets, new Anim(sheets, TestBalance.Shipped)), sheets));

    // Breaks if a lid is drawn with another lid's sheet.
    [Fact]
    public void EachLidHasItsOwnSheet()
    {
        WithSprites((sprites, sheets) =>
        {
            Assert.Same(sheets.ChestClosed, sprites.Chest(ChestLid.Shut).Sheet);
            Assert.Same(sheets.ChestLifted, sprites.Chest(ChestLid.Lifted).Sheet);
            Assert.Same(sheets.ChestOpen, sprites.Chest(ChestLid.Open).Sheet);
        });
    }

    // Breaks if a lid added later is drawn shut.
    [Fact]
    public void AnUnknownLidIsRejected()
    {
        const ChestLid unknown = (ChestLid)99;

        WithSprites((sprites, _) => Assert.Equal(unknown, Assert.Throws<ArgumentOutOfRangeException>(() => sprites.Chest(unknown)).ActualValue));
    }
}
