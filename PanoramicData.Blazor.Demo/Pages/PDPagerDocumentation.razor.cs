namespace PanoramicData.Blazor.Demo.Pages;

public partial class PDPagerDocumentation : IDisposable
{
	private readonly PageCriteria _pageCriteria = new(1, 10, 100);

	protected override void OnInitialized() => _pageCriteria.PageChanged += OnPageChanged;

	private void OnPageChanged(object? sender, EventArgs e) => InvokeAsync(StateHasChanged);

	public void Dispose()
	{
		_pageCriteria.PageChanged -= OnPageChanged;
		GC.SuppressFinalize(this);
	}

	private const string _example1Code = """
		<PDPager PageCriteria="_pageCriteria" />

		@code {
		    // page 1, 10 items per page, 100 items in all
		    private readonly PageCriteria _pageCriteria = new(1, 10, 100);
		}
		""";
}
