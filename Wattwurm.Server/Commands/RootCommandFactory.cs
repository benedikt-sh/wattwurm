using System;
using System.CommandLine;
using System.Threading.Tasks;
using Wattwurm.Core.Configuration;

namespace Wattwurm.Server.Commands;

/// <summary>
///		Defines the commands and options of the command line.
/// </summary>
public static class RootCommandFactory
{
	/// <summary>
	///		Options that are read by ASP.NET Core. They are accepted, but not shown in the help.
	/// </summary>
	private static readonly string[] HostOptions = ["--environment", "--contentRoot", "--applicationName"];

	/// <summary>
	///		Creates the root command, which starts the server if no other command is given.
	/// </summary>
	public static RootCommand Create(Func<AppConfig, Task> runServer)
	{
		Option<string> configOption = new("--config")
		{
			Description         = "Path of the config file",
			DefaultValueFactory = _ => "config.yml",
			Recursive           = true
		};

		Command createAdminCommand = new("create-admin", "Create an admin");
		createAdminCommand.SetAction((result, _) =>
			CommandRunner.RunAsync<CreateAdminCommand>(ReadConfig(result, configOption)));

		RootCommand rootCommand = new("Start the server")
		{
			configOption,
			createAdminCommand
		};
		foreach (string name in HostOptions)
		{
			rootCommand.Add(new Option<string>(name)
			{
				Hidden = true
			});
		}

		rootCommand.SetAction((result, _) => runServer(ReadConfig(result, configOption)));

		return rootCommand;
	}

	/// <summary>
	///		Reads the config file that was selected on the command line.
	/// </summary>
	private static AppConfig ReadConfig(ParseResult result, Option<string> configOption)
	{
		return ConfigFile.Read(result.GetRequiredValue(configOption));
	}
}
