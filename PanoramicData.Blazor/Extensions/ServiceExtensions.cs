namespace PanoramicData.Blazor.Extensions;

/// <summary>
/// Extension methods for <see cref="Microsoft.Extensions.DependencyInjection.IServiceCollection"/> that register PanoramicData.Blazor services.
/// </summary>
public static class ServiceExtensions
{
	/// <summary>
	/// Add the BlockOverlay service to allow injection of the IBlockOverlayService
	/// </summary>
	/// <param name="services">Service collection to add service to.</param>
	/// <returns>The IServiceCollection for further adds</returns>
	public static IServiceCollection AddBlockOverlay(this IServiceCollection services)
		=> services.AddScoped<IBlockOverlayService, BlockOverlayService>();

	/// <summary>
	/// Add the GlobalEventService service to allow injection of the IGlobalEventService
	/// </summary>
	/// <param name="services">Service collection to add service to.</param>
	/// <returns>The IServiceCollection for further adds</returns>
	public static IServiceCollection AddGlobalEventService(this IServiceCollection services)
		=> services.AddScoped<IGlobalEventService, GlobalEventService>();

	/// <summary>
	/// Add the NavigationCancelService service to allow injection of the INavigationCancelService
	/// </summary>
	/// <param name="services">Service collection to add service to.</param>
	/// <returns>The IServiceCollection for further adds</returns>
	public static IServiceCollection AddNavigationCancelService(this IServiceCollection services)
		=> services.AddScoped<INavigationCancelService, NavigationCancelService>();

	/// <summary>
	/// Add the ListenerService service to allow injection of the IListenerService.
	/// </summary>
	/// <param name="services">Service collection to add service to.</param>
	/// <returns>The IServiceCollection for further adds</returns>
	public static IServiceCollection AddListenerService(this IServiceCollection services)
		=> services.AddScoped<IListenerService, ListenerService>();

	/// <summary>
	/// Adds all the required services from the PanoramicData.Blazor library.
	/// </summary>
	/// <param name="services">Service collection to add service to.</param>
	/// <returns>The IServiceCollection for further adds</returns>
	public static IServiceCollection AddPanoramicDataBlazor(this IServiceCollection services)
	{
		services.AddScoped<IBlockOverlayService, BlockOverlayService>();
		services.AddScoped<IGlobalEventService, GlobalEventService>();
		services.AddScoped<INavigationCancelService, NavigationCancelService>();
		services.AddScoped<IListenerService, ListenerService>();
		return services;
	}

	/// <summary>
	/// Adds all the required services from the PanoramicData.Blazor library, with app-wide component options such as
	/// the look of every <see cref="PDConfirm"/>, <see cref="PDDashboard"/>, <see cref="PDWidget"/> and of
	/// <see cref="PDModal"/>'s default buttons, the paging and filtering of every <see cref="PDTree{TItem}"/>, and the
	/// look and wording of every <see cref="PDCalendar{TItem}"/>.
	/// </summary>
	/// <param name="services">Service collection to add service to.</param>
	/// <param name="configure">Sets the options. Anything it leaves alone keeps the component's own default.</param>
	/// <returns>The IServiceCollection for further adds</returns>
	public static IServiceCollection AddPanoramicDataBlazor(this IServiceCollection services, Action<PanoramicDataBlazorOptions> configure)
	{
		ArgumentNullException.ThrowIfNull(configure);

		var options = new PanoramicDataBlazorOptions();
		configure(options);
		services.AddSingleton(options.Confirm);
		services.AddSingleton(options.Modal);
		services.AddSingleton(options.Dashboard);
		services.AddSingleton(options.Widget);
		services.AddSingleton(options.Tree);
		services.AddSingleton(options.Calendar);
		return services.AddPanoramicDataBlazor();
	}
}