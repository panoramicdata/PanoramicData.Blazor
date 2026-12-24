using System.Reflection;
using PanoramicData.Blazor.Demo.Data;
using PanoramicData.Blazor.Models;
using PanoramicData.Blazor.Services;

namespace PanoramicData.Blazor.Demo.Pages;

public partial class PDTreePage5
{
	private const string _anglesName = "Angles";

	private static readonly string[] _words = ["Alpha", "Beacon", "Cedar", "Delta", "Ember", "Falcon", "Granite", "Harbour", "Iris", "Juniper"];

	private static readonly Dictionary<string, string[]> _pagerIcons = new()
	{
		[_anglesName] = ["fas fa-angle-double-left", "fas fa-angle-left", "fas fa-angle-right", "fas fa-angle-double-right"],
		["Player"] = ["fas fa-fast-backward", "fas fa-backward", "fas fa-forward", "fas fa-fast-forward"],
		["Arrows"] = ["fas fa-step-backward", "fas fa-arrow-left", "fas fa-arrow-right", "fas fa-step-forward"]
	};

	private static readonly (string Name, string Value, string Description)[] _cssVariables =
	[
		("--pd-tree-pager-gap", "0.25rem", "The space between the pager's buttons and labels"),
		("--pd-tree-pager-color", "The text colour, muted", "The colour of the pager's labels"),
		("--pd-tree-pager-font-size", "0.875em", "The size of the pager's labels"),
		("--pd-tree-pager-button-size", "1.25rem", "The width and height of the pager's buttons"),
		("--pd-tree-pager-button-font-size", "0.875em", "The size of the pager's icons"),
		("--pd-tree-pager-button-color", "The text colour, muted", "The colour of the pager's icons"),
		("--pd-tree-pager-button-bg", "transparent", "The background of the pager's buttons"),
		("--pd-tree-pager-button-hover-bg", "The text colour, faint", "That background while hovered"),
		("--pd-tree-pager-button-hover-color", "The text colour", "The colour of the pager's icons while hovered"),
		("--pd-tree-pager-button-border", "0", "The border of the pager's buttons"),
		("--pd-tree-pager-button-radius", "0.25rem", "The corners of the pager's buttons"),
		("--pd-tree-filter-width", "12rem", "The width of the filter box, given the room"),
		("--pd-tree-filter-height", "1.5em", "The height of the filter box"),
		("--pd-tree-filter-font-size", "0.875em", "The size of the filter's text and count"),
		("--pd-tree-filter-count-color", "The text colour, muted", "The colour of the count"),
		("--pd-tree-filter-icon-size", "0.875em", "The size of the funnel"),
		("--pd-tree-filter-icon-color", "The text colour, muted", "The colour of the funnel"),
		("--pd-tree-filter-icon-hover-color", "The text colour", "The colour of the funnel while hovered"),
		("--pd-tree-filter-clear-size", "0.75em", "The size of the clear icon"),
		("--pd-tree-filter-clear-color", "The text colour", "The colour of the clear icon"),
		("--pd-tree-filter-bg", "The page's background", "Behind the top-level filter's count, which floats over the first row")
	];

	private static readonly PDTreeOptions _defaults = new();
	private static readonly PDTreeOptions _small = new() { ChildPageSize = 5 };
	private static readonly PDTreeOptions _hover = _small with { ChildFilterVisibility = TreeFilterVisibility.Hover };
	private static readonly PDTreeOptions _arrows = _small with { ShowChildPageRange = false };
	private static readonly PDTreeOptions _optedOut = new() { ChildPageType = PageType.Unpaged, AllowChildFilter = false };
	private static readonly PDTreeOptions _bootstrap = _small with
	{
		ShowChildPageNumber = true,
		ChildPagerButtonCssClass = "btn btn-sm btn-secondary",
		FirstPageIconCssClass = "fas fa-fast-backward",
		PreviousPageIconCssClass = "fas fa-backward",
		NextPageIconCssClass = "fas fa-forward",
		LastPageIconCssClass = "fas fa-fast-forward"
	};

