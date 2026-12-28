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

/// <summary>
///		Manages the sessions of signed-in users.
///		They are read from the database on every request, so deleting a row signs the user out with the next one.
/// </summary>
public class SessionService(
	ISessionQueries sessionQueries,
	ISessionCommands sessionCommands,
	AppConfig config)
{
	/// <summary>
	///		The length of a token in bytes.
	/// </summary>
	private const int TokenLength = 32;

	/// <summary>
	///		Extending at most once a day avoids a write on every request.
	/// </summary>
	private static readonly TimeSpan ExtensionInterval = TimeSpan.FromDays(1);

	/// <summary>
	///		How long a session lasts after its last use.
	/// </summary>
	public static TimeSpan Lifetime { get; } = TimeSpan.FromDays(30);

	/// <summary>
	///		Creates a session and ends the least recently used ones if the user has too many.
	/// </summary>
	/// <returns>The token for the cookie. The database only contains its hash.</returns>
	public async Task<string> CreateAsync(int userId)
	{
		string token = Base64Url.EncodeToString(RandomNumberGenerator.GetBytes(TokenLength));
		await sessionCommands.DeleteExpiredAsync();
		await sessionCommands.CreateAsync(ComputeHash(token), userId, DateTime.UtcNow + Lifetime);
		await sessionCommands.DeleteExcessAsync(userId, config.MaxSessionsPerUser);

		return token;
	}

	/// <summary>
	///		Finds the session for a token and extends it if necessary.
	/// </summary>
	/// <returns>The session, or <c>null</c> if it does not exist or has expired.</returns>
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

	/// <summary>
	///		Ends the session of a token.
	/// </summary>
	public async Task DeleteAsync(string token)
	{
		await sessionCommands.DeleteAsync(ComputeHash(token));
	}

	/// <summary>
	///		Computes the hash under which a session is stored.
	/// </summary>
	private static byte[] ComputeHash(string token)
	{
		return SHA256.HashData(Encoding.UTF8.GetBytes(token));
	}
}
