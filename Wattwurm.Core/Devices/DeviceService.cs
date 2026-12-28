using System.Threading;
using System.Threading.Tasks;
using Wattwurm.Core.Persistence.Commands;
using Wattwurm.Core.Persistence.Queries;
using Wattwurm.Core.Persistence.ViewModels;

namespace Wattwurm.Core.Devices;

/// <summary>
///		Manages the devices.
/// </summary>
public class DeviceService(
	IDeviceQueries deviceQueries,
	IDeviceCommands deviceCommands,
	DevicePasswordChecker passwordChecker,
	DevicePasswordCipher passwordCipher)
{
	/// <summary>
	///		Adds a new device. The password is only stored after the device has accepted it. Cancelling stores nothing.
	/// </summary>
	public async Task<AddDeviceResult> AddAsync(
		string macAddress,
		DeviceDetails details,
		string? password,
		CancellationToken cancellationToken = default)
	{
		if (!details.IsValid)
		{
			return AddDeviceResult.InvalidDetails;
		}

		NewDeviceViewModel? device = await deviceQueries.FindNewAsync(macAddress);
		if (device is null)
		{
			return AddDeviceResult.NotNew;
		}

		PasswordCheck check = device.IpAddress is null
			? PasswordCheck.Unreachable
			: await passwordChecker.CheckAsync(device.IpAddress, macAddress, password, cancellationToken);
		cancellationToken.ThrowIfCancellationRequested();

		switch (check)
		{
			case PasswordCheck.Unreachable:
				return AddDeviceResult.Unreachable;
			case PasswordCheck.Missing:
				// The password can be newer than the last discovery.
				await deviceCommands.SaveDiscoveredAsync(
					macAddress,
					device.IpAddress,
					device.Model,
					needsPassword: true);

				return AddDeviceResult.PasswordMissing;
			case PasswordCheck.Rejected:
				return AddDeviceResult.PasswordRejected;
		}

		byte[]? encryptedPassword = check == PasswordCheck.Accepted
			? passwordCipher.Encrypt(macAddress, password!)
			: null;
		int addedDevices = await deviceCommands.AddAsync(
			macAddress,
			details.Name.Trim(),
			details.Icon,
			details.Number,
			encryptedPassword);

		return addedDevices == 1 ? AddDeviceResult.Added : AddDeviceResult.NotNew;
	}
}
