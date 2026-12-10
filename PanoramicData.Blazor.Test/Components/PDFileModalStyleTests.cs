using AwesomeAssertions;

namespace PanoramicData.Blazor.Test.Components;

/// <summary>
/// Guards PDFileModal's stylesheet: a refused name's message cannot be selected, and the gap after its icon can be set.
/// </summary>
public class PDFileModalStyleTests
{
	private const string Stylesheet = "PDFileModal.razor.css";

	/// <summary>The message is not text to copy, as the dialog's other labels are not, in WebKit browsers too.</summary>
	[Fact]
	public void The_refusal_cannot_be_selected()
		=> ComponentStylesheet.Declarations(Stylesheet, ".pdfilemodal-refusal").Should()
			.Contain("-webkit-user-select: none;").And.Contain("user-select: none;");

	/// <summary>The gap after the icon reads its variable, falling back to 0.375rem.</summary>
	[Fact]
	public void The_gap_after_the_refusal_icon_reads_its_variable()
		=> ComponentStylesheet.Declarations(Stylesheet, ".pdfilemodal-refusal-icon").Should()
			.Equal("margin-right: var(--pd-file-modal-refusal-icon-gap, 0.375rem);");
}
