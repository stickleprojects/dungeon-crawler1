using Game.Client.Menu;

namespace Game.Client.Tests.Support;

/// <summary>Answers a <see cref="StartMenu"/> as a player would.</summary>
static class StartMenuClicks
{
    public static void ClickButton(this StartMenu menu, StartScreenButton button)
    {
        menu.Press(button);
        menu.Release(button);
    }

    /// <summary>A new game in the first slot, which must be empty, or with no slots offered; the highlighted difficulty and level.</summary>
    public static void PickNewGameInFirstSlot(this StartMenu menu)
    {
        if (menu.ButtonRows[0][0] is SaveSlotButton first)
        {
            menu.ClickButton(first);
            menu.ClickButton(new NewGameButton());
        }
        menu.Confirm();
        if (menu.Chosen == null) menu.Confirm();
    }
}
