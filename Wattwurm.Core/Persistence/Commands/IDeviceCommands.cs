using System.Threading.Tasks;

namespace Wattwurm.Core.Persistence.Commands;

/// <summary>
///		Provides write access to the stored devices.
/// </summary>
public interface IDeviceCommands
{
	/// <summary>
	///		Stores a device found by the discovery. An unknown MAC address becomes a new device. For a known one the
	///		address, model and password requirement are updated, its status stays the same.
	/// </summary>
	/// <param name="macAddress">12 hexadecimal digits in upper case without separators.</param>
	/// <param name="ipAddress">The current IP address, or <c>null</c> if the device has none.</param>
	/// <param name="model">The name of the model that is shown to the user.</param>
	/// <param name="needsPassword">Whether the device is protected with a password.</param>
	/// <returns>The number of affected rows.</returns>
	Task<int> SaveDiscoveredAsync(string macAddress, string? ipAddress, string model, bool needsPassword);

	/// <summary>
	///		Turns a new device into an added one.
	/// </summary>
	/// <returns>The number of affected rows, 0 if there is no new device with this MAC address.</returns>
	Task<int> AddAsync(string macAddress, string name, string icon, int? number, byte[]? encryptedPassword);

	/// <summary>
	///		Ignores a new device, so that it is not offered again.
	/// </summary>
	/// <returns>The number of affected rows, 0 if there is no new device with this MAC address.</returns>
	Task<int> IgnoreAsync(string macAddress);
}
