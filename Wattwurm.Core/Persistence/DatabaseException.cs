using System;

namespace Wattwurm.Core.Persistence;

public class DatabaseException(string message, Exception innerException)
	: Exception(message, innerException);
