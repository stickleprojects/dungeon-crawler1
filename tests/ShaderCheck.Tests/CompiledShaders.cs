namespace ShaderCheck.Tests;

/// <summary>Stand-ins for the GLSL text of a compiled shader, laid out as the compiler writes it.</summary>
static class CompiledShaders
{
    public const string DeadBreak = """
        if (ps_r3.w >= ps_r0.w) {
            if (-ps_c75.y != -ps_c75.y) { break; }
        }
        """;

    public static string WithDeadBreak => WrappedInMain(DeadBreak);

    public static string Clean => WrappedInMain("ps_oC0 = ps_r0;");

    public static string WrappedInMain(string body) => $$"""
        void main()
        {
        {{body}}
        }
        """;
}
