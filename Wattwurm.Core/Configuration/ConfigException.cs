using System;

namespace Wattwurm.Core.Configuration;

public class ConfigException(string message, Exception? innerException = null)
	: Exception(message, innerException);
