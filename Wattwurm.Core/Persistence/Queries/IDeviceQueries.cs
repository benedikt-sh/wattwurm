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
}
