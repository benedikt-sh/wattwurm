using System.Threading.Tasks;

namespace Wattwurm.Server.Commands;

/// <summary>
///		A command that can be run instead of starting the server.
/// </summary>
public interface ICliCommand
{
	/// <summary>
	///		Runs the command.
	/// </summary>
	/// <returns>The exit code of the app.</returns>
	Task<int> RunAsync();
}
