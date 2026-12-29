using System.Collections.Generic;
using System.Linq;

namespace Wattwurm.Web.Devices;

/// <summary>
///		The icons that can be chosen for a device.
/// </summary>
internal static class DeviceIcons
{
	/// <summary>
	///		The icon that is selected at first.
	/// </summary>
	public const string Default = "plug";

	/// <summary>
	///		All icons with their label, in the order in which they are shown.
	/// </summary>
	public static IReadOnlyList<(string Name, string Label)> All { get; } =
	[
		("server", "Server"),
		("server-nas", "NAS"),
		("hard-drive", "Storage"),
		("pc-case", "PC"),
		("monitor", "Monitor"),
		("laptop", "Laptop"),
		("circuit-board", "Raspberry Pi"),
		("router", "Router"),
		("ethernet-port", "Switch"),
		("access-point", "Access point"),
		("network", "Network"),
		("printer", "Printer"),
		("tv", "TV"),
		("speaker", "Speaker"),
		("gamepad-2", "Game console"),
		("desk", "Desk"),
		("lamp-desk", "Desk lamp"),
		("lightbulb", "Light"),
		("refrigerator", "Fridge"),
		("snowflake", "Freezer"),
		("washing-machine", "Washing machine"),
		("coffee", "Coffee machine"),
		("microwave", "Microwave"),
		("heater", "Heater"),
		("fan", "Fan"),
		("fish", "Aquarium"),
		("wrench", "Workshop"),
		("plug", "Plug")
	];

	/// <summary>
	///		Checks whether an icon can be chosen.
	/// </summary>
	public static bool Exists(string? name)
	{
		return All.Any(icon => icon.Name == name);
	}
}
