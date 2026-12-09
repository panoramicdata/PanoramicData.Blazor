using AwesomeAssertions;
using PanoramicData.Blazor.Models;

namespace PanoramicData.Blazor.Test.Components;

/// <summary>
/// Tests for <see cref="PDStudioDocumentSwitch"/>: which model the code editor shows after the documents or the choice
/// change, and which models it closes.
/// </summary>
public class PDStudioDocumentSwitchTests
{
	private static readonly PDStudioDocument _a = new("a", "Alpha.sql");
	private static readonly PDStudioDocument _b = new("b", "Beta.sql");
	private static readonly PDStudioDocument _rich = new("r", "Form.html") { UsesCodeEditor = false };

	/// <summary>A code document not yet showing is shown.</summary>
	[Fact]
	public void A_code_document_not_yet_showing_is_shown()
	{
		var change = PDStudioDocumentSwitch.Between("a", ["a"], [_a, _b], _b);

		change.Show.Should().Be(_b);
		change.Close.Should().BeEmpty();
	}

	/// <summary>The document already showing is not shown again, however its record was made.</summary>
	[Fact]
	public void The_document_already_showing_is_not_shown_again()
	{
		var change = PDStudioDocumentSwitch.Between("a", ["a"], [_a with { InitialCode = "changed" }], _a with { InitialCode = "changed" });

		change.Show.Should().BeNull();
		change.Close.Should().BeEmpty();
	}

	/// <summary>A document in the host's own editor leaves the code editor's model as it is.</summary>
	[Fact]
	public void A_document_in_the_hosts_own_editor_shows_no_model()
	{
		var change = PDStudioDocumentSwitch.Between("a", ["a"], [_a, _rich], _rich);

		change.Show.Should().BeNull();
		change.Close.Should().BeEmpty();
	}

	/// <summary>The models of documents that have gone are closed, all but the one still showing.</summary>
	[Fact]
	public void The_models_of_gone_documents_are_closed_but_never_the_one_showing()
	{
		PDStudioDocumentSwitch.Between("a", ["a", "b", "c"], [_b], _b)
			.Close.Should().BeEquivalentTo("a", "c");

		PDStudioDocumentSwitch.Between("a", ["a", "b"], [_b, _rich], _rich)
			.Close.Should().BeEmpty("the gone document's model still shows behind the host's editor");
	}
}
