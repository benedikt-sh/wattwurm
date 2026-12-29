using System.Collections.Generic;
using System.Threading.Tasks;
using Wattwurm.Core.Persistence.ViewModels;

namespace Wattwurm.Core.Persistence.Queries;

/// <summary>
///		Provides read access to the stored devices.
/// </summary>
public interface IDeviceQueries
{
	/// <summary>
	///		Reads the encrypted passwords of all devices that have one.
	/// </summary>
	Task<List<EncryptedPasswordViewModel>> ReadEncryptedPasswordsAsync();

	/// <summary>
	///		Reads all devices that were neither added nor ignored yet, the oldest first. Devices without an IP address
	///		are left out, because they cannot be added yet.
	/// </summary>
	Task<List<NewDeviceViewModel>> ReadNewAsync();

	/// <summary>
	///		Reads one of the new devices.
	/// </summary>
	/// <returns>The matching <see cref="NewDeviceViewModel"/>, or <c>null</c> if there is none.</returns>
	Task<NewDeviceViewModel?> FindNewAsync(string macAddress);

	/// <summary>
	///		Reads all added devices, sorted by name and number.
	/// </summary>
	Task<List<DeviceViewModel>> ReadAddedAsync();
}
