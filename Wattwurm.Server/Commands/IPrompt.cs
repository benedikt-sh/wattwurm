namespace Wattwurm.Server.Commands;

public interface IPrompt
{
	string AskText(string label);

	string AskSecret(string label);
}
