using AwesomeAssertions;
using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;

namespace PanoramicData.Blazor.Test.Components;

/// <summary>
/// The host's own header controls in <see cref="PDWidget"/>, given through <see cref="PDWidget.HeaderActions"/> (#502).
/// </summary>
public partial class PDWidgetTests
{
	private static readonly RenderFragment _hostButton = b => b.AddMarkupContent(0, "<button class=\"mine\">Mine</button>");

	private static IEnumerable<string> HeaderParts(IRenderedComponent<PDWidget> widget)
		=> widget.Find(".pd-widget-header").Children.Select(c => c.ClassList.First(name => name.StartsWith("pd-widget-", StringComparison.Ordinal)));

	/// <summary>
	/// Verifies that the host's controls are part of the header's row, after the title and before the built-in buttons.
	/// </summary>
	[Fact]
	public async Task HeaderActions_SitBetweenTheTitleAndTheBuiltInButtons()
	{
		var widget = RenderWidget(p => p
			.Add(x => x.ShowEditButton, true)
			.Add(x => x.HeaderActions, _hostButton));

		HeaderParts(widget).Should().Equal("pd-widget-title", "pd-widget-header-actions", "pd-widget-edit-toggle");

		await widget.Find(".pd-widget-edit-toggle").ClickAsync(new MouseEventArgs());

		HeaderParts(widget).Should().Equal("pd-widget-title", "pd-widget-header-actions", "pd-widget-configure", "pd-widget-edit-toggle");
		widget.Find(".pd-widget-header-actions .mine").TextContent.Should().Be("Mine");
		widget.Find(".pd-widget-header").ClassList.Should().Contain("pd-widget-header-with-actions");
	}

	/// <summary>
	/// Verifies that a widget without host controls has the header it always had.
	/// </summary>
	[Fact]
	public void HeaderActions_NotSet_LeavesTheHeaderAlone()
	{
		var widget = RenderWidget(p => p.Add(x => x.IsEditable, true));

		HeaderParts(widget).Should().Equal("pd-widget-title", "pd-widget-configure");
		widget.Find(".pd-widget-header").ClassList.Should().NotContain("pd-widget-header-with-actions");
	}

	/// <summary>
	/// Verifies that host controls show the header when there is no title, but not when the title bar is turned off.
	/// </summary>
	[Theory]
	[InlineData(true, 1)]
	[InlineData(false, 0)]
	public void HeaderActions_WithoutATitle_FollowShowTitle(bool showTitle, int headers)
	{
		var widget = Render<PDWidget>(p => p
			.Add(x => x.ShowTitle, showTitle)
			.Add(x => x.HeaderActions, _hostButton));

		widget.FindAll(".pd-widget-header .mine").Should().HaveCount(headers);
	}

	/// <summary>
	/// Verifies that a click on a host control reaches its own handler and nothing outside the widget, as with the built-in buttons.
	/// </summary>
	[Fact]
	public async Task HeaderActions_ClicksStayInTheWidget()
	{
		var clicks = new List<string>();
		RenderFragment button = b =>
		{
			b.OpenElement(0, "button");
			b.AddAttribute(1, "class", "mine");
			b.AddAttribute(2, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () => clicks.Add("button")));
			b.CloseElement();
		};
		var page = Render(b =>
		{
			b.OpenElement(0, "div");
			b.AddAttribute(1, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () => clicks.Add("page")));
			b.OpenComponent<PDWidget>(2);
			b.AddAttribute(3, nameof(PDWidget.Title), "Sales");
			b.AddAttribute(4, nameof(PDWidget.HeaderActions), button);
			b.CloseComponent();
			b.CloseElement();
		});

		await page.Find(".mine").ClickAsync(new MouseEventArgs());

		clicks.Should().Equal("button");
	}
}
