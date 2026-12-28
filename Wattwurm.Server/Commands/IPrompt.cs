namespace Wattwurm.Server.Commands;

/// <summary>
///		Asks the user for input.
/// </summary>
public interface IPrompt
{
	/// <summary>
	///		Asks for a text that is shown while typing.
	/// </summary>
	string AskText(string label);

	/// <summary>
	///		Asks for a text that is not shown while typing.
	/// </summary>
	string AskSecret(string label);
}
