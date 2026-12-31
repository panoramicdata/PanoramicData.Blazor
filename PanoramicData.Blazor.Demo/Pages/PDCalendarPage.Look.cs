namespace PanoramicData.Blazor.Demo.Pages;

/// <summary>
/// The CSS variables that the demo's settings change. An app would set them in its own stylesheet, on the calendar or
/// anything around it.
/// </summary>
public partial class PDCalendarPage
{
	private static readonly string[] _colours = ["crimson", "darkorange", "seagreen", "royalblue", "rebeccapurple"];
	private static readonly string[] _tints = ["rgba(255, 193, 7, 0.35)", "rgba(25, 135, 84, 0.25)", "rgba(111, 66, 193, 0.25)"];
	private static readonly string[] _widths = ["1px", "3px", "4px", "6px"];
	private static readonly string[] _styles = ["dashed", "dotted", "double"];

	private static readonly CssVariable[] _highlightVariables =
	[
		new("highlight-color", _colours),
		new("highlight-width", _widths),
		new("highlight-style", _styles),
		new("highlight-bg", _tints),
		new("selected-color", _colours),
		new("selected-width", _widths),
		new("selected-style", _styles),
		new("selected-bg", _tints)
	];

	private static readonly CssVariable[] _lookVariables =
	[
		new("accent", _colours),
		new("today-bg", _colours),
		new("today-fg", ["black", "yellow"]),
		new("today-radius", ["0", "0.25rem"]),
		new("weekend", _tints),
		new("now", _colours),
		new("item-border", ["1px solid currentColor", "2px solid currentColor", "1px dashed currentColor"]),
		new("item-radius", ["0", "0.4rem", "0.8rem"]),
		new("overlap-bg", ["#ffe69c", "#f1aeb5"]),
		new("overlap-edge", _colours),
		new("axis-width", ["3.5rem", "7rem"]),
		new("header-height", ["4rem", "5.5rem"]),
		new("all-day-row-height", ["1.3rem", "2.2rem"]),
		new("sticky-shadow", ["none", "0 6px 14px -2px rgba(0, 0, 0, 0.5)", "0 2px 0 crimson"])
	];

	private static readonly CssVariable[] _loadingVariables =
	[
		new("loading-color", _colours),
		new("loading-bg", ["transparent", "rgba(255, 255, 255, 0.7)", "rgba(13, 110, 253, 0.2)"])
	];

	private static readonly Setting[] _loadingSettings =
	[
		new(nameof(PDCalendarOptions.LoadingIconCssClass), o => o.LoadingIconCssClass, (o, value) => o.LoadingIconCssClass = value) { Choices = ["fas fa-4x fa-spin fa-circle-notch", "fas fa-2x fa-spin fa-spinner", "fas fa-3x fa-spin fa-cog", "fas fa-3x fa-spin fa-sync-alt"] }
	];

	private readonly Dictionary<string, string> _variables = [];

	/// <summary>Gets or sets the space in pixels around each item.</summary>
	protected double ItemGap { get; set; }

	/// <summary>Gets or sets whether the calendar is kept loading, to see what is shown meanwhile.</summary>
	protected bool KeepsLoading { get; set; }

	/// <summary>Gets or sets whether the example's own content is shown while loading.</summary>
	protected bool HasOwnLoading { get; set; }

	private string VariableStyle => string.Concat(_variables.Select(variable => $"--pd-calendar-{variable.Key}:{variable.Value};"));

	private void SetVariable(string name, string? value)
	{
		if (string.IsNullOrEmpty(value))
		{
			_variables.Remove(name);
		}
		else
		{
			_variables[name] = value;
		}
	}

	private void ResetVariables(CssVariable[] variables)
		=> Array.ForEach(variables, variable => _variables.Remove(variable.Name));

	private void UseBoldHighlight()
	{
		SetVariable("highlight-color", "crimson");
		SetVariable("highlight-width", "3px");
		SetVariable("highlight-style", "dashed");
		SetVariable("highlight-bg", _tints[0]);
		SetVariable("selected-color", "rebeccapurple");
		SetVariable("selected-width", "3px");
		SetVariable("selected-bg", _tints[2]);
	}

	private void ResetLook()
	{
		ResetVariables(_lookVariables);
		ItemGap = 0;
	}

	private void UseOutlinedItems()
	{
		SetVariable("item-border", "1px solid currentColor");
		SetVariable("item-radius", "0.4rem");
		ItemGap = 4;
	}

	private void ResetLoading()
	{
		ResetVariables(_loadingVariables);
		Copy(_loadingSettings, new());
		HasOwnLoading = false;
	}

	private sealed record CssVariable(string Name, string[] Choices);
}
