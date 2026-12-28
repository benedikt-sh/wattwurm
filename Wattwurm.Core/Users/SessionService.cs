using System;
using System.Buffers.Text;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using Wattwurm.Core.Configuration;
using Wattwurm.Core.Persistence.Commands;
using Wattwurm.Core.Persistence.Queries;
using Wattwurm.Core.Persistence.ViewModels;

namespace Wattwurm.Core.Users;

// Sessions are read from the database on every request, so deleting a row signs the user out with the next one.
public class SessionService(
	ISessionQueries sessionQueries,
	ISessionCommands sessionCommands,
	AppConfig config)
{
	private const int TokenLength = 32;

	// Extending at most once a day avoids a write on every request.
	private static readonly TimeSpan ExtensionInterval = TimeSpan.FromDays(1);

	public static TimeSpan Lifetime { get; } = TimeSpan.FromDays(30);

	// Returns the token for the cookie. The database only contains its hash.
	public async Task<string> CreateAsync(int userId)
	{
		string token = Base64Url.EncodeToString(RandomNumberGenerator.GetBytes(TokenLength));
		await sessionCommands.DeleteExpiredAsync();
		await sessionCommands.CreateAsync(ComputeHash(token), userId, DateTime.UtcNow + Lifetime);
		await sessionCommands.DeleteExcessAsync(userId, config.MaxSessionsPerUser);

		return token;
	}

	public async Task<Session?> FindAsync(string token)
	{
		byte[]            tokenHash = ComputeHash(token);
		SessionViewModel? session   = await sessionQueries.FindAsync(tokenHash);
		if (session is null)
		{
			return null;
		}

		DateTime expiresAt      = DateTime.UtcNow + Lifetime;
		bool     needsExtension = session.ExpiresAt < expiresAt - ExtensionInterval;
		if (needsExtension)
		{
			await sessionCommands.ExtendAsync(tokenHash, expiresAt);
		}

		return new Session(session.UserName, session.UserRole, needsExtension);
	}

	public async Task DeleteAsync(string token)
	{
		await sessionCommands.DeleteAsync(ComputeHash(token));
	}

	private static byte[] ComputeHash(string token)
	{
		return SHA256.HashData(Encoding.UTF8.GetBytes(token));
	}
}
