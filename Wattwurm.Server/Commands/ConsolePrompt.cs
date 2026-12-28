using System;
using System.Text;

namespace Wattwurm.Server.Commands;

/// <inheritdoc />
public class ConsolePrompt
	: IPrompt
{
	/// <inheritdoc />
	public string AskText(string label)
	{
		Console.Write($"{label}: ");

		return Console.ReadLine() ?? "";
	}

	/// <inheritdoc />
	public string AskSecret(string label)
	{
		// Without a terminal there is no echo to hide, and Console.ReadKey does not work.
		if (Console.IsInputRedirected)
		{
			return AskText(label);
		}

		Console.Write($"{label}: ");
		string secret = ReadHiddenLine();
		Console.WriteLine();

		return secret;
	}

	/// <summary>
	///		Reads a line without showing it. Backspace removes the last character.
	/// </summary>
	private static string ReadHiddenLine()
	{
		StringBuilder line = new();
		while (true)
		{
			ConsoleKeyInfo key = Console.ReadKey(intercept: true);
			if (key.Key == ConsoleKey.Enter)
			{
				return line.ToString();
			}

			if (key.Key == ConsoleKey.Backspace && line.Length > 0)
			{
				line.Length--;
			}
			else if (!char.IsControl(key.KeyChar))
			{
				line.Append(key.KeyChar);
			}
		}
	}
}
