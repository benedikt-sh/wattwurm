using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Wattwurm.Core.Persistence.Queries;
using Wattwurm.Core.Persistence.ViewModels;

namespace Wattwurm.Core.Devices;

public class DevicePasswordService(IDeviceQueries deviceQueries, DevicePasswordCipher cipher)
{
	// Returns the password by MAC address, null marks a password that is stored but unreadable.
	public async Task<Dictionary<string, string?>> ReadAllAsync()
	{
		List<EncryptedPasswordViewModel> passwords = await deviceQueries.ReadEncryptedPasswordsAsync();

		return passwords.ToDictionary(
			password => password.MacAddress,
			password => cipher.Decrypt(password.MacAddress, password.EncryptedPassword));
	}
}
