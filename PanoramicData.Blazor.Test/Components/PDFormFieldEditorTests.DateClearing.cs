using AwesomeAssertions;
using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using PanoramicData.Blazor.Models;

namespace PanoramicData.Blazor.Test.Components;

/// <summary>
/// Tests that leaving the date of a field that may be null empty clears it, as unticking its has-value box does,
/// and that other date fields keep their value.
/// </summary>
public partial class PDFormFieldEditorTests
{
	private static readonly DateTime _due = new(2027, 3, 1);

	private static async Task EmptyTheDateAndLeaveAsync(IRenderedComponent<PDFormFieldEditor<Person>> editor)
	{
		await editor.Find("input.date").InputAsync(new ChangeEventArgs { Value = "" });
		await editor.Find("input.date").BlurAsync(new FocusEventArgs());
	}

	/// <summary>A nullable date allowing nulls, emptied and left, records null and unticks its has-value box.</summary>
	[Fact]
	public async Task NullableDate_AllowingNulls_EmptiedAndLeft_RecordsNull()
	{
		_person.Due = _due;
		var field = FieldFor(p => p.Due!);
		field.DisplayOptions = new FieldDateTimeOptions { AllowNulls = true };
		var editor = RenderEditor(field);

		await EmptyTheDateAndLeaveAsync(editor);

		editor.Instance.Form.Delta.Should().ContainKey("Due").WhoseValue.Should().BeNull();
		editor.Find(".ms-nullable i").ClassList.Should().Contain("fa-square");
		editor.Find("input.date").HasAttribute("disabled").Should().BeTrue();
	}

	/// <summary>A nullable date that does not allow nulls keeps its value when emptied and left.</summary>
	[Fact]
	public async Task NullableDate_NotAllowingNulls_EmptiedAndLeft_KeepsItsValue()
	{
		_person.Due = _due;
		var field = FieldFor(p => p.Due!);
		field.DisplayOptions = new FieldDateTimeOptions();
		var editor = RenderEditor(field);

		await EmptyTheDateAndLeaveAsync(editor);

		editor.Instance.Form.Delta.Should().BeEmpty();
		editor.Instance.Form.GetFieldValue(field).Should().Be(_due);
	}

	/// <summary>A date that cannot be null keeps its value when emptied and left.</summary>
	[Fact]
	public async Task NonNullableDate_EmptiedAndLeft_KeepsItsValue()
	{
		var field = FieldFor(p => p.Born);
		field.DisplayOptions = new FieldDateTimeOptions { AllowNulls = true };
		var editor = RenderEditor(field);

		await EmptyTheDateAndLeaveAsync(editor);

		editor.Instance.Form.Delta.Should().BeEmpty();
	}
}
