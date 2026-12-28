using System.Diagnostics.CodeAnalysis;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using Wattwurm.Core;
using Wattwurm.Core.Configuration;
using Wattwurm.Core.Persistence.Migrations;

namespace Wattwurm.Server.Commands;

public static class CommandRunner
{
	// The attribute keeps the constructor of the command when the binary is trimmed.
	public static async Task<int> RunAsync<
		[DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors)] TCommand>(AppConfig config)
		where TCommand : class, ICliCommand
	{
		ServiceCollection services = new();
		services.AddCore(config);
		services.AddSingleton<IPrompt, ConsolePrompt>();
		services.AddScoped<TCommand>();

		await using ServiceProvider provider = services.BuildServiceProvider();
		await provider.GetRequiredService<Migrator>().RunAsync();
		await using AsyncServiceScope scope = provider.CreateAsyncScope();

		return await scope.ServiceProvider.GetRequiredService<TCommand>().RunAsync();
	}
}
