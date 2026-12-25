using System;
using System.IO.Abstractions;
using ShaderCheck;

return new ShaderCheckRun(new FileSystem(), Console.Out).Run(args);
