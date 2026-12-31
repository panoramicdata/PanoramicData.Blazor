using AwesomeAssertions;
using Microsoft.Extensions.DependencyInjection;
using PanoramicData.Blazor.Extensions;
using PanoramicData.Blazor.Interfaces;
using PanoramicData.Blazor.Models;
using PanoramicData.Blazor.Services;

namespace PanoramicData.Blazor.Test.Extensions;

/// <summary>Tests for <see cref="ServiceExtensions"/>.</summary>
public class ServiceExtensionsTests
{
	private static void ShouldRegisterScoped<TService, TImplementation>(IServiceCollection services)
	{
		services.Should().ContainSingle(d => d.ServiceType == typeof(TService))
			.Which.Should().Match<ServiceDescriptor>(d => d.ImplementationType == typeof(TImplementation) && d.Lifetime == ServiceLifetime.Scoped);
	}

	/// <summary>Each individual registration method adds one scoped service and returns the collection for chaining.</summary>
	[Fact]
	public void IndividualRegistrations_AddScopedServices()
	{
		var services = new ServiceCollection();

		services.AddBlockOverlay().Should().BeSameAs(services);
		services.AddGlobalEventService().Should().BeSameAs(services);
		services.AddNavigationCancelService().Should().BeSameAs(services);
		services.AddListenerService().Should().BeSameAs(services);

		ShouldRegisterScoped<IBlockOverlayService, BlockOverlayService>(services);
		ShouldRegisterScoped<IGlobalEventService, GlobalEventService>(services);
		ShouldRegisterScoped<INavigationCancelService, NavigationCancelService>(services);
		ShouldRegisterScoped<IListenerService, ListenerService>(services);
	}

	/// <summary>The all-in-one registration adds all four services.</summary>
	[Fact]
	public void AddPanoramicDataBlazor_AddsAllServices()
	{
		var services = new ServiceCollection();

		services.AddPanoramicDataBlazor().Should().BeSameAs(services);

		services.Should().HaveCount(4);
		ShouldRegisterScoped<IBlockOverlayService, BlockOverlayService>(services);
		ShouldRegisterScoped<IListenerService, ListenerService>(services);
	}

	/// <summary>
	/// The registration with options adds the same four services plus each component's options, holding what was
	/// set and the defaults for the rest.
	/// </summary>
	[Fact]
	public void AddPanoramicDataBlazor_WithOptions_RegistersTheOptions()
	{
		var services = new ServiceCollection();

		services.AddPanoramicDataBlazor(options =>
		{
			options.Confirm.NoCssClass = "btn-secondary";
			options.Modal.NoCssClass = "btn-dark";
			options.Widget.SaveIconCssClass = "fa-disk";
			options.Tree.ChildPageSize = 50;
			options.Calendar.TodayText = "Now";
		}).Should().BeSameAs(services);

		services.Should().HaveCount(10);
		ShouldRegisterScoped<IBlockOverlayService, BlockOverlayService>(services);
		services.Should().ContainSingle(d => d.ServiceType == typeof(PDConfirmOptions))
			.Which.Lifetime.Should().Be(ServiceLifetime.Singleton);
		using var provider = services.BuildServiceProvider();
		var confirm = provider.GetRequiredService<PDConfirmOptions>();
		confirm.NoCssClass.Should().Be("btn-secondary");
		confirm.YesCssClass.Should().Be("btn-primary");
		confirm.ShowClose.Should().BeFalse();
		confirm.Size.Should().Be(ModalSizes.Large);
		var modal = provider.GetRequiredService<PDModalOptions>();
		modal.NoCssClass.Should().Be("btn-dark");
		modal.YesCssClass.Should().Be("btn-primary");
		provider.GetRequiredService<PDDashboardOptions>().Should().Be(new PDDashboardOptions());
		provider.GetRequiredService<PDWidgetOptions>().Should().Be(new PDWidgetOptions { SaveIconCssClass = "fa-disk" });
		provider.GetRequiredService<PDTreeOptions>().Should().Be(new PDTreeOptions { ChildPageSize = 50 });
		provider.GetRequiredService<PDCalendarOptions>().Should().Be(new PDCalendarOptions { TodayText = "Now" });
	}

	/// <summary>The registration with options refuses a missing configure action.</summary>
	[Fact]
	public void AddPanoramicDataBlazor_WithNoConfigureAction_Throws()
	{
		var act = () => new ServiceCollection().AddPanoramicDataBlazor(null!);

		act.Should().Throw<ArgumentNullException>();
	}

	/// <summary>The services that need nothing from the host can be resolved.</summary>
	[Fact]
	public void RegisteredServices_CanBeResolved()
	{
		using var provider = new ServiceCollection().AddBlockOverlay().AddGlobalEventService().AddListenerService().BuildServiceProvider();
		using var scope = provider.CreateScope();

		scope.ServiceProvider.GetRequiredService<IBlockOverlayService>().Should().BeOfType<BlockOverlayService>();
		scope.ServiceProvider.GetRequiredService<IGlobalEventService>().Should().BeOfType<GlobalEventService>();
		scope.ServiceProvider.GetRequiredService<IListenerService>().Should().BeOfType<ListenerService>();
	}
}
