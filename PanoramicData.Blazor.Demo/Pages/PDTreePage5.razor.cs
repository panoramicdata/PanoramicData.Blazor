using PanoramicData.Blazor.Models;
using PanoramicData.Blazor.Services;
namespace PanoramicData.Blazor.Demo.Pages;

public partial class PDTreePage5
{
	private static readonly string[] _words = ["Alpha", "Beacon", "Cedar", "Delta", "Ember", "Falcon", "Granite", "Harbour", "Iris", "Juniper"];

	protected PDTree<TreeItem>? Tree { get; set; }
	private readonly IDataProviderService<TreeItem> _treeDataProvider;

	private PageType PageType { get; set; } = PageType.Paged;

	private int PageSize { get; set; } = 25;

	private bool AllowFilter { get; set; } = true;

	private int FilterThreshold { get; set; } = 20;

	public PDTreePage5()
	{
		_treeDataProvider = new DelegatedDataProviderService<TreeItem>
		{
			GetDataAsync = (_, _) =>
			{
				var items = CreateItems();
				return Task.FromResult(new DataResponse<TreeItem>(items, items.Count));
			}
		};
	}

	private static List<TreeItem> CreateItems()
	{
		List<TreeItem> items =
		[
			new() { Id = 1, Name = "Tenants (1,250)", IconCssClass = "fas fa-fw fa-building me-1", IsGroup = true },
			new() { Id = 3, Name = "Regions (40)", IconCssClass = "fas fa-fw fa-globe me-1", IsGroup = true },
			new() { Id = 2, Name = "Settings (3)", IconCssClass = "fas fa-fw fa-cog me-1", IsGroup = true },
			new() { Id = 21, ParentId = 2, Name = "Colours", IconCssClass = "fas fa-fw fa-palette me-1" },
			new() { Id = 22, ParentId = 2, Name = "Fonts", IconCssClass = "fas fa-fw fa-font me-1" },
			new() { Id = 23, ParentId = 2, Name = "Language", IconCssClass = "fas fa-fw fa-language me-1" }
		];

		for (var i = 0; i < 1250; i++)
		{
			items.Add(new()
			{
				Id = 1000 + i,
				ParentId = 1,
				Name = $"{i:0000} {_words[i % _words.Length]} {_words[i / _words.Length % _words.Length]}",
				IconCssClass = "fas fa-fw fa-building me-1"
			});
		}

		for (var i = 0; i < 40; i++)
		{
			items.Add(new()
			{
				Id = 5000 + i,
				ParentId = 3,
				Name = $"Region {i + 1:00} {_words[i % _words.Length]}",
				IconCssClass = "fas fa-fw fa-map-marker-alt me-1"
			});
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
		var regions = Tree.RootNode.Find("3");
		if (regions is not null)
		{
			await Tree.SelectNode(regions);
		}	}
}
