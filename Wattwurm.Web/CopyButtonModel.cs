namespace Wattwurm.Web;

/// <summary>
///		The values for a button that copies a text.
/// </summary>
/// <param name="Label">What is copied, shown in the tooltip.</param>
/// <param name="Value">The text to copy.</param>
public record CopyButtonModel(string Label, string Value);
