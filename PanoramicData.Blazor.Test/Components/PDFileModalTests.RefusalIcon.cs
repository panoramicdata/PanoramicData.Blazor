using AngleSharp.Dom;
using AwesomeAssertions;
using Bunit;

namespace PanoramicData.Blazor.Test;

/// <summary>
/// An optional icon before the text of a refused Save As name.
/// </summary>
public partial class PDFileModalTests
{
	private const string XmarkIcon = "fa-regular fa-fw fa-circle-xmark";

	// Shows the dialog on readme.txt, which RefuseReadme refuses, and confirms it
	private static async Task ShowRefusalAsync(IRenderedComponent<PDFileModal> component)
	{
		await component.InvokeAsync(() => component.Instance.ShowSaveAsAsync("/readme.txt"));
		component.WaitForAssertion(() => Row(component, "/readme.txt"), Patience);
		await OkButton(component).ClickAsync(new());
	}

	private static void ShouldShowTheIconBeforeTheText(IElement refusal)
	{
		refusal.Children.Should().ContainSingle();
		var icon = refusal.Children[0];
		icon.LocalName.Should().Be("i");
		icon.ClassList.Should().Contain("fa-regular").And.Contain("fa-fw").And.Contain("fa-circle-xmark");
		icon.GetAttribute("aria-hidden").Should().Be("true");
		refusal.FirstChild.Should().BeSameAs(icon);
		refusal.TextContent.Should().Be(OpenElsewhere);
	}

	/// <summary>Verifies that, without an icon class, the refusal is its text alone, as before.</summary>
	[Theory]
	[InlineData(null)]
	[InlineData(" ")]
	public async Task A_refusal_has_no_icon_unless_one_is_given(string? iconCssClass)
	{
		var component = RenderModal(p => p
			.Add(x => x.SaveAsRefusal, RefuseReadme)
			.Add(x => x.SaveAsRefusalIconCssClass, iconCssClass));

		await ShowRefusalAsync(component);

		var refusal = Refusal(component)!;
		refusal.Children.Should().BeEmpty();
		refusal.TextContent.Should().Be(OpenElsewhere);
	}

	/// <summary>Verifies that an icon class puts that icon, hidden from screen readers, before the refusal's text.</summary>
	[Fact]
	public async Task A_refusal_shows_its_icon_before_the_text()
	{
		var component = RenderModal(p => p
			.Add(x => x.SaveAsRefusal, RefuseReadme)
			.Add(x => x.SaveAsRefusalIconCssClass, XmarkIcon));

		await ShowRefusalAsync(component);

		ShouldShowTheIconBeforeTheText(Refusal(component)!);
	}

	/// <summary>Verifies that the icon takes effect when set on the instance, not as a parameter, just before the dialog is
	/// shown.</summary>
	[Fact]
	public async Task The_refusal_icon_takes_effect_when_set_on_the_instance()
	{
		var component = RenderModal(p => p.Add(x => x.SaveAsRefusal, RefuseReadme));
		await component.InvokeAsync(() => SetOnInstance(component.Instance, nameof(PDFileModal.SaveAsRefusalIconCssClass), XmarkIcon));

		await ShowRefusalAsync(component);

		ShouldShowTheIconBeforeTheText(Refusal(component)!);
	}
}
