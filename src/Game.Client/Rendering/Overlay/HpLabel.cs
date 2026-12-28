namespace Game.Client.Rendering.Overlay;

/// <summary>The text of an HP bar ("HP 7/10"), rebuilt only when the numbers change so an unchanged bar allocates nothing.</summary>
public sealed class HpLabel(string name)
{
    string _text = "";
    int _hp;
    int _maxHp;

    public string For(int hp, int maxHp)
    {
        if (_text.Length > 0 && hp == _hp && maxHp == _maxHp) return _text;
        _hp = hp;
        _maxHp = maxHp;
        _text = $"{name} {hp}/{maxHp}";
        return _text;
    }
}
