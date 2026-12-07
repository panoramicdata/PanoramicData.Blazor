using AwesomeAssertions;
using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using PanoramicData.Blazor.Demo.Services;
using PanoramicData.Blazor.Extensions;
using PanoramicData.Blazor.Interfaces;
using PanoramicData.Blazor.Services;

namespace PanoramicData.Blazor.Test.Documentation;

/// <summary>
/// Renders every documentation page of the demo app, so that an example which passes a component a parameter it
/// does not have fails a test rather than breaking the page for whoever opens its Documentation tab.
/// </summary>
public class DocumentationPageTests : BunitContext
{
	private static readonly System.Reflection.Assembly _demo = typeof(PanoramicData.Blazor.Demo.Pages.Index).Assembly;

	/// <summary>Sets up the services the demo app registers.</summary>
	public DocumentationPageTests()
	{
		JSInterop.Mode = JSRuntimeMode.Loose;
		Services.AddPanoramicDataBlazor();
		Services.AddSingleton<DumbChatService>();
		Services.AddSingleton<IChatService>(sp => sp.GetRequiredService<DumbChatService>());
		Services.AddSingleton<IChatConversationService, DemoChatConversationService>();
	}

	/// <summary>Gets the full name of every documentation page in the demo app.</summary>
	public static TheoryData<string> Pages() => [.. PageNames()];

	private static List<string> PageNames()
		=> [.. _demo.GetTypes()
			.Where(t => t.Name.EndsWith("Documentation", StringComparison.Ordinal) && !t.IsAbstract && typeof(IComponent).IsAssignableFrom(t))
			.Select(t => t.FullName!)
			.Order(StringComparer.Ordinal)];

	/// <summary>Verifies that the pages are found, so the theory below cannot pass by testing none of them.</summary>
	[Fact]
	public void The_documentation_pages_are_found()
		=> PageNames().Should().HaveCountGreaterThan(40).And.Contain("PanoramicData.Blazor.Demo.Pages.PDTableDocumentation");

	/// <summary>Verifies that a documentation page renders without throwing.</summary>
	/// <param name="page">The full name of the page's component type.</param>
	[Theory]
	[MemberData(nameof(Pages))]
	public void A_documentation_page_renders(string page)
	{
		var type = _demo.GetType(page, throwOnError: true)!;

		var render = () => Render(builder =>
		{
			builder.OpenComponent(0, type);
			builder.CloseComponent();
		});

		render.Should().NotThrow();
	}
}
