using System.Text.RegularExpressions;

namespace PanoramicData.Blazor.Test;

/// <summary>
/// Reads a component's scoped stylesheet from the library's source, for tests of what it declares.
/// </summary>
internal static class ComponentStylesheet
{
	/// <summary>Gets the whole stylesheet, such as "PDContextMenu.razor.css", from the library's own folder.</summary>
	public static string Read(string stylesheet)
		=> File.ReadAllText(Path.Combine(PackagingGuardTests.RepositoryRoot, "PanoramicData.Blazor", Path.GetFileName(stylesheet)));

	/// <summary>Gets the trimmed lines of the first rule written as the selector followed by " {".</summary>
	public static string[] Declarations(string stylesheet, string selector)
	{
		var css = Read(stylesheet);
		var start = css.IndexOf(selector + " {", StringComparison.Ordinal);
		if (start < 0)
		{
			throw new InvalidOperationException($"{stylesheet} has no rule for {selector}");
		}

		var body = start + selector.Length + 2;
		return [.. css[body..css.IndexOf('}', body)].Split('\n').Select(line => line.Trim()).Where(line => line.Length > 0)];
	}

	/// <summary>Gets the first comment, which in the library's stylesheets lists the component's settings.</summary>
	public static string Header(string stylesheet)
	{
		var css = Read(stylesheet);
		var start = css.IndexOf("/*", StringComparison.Ordinal);
		return css[start..(css.IndexOf("*/", start, StringComparison.Ordinal) + 2)];
	}

	/// <summary>Gets the stylesheet less its comments.</summary>
	public static string Rules(string stylesheet) => Regex.Replace(Read(stylesheet), @"/\*.*?\*/", string.Empty, RegexOptions.Singleline);

	/// <summary>
	/// Gets every innermost rule, a rule inside @media included: its selector on one line, as written, and its trimmed
	/// declarations.
	/// </summary>
	public static IReadOnlyList<(string Selector, string[] Declarations)> AllRules(string stylesheet)
		=> [.. Regex.Matches(Rules(stylesheet), @"([^{}]+)\{([^{}]*)\}")
			.Select(rule => (
				Regex.Replace(rule.Groups[1].Value.Trim(), @"\s+", " "),
				rule.Groups[2].Value.Split('\n').Select(line => line.Trim()).Where(line => line.Length > 0).ToArray()))];
}
