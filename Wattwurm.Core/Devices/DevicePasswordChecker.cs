using System;
using System.Net;
using System.Net.Http;
using System.Threading.Tasks;
using ShellyRpc;
using ShellyRpc.Components;
using ShellyRpc.Components.Shelly;

namespace Wattwurm.Core.Devices;

public class DevicePasswordChecker
{
	// Higher than the default of one second, because the user waits for exactly this answer.
	private static readonly TimeSpan RequestTimeout = TimeSpan.FromSeconds(5);

	public async Task<PasswordCheck> CheckAsync(string ipAddress, string macAddress, string? password)
	{
		// A factory shares its credentials between all clients. With its own one, a wrong password stays in here.
		using ShellyClientFactory factory = new();
		IShellyDevice device = factory.Create(new ShellyDeviceConfiguration
		{
			BaseUrl = $"http://{ipAddress}",
			Password = string.IsNullOrEmpty(password) ? null : password,
			RequestTimeout = RequestTimeout
		});

		try
		{
			DeviceInfo info = await device.Shelly.GetDeviceInfoAsync();
			if (!string.Equals(info.Mac, macAddress, StringComparison.OrdinalIgnoreCase))
			{
				// The address belongs to another device by now.
				return PasswordCheck.Unreachable;
			}

			if (!info.AuthEnabled)
			{
				return PasswordCheck.NotNeeded;
			}

			if (string.IsNullOrEmpty(password))
			{
				return PasswordCheck.Missing;
			}

			// Unlike the device info, this needs the password.
			await device.Sys.GetSysStatusAsync();

			return PasswordCheck.Accepted;
		}
		catch (HttpRequestException exception) when (exception.StatusCode == HttpStatusCode.Unauthorized)
		{
			return PasswordCheck.Rejected;
		}
		catch (Exception exception) when (exception
			is HttpRequestException
			or OperationCanceledException
			or DeserializationException)
		{
			return PasswordCheck.Unreachable;
		}
	}
}
