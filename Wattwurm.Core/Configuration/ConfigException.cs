using System;

namespace Wattwurm.Core.Configuration;

/// <summary>
///		A problem with the configuration. The message is shown to the user.
/// </summary>
public class ConfigException(string message, Exception? innerException = null)
	: Exception(message, innerException);
