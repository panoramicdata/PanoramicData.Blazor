using System.Net;

namespace PanoramicData.Blazor.Screenplay;

/// <summary>
/// Writes PDScreenplayStudio's own formatted preview: each paragraph as HTML, with every piece of the script's text
/// encoded. Notes, synopses and the boneyard are left out, as in print.
/// </summary>
internal static partial class ScreenplayPreviewWriter
{
	public static string Write(string text)
	{
		var html = new StringBuilder();
		foreach (var paragraph in ScreenplayText.Paragraphs(Boneyard().Replace(text, string.Empty)))
		{
			Write(html, paragraph);
		}

		return html.ToString();
	}

	private static void Write(StringBuilder html, ScreenplayParagraph paragraph)
	{
		var first = paragraph.Lines[0];
		switch (paragraph.Kind)
		{
			case ScreenplayParagraphKind.Speech:
				Speech(html, paragraph);
				break;
			case ScreenplayParagraphKind.Note:
				break;
			case ScreenplayParagraphKind.PageBreak:
				html.Append("<hr class=\"pd-screenplay-preview-break\" />");
				break;
			default:
				Block(html, ClassOf(paragraph.Kind), paragraph.Kind == ScreenplayParagraphKind.Direction ? paragraph.Lines : [.. paragraph.Lines.Select(Clean)], first);
				break;
		}
	}

	private static string ClassOf(ScreenplayParagraphKind kind) => kind switch
	{
		ScreenplayParagraphKind.Act => "pd-screenplay-preview-act",
		ScreenplayParagraphKind.Scene => "pd-screenplay-preview-scene",
		ScreenplayParagraphKind.Lyric => "pd-screenplay-preview-lyric",
		ScreenplayParagraphKind.Centred => "pd-screenplay-preview-centred",
		ScreenplayParagraphKind.Transition => "pd-screenplay-preview-transition",
		_ => "pd-screenplay-preview-direction"
	};

	// A line without its Fountain marks: centred text's brackets, a heading's dot or hashes, a lyric's tilde.
	private static string Clean(string line) => line switch
	{
		['~', ..] => line[1..],
		['>', ..] when !line.EndsWith('<') => line[1..].Trim(),
		_ => ScreenplayText.Words(line)
	};

	private static void Block(StringBuilder html, string cssClass, IReadOnlyList<string> lines, string first)
	{
		var text = first.StartsWith('!') ? [first[1..], .. lines.Skip(1)] : lines;
		html.Append("<p class=\"").Append(cssClass).Append("\" dir=\"auto\">").AppendJoin("<br />", text.Select(Encode)).Append("</p>");
	}

	private static void Speech(StringBuilder html, ScreenplayParagraph paragraph)
	{
		html.Append("<div class=\"pd-screenplay-preview-speech\"><p class=\"pd-screenplay-preview-cue\" dir=\"auto\">")
			.Append(Encode(paragraph.Lines[0].TrimStart('@').TrimEnd('^').Trim()))
			.Append("</p>");
		foreach (var line in paragraph.Lines.Skip(1))
		{
			var cssClass = ScreenplayParagraph.IsParenthetical(line) ? "pd-screenplay-preview-parenthetical" : "pd-screenplay-preview-dialogue";
			html.Append("<p class=\"").Append(cssClass).Append("\" dir=\"auto\">").Append(Encode(line)).Append("</p>");
		}

		html.Append("</div>");
	}

	private static string Encode(string text) => WebUtility.HtmlEncode(Notes().Replace(text, string.Empty));

	[GeneratedRegex(@"/\*.*?\*/", RegexOptions.Singleline | RegexOptions.CultureInvariant, 1000)]
	private static partial Regex Boneyard();

	[GeneratedRegex(@"\[\[.*?\]\]", RegexOptions.CultureInvariant, 1000)]
	private static partial Regex Notes();
}