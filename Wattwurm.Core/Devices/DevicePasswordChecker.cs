using System;
using System.Net;
using System.Net.Http;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using ShellyRpc;
using ShellyRpc.Components;
using ShellyRpc.Components.Shelly;

namespace Wattwurm.Core.Devices;

/// <summary>
///		Checks passwords against the devices.
/// </summary>
public class DevicePasswordChecker
{
	/// <summary>
	///		Higher than the default of one second, because the user waits for exactly this answer.
	/// </summary>
	private static readonly TimeSpan RequestTimeout = TimeSpan.FromSeconds(5);

	/// <summary>
	///		Asks the device whether it needs a password and accepts the given one.
	/// </summary>
	public async Task<PasswordCheck> CheckAsync(
		string ipAddress,
		string macAddress,
		string? password,
		CancellationToken cancellationToken)
	{
		// A factory shares its credentials between all clients. With its own one, a wrong password stays in here.
		using ShellyClientFactory factory = new();
		IShellyDevice device = factory.Create(new ShellyDeviceConfiguration
		{
			BaseUrl        = $"http://{ipAddress}",
			Password       = string.IsNullOrEmpty(password) ? null : password,
			RequestTimeout = RequestTimeout
		});

		try
		{
			DeviceInfo info = await device.Shelly.GetDeviceInfoAsync(cancellationToken: cancellationToken);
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
			await device.Sys.GetSysStatusAsync(cancellationToken);

			return PasswordCheck.Accepted;
		}
		catch (HttpRequestException exception) when (exception.StatusCode == HttpStatusCode.Unauthorized)
		{
			return PasswordCheck.Rejected;
		}
		catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
		{
			return PasswordCheck.Unreachable;
		}
		// The last two mean that something else than a Shelly device answers.
		catch (Exception exception) when (exception
			is HttpRequestException
			or JsonException
			or DeserializationException)
		{
			return PasswordCheck.Unreachable;
		}
	}
}
