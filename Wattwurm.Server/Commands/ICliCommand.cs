using System.Threading.Tasks;

namespace Wattwurm.Server.Commands;

public interface ICliCommand
{
	// Returns the exit code
	Task<int> RunAsync();
}
