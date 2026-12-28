using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Wattwurm.Core.Persistence.Queries;
using Wattwurm.Core.Persistence.ViewModels;

namespace Wattwurm.Core.Devices;

/// <summary>
///		Provides the stored device passwords.
/// </summary>
public class DevicePasswordService(IDeviceQueries deviceQueries, DevicePasswordCipher cipher)
{
	/// <summary>
	///		Reads and decrypts all stored passwords.
	/// </summary>
	/// <returns>The passwords by MAC address, <c>null</c> marks one that is stored but unreadable.</returns>
	public async Task<Dictionary<string, string?>> ReadAllAsync()
	{
		List<EncryptedPasswordViewModel> passwords = await deviceQueries.ReadEncryptedPasswordsAsync();

		return passwords.ToDictionary(
			password => password.MacAddress,
			password => cipher.Decrypt(password.MacAddress, password.EncryptedPassword));
	}
}
