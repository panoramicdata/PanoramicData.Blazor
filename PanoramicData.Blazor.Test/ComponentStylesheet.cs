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
}
