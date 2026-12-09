using AwesomeAssertions;
using Bunit;
using Microsoft.AspNetCore.Components.Web;

namespace PanoramicData.Blazor.Test.Components;

/// <summary>
/// While <see cref="PDStudioResults.StatusClick"/> is bound the status bar is a button, by mouse and keyboard, with the
/// host's tooltip; unbound it is plain text.
/// </summary>
public partial class PDStudioResultsTests
{
	/// <summary>Bound, the status bar is a focusable button with the tooltip, raised by a click, Enter or Space.</summary>
	[Fact]
	public void A_bound_status_bar_is_a_button_raised_by_click_Enter_and_Space()
	{
		var clicks = 0;
		var component = Render<PDStudioResults>(parameters => parameters
			.Add(p => p.ExecutionStatus, "Query.sql: Running")
			.Add(p => p.StatusToolTip, "Go to Query.sql")
			.Add(p => p.StatusClick, () => clicks++));

		var status = component.Find(".pd-studio-results-status");
		status.GetAttribute("role").Should().Be("button");
		status.GetAttribute("tabindex").Should().Be("0");
		status.GetAttribute("title").Should().Be("Go to Query.sql");
		status.ClassList.Should().Contain("pd-studio-results-status-clickable");

		status.Click();
		component.Find(".pd-studio-results-status").KeyDown(new KeyboardEventArgs { Key = "Enter" });
		component.Find(".pd-studio-results-status").KeyDown(new KeyboardEventArgs { Key = " " });
		component.Find(".pd-studio-results-status").KeyDown(new KeyboardEventArgs { Key = "a" });

		clicks.Should().Be(3);
	}

	/// <summary>Unbound, the status bar is plain text: no button role, no tab stop, and a click does nothing.</summary>
	[Fact]
	public void An_unbound_status_bar_is_plain_text()
	{
		var component = Render<PDStudioResults>(parameters => parameters.Add(p => p.ExecutionStatus, "Ready"));

		var status = component.Find(".pd-studio-results-status");
		status.HasAttribute("role").Should().BeFalse();
		status.HasAttribute("tabindex").Should().BeFalse();
		status.HasAttribute("title").Should().BeFalse();
		status.ClassList.Should().NotContain("pd-studio-results-status-clickable");

		var click = () => status.Click();
		click.Should().NotThrow();
	}

	/// <summary>A host's StatusClick handler that throws is logged, and the circuit carries on.</summary>
	[Fact]
	public void A_throwing_StatusClick_handler_leaves_the_circuit_running()
	{
		var component = Render<PDStudioResults>(parameters => parameters
			.Add(p => p.StatusClick, () => throw new InvalidDataException("The host's handler failed.")));

		component.Find(".pd-studio-results-status").Click();

		Renderer.UnhandledException.IsCompleted.Should().BeFalse("a host's failing handler must not end the circuit");
	}
}
