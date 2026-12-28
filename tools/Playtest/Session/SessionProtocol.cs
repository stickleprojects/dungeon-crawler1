using System.IO;
using System.Text.Json;
using Game.Client;

namespace Playtest.Session;

/// <summary>
/// The play session in lines of JSON: a picture line out, one input line in, until a quit, the end of input, a failed gate or a cleared level.
/// A reply carries the picture's path and size and the tick, never anything of the game's state. A bad line ends the run with an error line.
/// </summary>
public static class SessionProtocol
{
    /// <returns>Null when the player ended the run or won, the failed gate's name when a gate did.</returns>
    public static string? Run(PlaySession session, TextReader input, TextWriter output)
    {
        try
        {
            var reply = session.Start();
            while (true)
            {
                if (reply.Failure != null)
                {
                    Write(output, new { type = "stopped", gate = reply.Failure.Gate, reason = reply.Failure.Reason, picture = reply.PicturePath });
                    return reply.Failure.Gate;
                }
                if (reply.LevelCleared)
                {
                    Write(output, new { type = "cleared", turn = reply.Turn, tick = reply.Tick, picture = reply.PicturePath });
                    return null;
                }
                Write(output, new { type = "picture", turn = reply.Turn, tick = reply.Tick, picture = reply.PicturePath, width = reply.Picture.Width, height = reply.Picture.Height });
                string? line = input.ReadLine();
                if (line == null) return null;
                var next = PlayerInputParser.Parse(line, reply.Picture.Width, reply.Picture.Height);
                if (next is PlayerInput.Quit) return null;
                reply = session.Play(next);
            }
        }
        catch (InputFormatException error)
        {
            Write(output, new { type = "error", property = error.Property, reason = error.Reason });
            throw;
        }
        finally
        {
            session.End();
        }
    }

    internal static void Write(TextWriter output, object reply)
    {
        output.WriteLine(JsonSerializer.Serialize(reply));
        output.Flush();
    }
}
