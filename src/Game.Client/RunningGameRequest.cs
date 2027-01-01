using System;
using System.IO.Abstractions;
using Game.Core.Balancing;
using Game.Core.Heroes;
using Game.Client.Audio;
using Game.Client.Cameras;
using Game.Client.Diagnostics;
using Game.Client.Launch;
using Game.Client.Maps;
using Game.Client.Rendering;
using Game.Client.Runs;
using Game.Client.Diagnostics.Stress;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;

namespace Game.Client;

/// <summary>What <see cref="RunningGameBuilder"/> builds a run from: what the shell has made and loaded before there is content.</summary>
/// <param name="Smooth">Live play and the jitter trace: interpolated entity positions, a following camera and the torch flicker applied after the brightness quantisation.</param>
/// <param name="StartingHero">The state the hero of every world of the run starts with; null for the weapons the map gives. A stress run ignores it.</param>
/// <param name="Balance">The numbers every world of the run is played with.</param>
/// <param name="Seed">The seed of every world of the run.</param>
/// <param name="Stress">The stress run, else null.</param>
/// <param name="Options">The launch options; each class made from them is given only its own part.</param>
/// <param name="SafeArea">Read by the HUD, the overlays and the pointer at each use.</param>
/// <param name="Finish">Ends the run.</param>
/// <param name="StageDone">Told as the sprites and then the shaders have loaded.</param>
/// <param name="Devices">The speakers and saved choices of the person playing; null when nobody does (<see cref="RunChoice.PersonPlays"/>).</param>
/// <param name="OnLevelWon">Told the hero's state at the moment the level is won; null where nothing is saved.</param>
/// <param name="RequestLevelReload">Asks for this level to be loaded again, as death and R do; null = the world is restarted in place, as automatic runs do.</param>
/// <param name="RequestLeaveWonLevel">Asks for what follows the won level, as the tap on its win screen does; null = that tap starts the level over.</param>
/// <param name="WinTapDestination">Where <paramref name="RequestLeaveWonLevel"/> leads, which the win screen says.</param>
internal sealed record RunningGameRequest(
    GraphicsDevice GraphicsDevice, ContentManager Content, DisplaySettings DisplaySettings, Camera Camera, bool Smooth, RunMode Mode,
    Level Level, HeroState? StartingHero, Balance Balance, ulong Seed, StressRun? Stress, GameOptions Options, SafeArea SafeArea, IFileSystem FileSystem,
    Action Finish, Action<LoadStage> StageDone, PlayerDevices? Devices, Action<HeroState>? OnLevelWon = null,
    Action? RequestLevelReload = null, Action? RequestLeaveWonLevel = null,
    WinScreenTapDestination WinTapDestination = WinScreenTapDestination.ReplayLevel);
