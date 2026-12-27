using System;

namespace Wattwurm.Server;

public class CommandLineException(string message)
	: Exception($"{message}. Usage: wattwurm [create-admin] [--config <path>]");
