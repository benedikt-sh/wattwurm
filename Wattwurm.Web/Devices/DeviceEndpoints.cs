using System.Collections.Generic;
using System.Globalization;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;
using RazorSlices;
using Wattwurm.Core.Devices;
using Wattwurm.Core.Persistence.Commands;
using Wattwurm.Core.Persistence.Queries;
using Wattwurm.Core.Persistence.ViewModels;
using Wattwurm.Core.Users;

namespace Wattwurm.Web.Devices;

/// <summary>
///		The endpoints for the device list and for adding devices.
/// </summary>
internal static class DeviceEndpoints
{
	/// <summary>
	///		Maps the endpoints. Only admins can add and ignore devices.
	/// </summary>
	public static void MapDevices(this IEndpointRouteBuilder endpoints)
	{
		endpoints.MapGet("/", ShowDevicesAsync);

		RouteGroupBuilder newDevices = endpoints.MapGroup("/devices/new/{macAddress}");
		newDevices.RequireAuthorization(policy => policy.RequireRole(nameof(UserRole.Admin)));
		newDevices.MapGet("/", ShowAddDialogAsync);
		newDevices.MapPost("/add", AddAsync);
		newDevices.MapPost("/ignore", IgnoreAsync);
	}

	/// <summary>
	///		Shows the device list. New devices are only offered to admins.
	/// </summary>
	private static async Task<IResult> ShowDevicesAsync(HttpContext context, IDeviceQueries devices)
	{
		bool                     isAdmin    = context.User.IsInRole(nameof(UserRole.Admin));
		List<NewDeviceViewModel> newDevices = isAdmin ? await devices.ReadNewAsync() : [];

		return Results.RazorSlice<Slices.Devices, DevicesModel>(
			new DevicesModel(newDevices, await devices.ReadAddedAsync()));
	}

	/// <summary>
	///		Shows the dialog for adding a device.
	/// </summary>
	private static async Task<IResult> ShowAddDialogAsync(
		string macAddress,
		HttpContext context,
		IDeviceQueries devices)
	{
		NewDeviceViewModel? device = await devices.FindNewAsync(macAddress);

		return device is null
			? RefreshPage(context)
			: Results.RazorSlice<Slices.AddDevice, NewDeviceViewModel>(device);
	}

	/// <summary>
	///		Adds a device, or shows in the dialog why it cannot be added.
	/// </summary>
	private static async Task<IResult> AddAsync(
		string macAddress,
		[FromForm] string? name,
		[FromForm] string? icon,
		[FromForm] string? number,
		[FromForm] string? password,
		HttpContext context,
		DeviceService devices)
	{
		int? parsedNumber = null;
		if (!string.IsNullOrWhiteSpace(number))
		{
			if (!int.TryParse(number, NumberStyles.None, CultureInfo.InvariantCulture, out int value))
			{
				return ShowError(AddDeviceResult.InvalidDetails);
			}

			parsedNumber = value;
		}

		DeviceDetails   details = new(name ?? "", DeviceIcons.Exists(icon) ? icon! : DeviceIcons.Default, parsedNumber);
		AddDeviceResult result  = await devices.AddAsync(macAddress, details, password, context.RequestAborted);

		return result is AddDeviceResult.Added or AddDeviceResult.NotNew ? RefreshPage(context) : ShowError(result);
	}

	/// <summary>
	///		Ignores a device, so that it is not offered again.
	/// </summary>
	private static async Task<IResult> IgnoreAsync(string macAddress, HttpContext context, IDeviceCommands devices)
	{
		await devices.IgnoreAsync(macAddress);

		return RefreshPage(context);
	}

	/// <summary>
	///		Creates the message for the dialog.
	/// </summary>
	private static IResult ShowError(AddDeviceResult result)
	{
		string message = result switch
		{
			AddDeviceResult.PasswordMissing => "The device has a password by now. Open this dialog again to enter it.",
			AddDeviceResult.PasswordRejected => "The device rejects this password.",
			AddDeviceResult.Unreachable => "The device does not answer.",
			_ => $"Enter a name, and a number up to {DeviceDetails.MaxNumber} if you need one."
		};

		return Results.RazorSlice<Slices.ErrorMessage, string>(message, StatusCodes.Status422UnprocessableEntity);
	}

	/// <summary>
	///		Tells htmx to load the whole page again.
	/// </summary>
	private static IResult RefreshPage(HttpContext context)
	{
		context.Response.Headers["HX-Refresh"] = "true";

		return Results.Ok();
	}
}
