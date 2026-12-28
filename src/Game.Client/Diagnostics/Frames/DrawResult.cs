using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace Game.Client.Diagnostics.Frames;

/// <summary>
/// The averages per frame of a run's Draw measurements. <paramref name="Gen0"/> counts only the collections that happened during Draw; garbage
/// made there can be collected later, outside it.
/// </summary>
/// <param name="PartMs">Indexed by <see cref="DrawPart"/>.</param>
/// <param name="WorstBytes">The most allocated by one frame.</param>
public sealed record DrawResult(IReadOnlyList<double> PartMs, double DrawCalls, double Sprites, double Textures, double Targets, double Clears,
    double Bytes, long WorstBytes, int Gen0)
{
    /// <summary>key=value pairs for the summary line. No spaces inside a value (tools/phone-stress.sh splits on spaces).</summary>
    public string Keys()
    {
        var text = new StringBuilder();
        foreach (var part in Enum.GetValues<DrawPart>()) text.Append(CultureInfo.InvariantCulture, $"{KeyOf(part)}={PartMs[(int)part]:F3} ");
        text.Append(CultureInfo.InvariantCulture, $"drawCalls={DrawCalls:F1} sprites={Sprites:F1} textures={Textures:F1} targets={Targets:F1} clears={Clears:F1} ");
        text.Append(CultureInfo.InvariantCulture, $"allocAvg={Bytes:F0} allocMax={WorstBytes} gc0={Gen0}");
        return text.ToString();
    }

    static string KeyOf(DrawPart part) => part switch
    {
        DrawPart.ColourPass => "colourMs",
        DrawPart.NormalPass => "normalMs",
        DrawPart.HeightPass => "heightMs",
        DrawPart.LightPass => "lightMs",
        DrawPart.Glows => "glowsMs",
        DrawPart.Present => "presentMs",
        DrawPart.Hud => "hudMs",
        _ => throw new ArgumentOutOfRangeException(nameof(part), part, "this part of Draw has no summary key"),
    };
}
