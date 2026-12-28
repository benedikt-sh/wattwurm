namespace Wattwurm.Web;

/// <summary>
///		The values for a password field.
/// </summary>
/// <param name="Label">The label of the field.</param>
/// <param name="Autocomplete">Tells password managers what to fill in.</param>
public record PasswordFieldModel(string Label, string Autocomplete);
