using System.Collections.Generic;
using Wattwurm.Core.Persistence.ViewModels;

namespace Wattwurm.Web;

public record DevicesModel(List<NewDeviceViewModel> NewDevices, List<DeviceViewModel> Devices);
