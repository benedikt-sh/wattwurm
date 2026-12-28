using System;

namespace Wattwurm.Core.Persistence;

/// <summary>
///		A problem with the database. The message is shown to the user.
/// </summary>
public class DatabaseException(string message, Exception innerException)
	: Exception(message, innerException);
