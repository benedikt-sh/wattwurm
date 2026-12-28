using System;
using System.CommandLine;
using System.Threading.Tasks;
using Wattwurm.Core.Configuration;

namespace Wattwurm.Server.Commands;

public static class RootCommandFactory
{
	// Read by ASP.NET Core
	private static readonly string[] HostOptions = ["--environment", "--contentRoot", "--applicationName"];

	public static RootCommand Create(Func<AppConfig, Task> runServer, Func<AppConfig, Task<int>> createAdmin)
	{
		Option<string> configOption = new("--config")
		{
			Description         = "Path of the config file",
			DefaultValueFactory = _ => "config.yml",
			Recursive           = true
		};

		Command createAdminCommand = new("create-admin", "Create an admin");
		createAdminCommand.SetAction((result, _) => createAdmin(ReadConfig(result, configOption)));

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

	private static AppConfig ReadConfig(ParseResult result, Option<string> configOption)
	{
		return ConfigFile.Read(result.GetRequiredValue(configOption));
	}
}
