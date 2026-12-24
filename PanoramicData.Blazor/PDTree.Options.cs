namespace PanoramicData.Blazor;

/// <summary>
/// Where the <see cref="PDTree{TItem}"/> takes its paging and filtering settings from: a parameter set on the tree, then
/// <see cref="Options"/>, then the app-wide options.
/// </summary>
public partial class PDTree<TItem>
{
	private readonly HashSet<string> _givenParameters = [];

	[Inject] private IServiceProvider ServiceProvider { get; set; } = null!;

	/// <summary>
	/// Gets or sets how the tree pages and filters the children of a node, and how its pager and filter look. Unset uses
	/// the app-wide options given to
	/// <see cref="Extensions.ServiceExtensions.AddPanoramicDataBlazor(IServiceCollection, Action{PanoramicDataBlazorOptions})"/>.
	/// </summary>
	[Parameter] public PDTreeOptions? Options { get; set; }

	/// <summary>
	/// Gets the options in use, with the tree's own parameters applied. A copy, so the pager, the filter and the nodes'
	/// render check see a change made to the original only when the tree is next given its parameters.
	/// </summary>
	internal PDTreeOptions CurrentOptions { get; private set; } = new();

	/// <inheritdoc />
	public override Task SetParametersAsync(ParameterView parameters)
	{
		foreach (var parameter in parameters)
		{
			_givenParameters.Add(parameter.Name);
		}

		return base.SetParametersAsync(parameters);
	}

	private void ApplyOptions()
	{
		var options = Options ?? ServiceProvider.GetService(typeof(PDTreeOptions)) as PDTreeOptions ?? new PDTreeOptions();
		ChildPageType = GivenOr(nameof(ChildPageType), ChildPageType, options.ChildPageType);
		ChildPageSize = GivenOr(nameof(ChildPageSize), ChildPageSize, options.ChildPageSize);
		AllowChildFilter = GivenOr(nameof(AllowChildFilter), AllowChildFilter, options.AllowChildFilter);
		ChildFilterThreshold = GivenOr(nameof(ChildFilterThreshold), ChildFilterThreshold, options.ChildFilterThreshold);
		CurrentOptions = options with
		{
			ChildPageType = ChildPageType,
			ChildPageSize = ChildPageSize,
			AllowChildFilter = AllowChildFilter,
			ChildFilterThreshold = ChildFilterThreshold
		};
	}

	private T GivenOr<T>(string parameterName, T given, T option)
		=> _givenParameters.Contains(parameterName) ? given : option;
}
