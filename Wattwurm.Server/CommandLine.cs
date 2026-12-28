using System;
using System.Linq;
using Wattwurm.Server.Commands;

namespace Wattwurm.Server;

public record CommandLine(string? Command, string ConfigPath)
{
	private const string ConfigOption = "config";

	// Read by ASP.NET Core
	private static readonly string[] HostOptions = ["environment", "contentRoot", "applicationName"];

	public static CommandLine Parse(string[] arguments)
	{
		string? command    = null;
		string  configPath = "config.yml";
		for (int index = 0; index < arguments.Length; index++)
		{
			string argument = arguments[index];
			if (!argument.StartsWith("--", StringComparison.Ordinal))
			{
				if (command is not null || argument != CreateAdminCommand.Name)
				{
					throw new CommandLineException($"Unknown argument {argument}");
				}

				command = argument;

				continue;
			}

			string[] parts  = argument[2..].Split('=', 2);
			string   option = parts[0];
			if (option != ConfigOption && !HostOptions.Contains(option))
			{
				throw new CommandLineException($"Unknown option --{option}");
			}

			string? value = parts.Length == 2 ? parts[1] : arguments.ElementAtOrDefault(++index);
			if (string.IsNullOrEmpty(value))
			{
				throw new CommandLineException($"--{option} needs a value");
			}

			if (option == ConfigOption)
			{
				configPath = value;
			}
		}

		return new CommandLine(command, configPath);
	}
}
