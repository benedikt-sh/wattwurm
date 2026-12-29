using System.Collections.Generic;
using Wattwurm.Core.Persistence.ViewModels;

namespace Wattwurm.Web;

/// <summary>
///		The values for the device list.
/// </summary>
/// <param name="NewDevices">The devices to offer, empty if the user cannot add any.</param>
/// <param name="Devices">The added devices.</param>
public record DevicesModel(List<NewDeviceViewModel> NewDevices, List<DeviceViewModel> Devices);
