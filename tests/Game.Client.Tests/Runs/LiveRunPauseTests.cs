using System;
using Game.Client.Commands;
using Game.Client.Runs;
using Game.Client.Tests.Support;
using Microsoft.Xna.Framework;
using Xunit;

namespace Game.Client.Tests.Runs;

[Collection(HeadlessCollection.Name)]
public class LiveRunPauseTests
{
    /// <summary>A second of game time: many ticks.</summary>
    static readonly GameTime _oneSecond = new(TimeSpan.Zero, TimeSpan.FromSeconds(1));

    sealed class Pausable : CommandSource
    {
        public bool IsOpen;
        /// <summary>The frame's pointer opens the screen, as a tap on the button does.</summary>
        public bool OpensOnPoll;

        public override bool Paused => IsOpen;

        public override void PollPointer() => IsOpen |= OpensOnPoll;

        public override void Submit() { }
    }

    static int StepsIn(Pausable commands, bool isActive = true)
    {
        int steps = 0;
        var run = new LiveRun(logActive: false);
        // LiveRun works on these three parts only.
        run.Start(new RunParts(null!, null!, null!, null!, null!, new StepCadence(TimeProvider.System), null!, null!, null!, null!, 0,
            commands, () => steps++, null!, () => { }, null!, null!, null!));
        run.Update(_oneSecond, isActive);
        return steps;
    }

    [Fact]
    public void The_world_steps_while_no_screen_is_open() => Assert.True(StepsIn(new Pausable()) > 0);

    [Fact]
    public void The_world_stands_still_while_the_screen_is_open() => Assert.Equal(0, StepsIn(new Pausable { IsOpen = true }));

    [Fact]
    public void The_world_stands_still_in_the_frame_that_opens_the_screen() => Assert.Equal(0, StepsIn(new Pausable { OpensOnPoll = true }));
}
