using System.Collections.Generic;
using System.Linq;

namespace Wattwurm.Web.Devices;

internal static class DeviceIcons
{
	public const string Default = "plug";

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

	public static bool Exists(string? name)
	{
		return All.Any(icon => icon.Name == name);
	}
}
