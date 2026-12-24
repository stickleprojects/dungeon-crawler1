namespace Game.Client.Tuning;

/// <summary>One live-tunable value. Defaults are the tuned look (see Tune._tuned); --tune-factory starts from the neutral values.</summary>
public sealed class TuneParam
{
    /// <summary>How a value is written (the tune log line, the overlay row): up to three decimals, invariant culture.</summary>
    public const string ValueFormat = "0.###";

    public string Name { get; }
    public float Step { get; }
    public float Min { get; }
    public float Max { get; }
    /// <summary>The value the reset keys go back to.</summary>
    public float Default { get; internal set; }
    /// <summary>The live value; the tune overlay and the start settings write it, the renderer reads it.</summary>
    public float Value { get; set; }

    public TuneParam(string name, float defaultValue, float step, float min, float max)
    {
        Name = name;
        Default = defaultValue;
        Value = defaultValue;
        Step = step;
        Min = min;
        Max = max;
    }
}