	private readonly IDataProviderService<TreeItem> _treeDataProvider = CreateProvider(withTenants: true);
	private readonly IDataProviderService<TreeItem> _checkboxDataProvider = CreateProvider(withTenants: false);
	private PDTree<TreeItem>? _tree;
	private PDCheckboxTree<TreeItem>? _checkboxTree;

	private PDTree<TreeItem>? Tree
	{
		get => _tree;
		set => _tree = value;
	}

	private PDCheckboxTree<TreeItem>? CheckboxTree
	{
		get => _checkboxTree;
		set => _checkboxTree = value;
	}

	private PDTreeOptions Options { get; set; } = CreateOptions();

	private string LookCssClass { get; set; } = string.Empty;

	private string PagerIcons
	{
		get => _pagerIcons.First(icons => icons.Value[0] == Options.FirstPageIconCssClass).Key;
		set
		{
			var icons = _pagerIcons[value];
			Options.FirstPageIconCssClass = icons[0];
			Options.PreviousPageIconCssClass = icons[1];
			Options.NextPageIconCssClass = icons[2];
			Options.LastPageIconCssClass = icons[3];
		}
	}

	private string OptionsCode
	{
		get
		{
			var changes = typeof(PDTreeOptions)
				.GetProperties(BindingFlags.Public | BindingFlags.Instance)
				.Where(property => !Equals(property.GetValue(Options), property.GetValue(_defaults)))
				.Select(property => $"    {property.Name} = {Literal(property.GetValue(Options))}")
				.ToList();
			return changes.Count == 0
				? "new PDTreeOptions()"
				: $"new PDTreeOptions\n{{\n{string.Join(",\n", changes)}\n}}";
		}
	}

	private static string Literal(object? value) => value switch
	{
		bool flag => flag ? "true" : "false",
		string text => $"\"{text}\"",
		Enum member => $"{member.GetType().Name}.{member}",
		_ => $"{value}"
	};

	private static PDTreeOptions CreateOptions() => new() { ChildPageSize = 25 };

	private void Reset()
	{
		Options = CreateOptions();
		LookCssClass = string.Empty;
	}

	internal static DelegatedDataProviderService<TreeItem> CreateProvider(bool withTenants) => new()
	{
		GetDataAsync = (_, _) =>
		{
			var items = CreateItems(withTenants);
			return Task.FromResult(new DataResponse<TreeItem>(items, items.Count));
		}
	};

	private static List<TreeItem> CreateItems(bool withTenants)
	{
		List<TreeItem> items =
		[
			new() { Id = 3, Name = "Regions (40)", IconCssClass = "fas fa-fw fa-globe me-1", IsGroup = true },
			new() { Id = 2, Name = "Settings (3)", IconCssClass = "fas fa-fw fa-cog me-1", IsGroup = true },
			new() { Id = 21, ParentId = 2, Name = "Colours", IconCssClass = "fas fa-fw fa-palette me-1" },
			new() { Id = 22, ParentId = 2, Name = "Fonts", IconCssClass = "fas fa-fw fa-font me-1" },
			new() { Id = 23, ParentId = 2, Name = "Language", IconCssClass = "fas fa-fw fa-language me-1" }
		];

		items.AddRange(Enumerable.Range(0, 40).Select(i => new TreeItem
		{
			Id = 5000 + i,
			ParentId = 3,
			Name = $"Region {i + 1:00} {_words[i % _words.Length]}",
			IconCssClass = "fas fa-fw fa-map-marker-alt me-1"
		}));

		if (withTenants)
		{
			items.Add(new() { Id = 4, Name = "Sites (30)", IconCssClass = "fas fa-fw fa-city me-1", IsGroup = true });
			for (var i = 0; i < 30; i++)
			{
				items.Add(new() { Id = 6000 + i, ParentId = 4, Name = $"Site {i + 1:00}", IconCssClass = "fas fa-fw fa-warehouse me-1" });
				items.Add(new() { Id = 7000 + i, ParentId = 6000 + i, Name = "Reception", IconCssClass = "fas fa-fw fa-door-open me-1" });
			}

			items.Add(new() { Id = 1, Name = "Tenants (1,250)", IconCssClass = "fas fa-fw fa-building me-1", IsGroup = true });
			items.AddRange(Enumerable.Range(0, 1250).Select(i => new TreeItem
			{
				Id = 10000 + i,
				ParentId = 1,
				Name = $"{i:0000} {_words[i % _words.Length]} {_words[i / _words.Length % _words.Length]}",
				IconCssClass = "fas fa-fw fa-building me-1"
			}));
		}

		return items;
	}

