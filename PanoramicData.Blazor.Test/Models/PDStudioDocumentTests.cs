using AwesomeAssertions;
using PanoramicData.Blazor.Models;

namespace PanoramicData.Blazor.Test.Models;

/// <summary>Tests for <see cref="PDStudioDocument"/> and the events about one.</summary>
public class PDStudioDocumentTests
{
	/// <summary>A new document shows in the code editor, in the studio's language, with no code, saved and titled.</summary>
	[Fact]
	public void New_UsesTheCodeEditorInTheStudiosLanguage_WithNoCode()
	{
		var document = new PDStudioDocument("a", "Query.sql");

		document.Key.Should().Be("a");
		document.Title.Should().Be("Query.sql");
		document.UsesCodeEditor.Should().BeTrue();
		document.Language.Should().BeNull();
		document.InitialCode.Should().BeEmpty();
		document.IsUntitled.Should().BeFalse();
		document.IsUnsaved.Should().BeFalse();
		document.IsReadOnly.Should().BeFalse();
		document.Badge.Should().BeNull();
		document.Folder.Should().BeNull();
		document.IconCssClass.Should().BeNull();
		document.ToolTip.Should().BeNull();
	}

	/// <summary>The events carry what they say.</summary>
	[Fact]
	public void TheEvents_CarryTheirValues()
	{
		new PDStudioDocumentRenamedEventArgs("a", "Weekly").Title.Should().Be("Weekly");
		new PDStudioDocumentMovedEventArgs("a", 2).ToIndex.Should().Be(2);
		new PDStudioDocumentContextMenuEventArgs("a", 10, 20).Should().Be(new PDStudioDocumentContextMenuEventArgs("a", 10, 20));
		new PDStudioDocumentCodeChangedEventArgs("a", "SELECT 1").Code.Should().Be("SELECT 1");
	}
}
