// The balance check (docs/plan-level1.md, section 4). Start it through run.sh, which names level 1's data files.
using System;
using System.IO.Abstractions;
using BalanceCheck;
using Game.Client;
using Game.Client.Diagnostics;
using Game.Client.Maps;
using Game.Core.Balancing;
using Game.Core.Maps;

var fileSystem = new FileSystem();
var levels = new FolderLevelFiles(fileSystem, fileSystem.Path.Combine(AppContext.BaseDirectory, FolderLevelFiles.FolderName));
try
{
    return new BalanceCheckCommand(fileSystem, levels, BuildStamp.Of(typeof(BalanceCheckCommand).Assembly)).Run(args);
}
catch (Exception error) when (error is InputFormatException or MapFormatException or BalanceFormatException)
{
    Console.Error.WriteLine($"balance check: {error.Message}");
    return 1;
}
