using System.Globalization;

namespace PanoramicData.Blazor;

/// <summary>
/// One box of the <see cref="PDDashboard"/> settings dialog, and whether what is typed in it can be used.
/// </summary>
public partial class PDDashboard
{
	private abstract class SettingField(string key, string label)
	{
		public string Key => key;

		public string Label => label;

		public string Text { get; set; } = string.Empty;

		/// <summary>Gets what is wrong with the text, or null when it can be used.</summary>
		public abstract string? Error { get; }
	}

	private sealed class NameField(string key, string label, string missing, Func<bool> isRequired) : SettingField(key, label)
	{
		public override string? Error => isRequired() && string.IsNullOrWhiteSpace(Text) ? missing : null;
	}

	private sealed class NumberField(string key, string label, string name, int minimum, int maximum) : SettingField(key, label)
	{
		private int _opened;

		public int Minimum => minimum;

		public int Maximum => maximum;

		// The host can have set a number outside the range, which must not stop the other settings being changed
		public int? Value => int.TryParse(Text, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var number)
			&& (number == _opened || (number >= minimum && number <= maximum))
			? number
			: null;

		public override string? Error => Value is null ? $"{name} must be a whole number from {minimum} to {maximum}." : null;

		public void Open(int value)
		{
			_opened = value;
			Text = value.ToString(CultureInfo.InvariantCulture);
		}
	}
}