	// selects Regions, so its filter funnel is in sight without hovering
	private async Task OnReady()
	{
		if (Tree is null)
		{
			return;
		}

		Tree.ExpandAll();
		if (Tree.RootNode.Find("3") is { } regions)
		{
			await Tree.SelectNode(regions).ConfigureAwait(true);
		}
	}

	private const string _hoverCode = """
		<PDTree Options="_options" ... />

		@code {
		    private readonly PDTreeOptions _options = new()
		    {
		        ChildFilterVisibility = TreeFilterVisibility.Hover
		    };
		}
		""";

	private const string _arrowsCode = """
		<PDTree Options="_options" ... />

		@code {
		    private readonly PDTreeOptions _options = new()
		    {
		        ShowChildPageRange = false,
		        ShowChildPageNumber = false
		    };
		}
		""";

	private const string _bootstrapCode = """
		<PDTree Options="_options" ... />

		@code {
		    private readonly PDTreeOptions _options = new()
		    {
		        ShowChildPageNumber = true,
		        ChildPagerButtonCssClass = "btn btn-sm btn-secondary",
		        FirstPageIconCssClass = "fas fa-fast-backward",
		        PreviousPageIconCssClass = "fas fa-backward",
		        NextPageIconCssClass = "fas fa-forward",
		        LastPageIconCssClass = "fas fa-fast-forward"
		    };
		}
		""";

	private const string _variablesCode = """
		.tree-accent {
		    --pd-tree-pager-button-size: 1.5rem;
		    --pd-tree-pager-button-radius: 50%;
		    --pd-tree-pager-button-bg: var(--bs-primary);
		    --pd-tree-pager-button-hover-bg: var(--bs-success);
		    --pd-tree-pager-button-color: white;
		    --pd-tree-pager-color: var(--bs-info);
		    --pd-tree-filter-width: 9rem;
		    --pd-tree-filter-icon-color: var(--bs-warning);
		    --pd-tree-filter-clear-color: var(--bs-danger);
		}
		""";

	private const string _spacingCode = """
		/* no gap where a leaf's expander would be */
		.tree-tight ::deep .pdtreenode_header > i.fa-hidden {
		    display: none;
		}

		.tree-tight ::deep .pdtreenode .pdtreenode_header .pdtreenode_content {
		    margin-left: 5px;
		    padding: 1px 0 1px 5px;
		}
		""";

	private const string _optedOutCode = """
		<PDTree ChildPageType="PageType.Unpaged"
		        AllowChildFilter="false"
		        ... />
		""";

	private const string _otherComponentsCode = """
		<PDCheckboxTree TreeOptions="_options" ... />

		<PDFileExplorer TreeOptions="_options" ... />

		<PDFileModal TreeOptions="_options" ... />
		""";

	private const string _appWideCode = """
		builder.Services.AddPanoramicDataBlazor(options =>
		{
		    options.Tree.ChildPageType = PageType.Unpaged;
		    options.Tree.AllowChildFilter = false;
		    options.Tree.ChildFilterVisibility = TreeFilterVisibility.Hover;
		});
		""";

	private const string _withCode = """
		@inject PDTreeOptions AppTreeOptions

		<PDFileExplorer TreeOptions="AppTreeOptions with { AllowChildFilter = true }" ... />
		""";
}
