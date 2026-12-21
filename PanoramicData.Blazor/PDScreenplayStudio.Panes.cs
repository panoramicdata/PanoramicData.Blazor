using PanoramicData.Blazor.Screenplay;

namespace PanoramicData.Blazor;

public partial class PDScreenplayStudio
{
	private ScreenplayPane _pane = ScreenplayPane.Preview;
	private string _previewHtml = string.Empty;
	private string _houseStyle = string.Empty;
	private string? _pdf;
	private IReadOnlyList<ScreenplayHistoryEntry> _timeline = [];
	private string? _historyText;
	private long _historyVersion;
	private ScreenplayConvention _editConvention;
	private List<ScreenplayAbbreviationRow> _editRows = [];
	private string? _directionsError;

	private IEnumerable<ScreenplayPane> Panes => History is null
		? [ScreenplayPane.Preview, ScreenplayPane.Directions]
		: [ScreenplayPane.Preview, ScreenplayPane.History, ScreenplayPane.Directions];

	private static string PaneTitle(ScreenplayPane pane) => pane switch
	{
		ScreenplayPane.History => "History",
		ScreenplayPane.Directions => "Directions",
		_ => "Preview"
	};

	private async Task ShowPaneAsync(ScreenplayPane pane)
	{
		_pane = pane;
		if (pane == ScreenplayPane.History && History is not null)
		{
			_timeline = await History.GetTimelineAsync(CurrentKey, CancellationToken.None).ConfigureAwait(true);
		}
	}

	private async Task RenderPdfAsync()
	{
		if (Preview is null)
		{
			return;
		}

		var style = _houseStyle.Length == 0 ? (Preview.HouseStyles.Count > 0 ? Preview.HouseStyles[0] : string.Empty) : _houseStyle;
		var pdf = await Preview.RenderPdfAsync(CurrentKey, _text, style, CancellationToken.None).ConfigureAwait(true);
		_pdf = $"data:application/pdf;base64,{Convert.ToBase64String(pdf)}";
	}

	private async Task OpenHistoryPointAsync(long version)
	{
		if (History is not null)
		{
			_historyText = await History.GetAtAsync(CurrentKey, version, CancellationToken.None).ConfigureAwait(true);
			_historyVersion = version;
		}
	}

	private void CloseHistoryPoint() => _historyText = null;

	private async Task RestoreAsync()
	{
		if (History is null || IsReadOnly)
		{
			return;
		}

		var snapshot = await History.RestoreAsync(CurrentKey, _historyVersion, CancellationToken.None).ConfigureAwait(true);
		_historyText = null;
		Show(snapshot);
		_timeline = await History.GetTimelineAsync(CurrentKey, CancellationToken.None).ConfigureAwait(true);
		await SendDocumentAsync().ConfigureAwait(true);
	}

	private void ResetDirectionsEditor()
	{
		_editConvention = _abbreviations.Convention;
		_editRows = [.. _abbreviations.Entries.Select(ScreenplayAbbreviationRow.From)];
		_directionsError = null;
	}

	private void AddAbbreviationRow() => _editRows.Add(new ScreenplayAbbreviationRow());

	private async Task SaveAbbreviationsAsync()
	{
		_directionsError = _editRows.Select(row => row.Problem()).FirstOrDefault(problem => problem is not null)
			?? DuplicateProblem();
		if (_directionsError is not null)
		{
			return;
		}

		_abbreviations = new ScreenplayAbbreviationSet([.. _editRows.Select(row => row.ToEntry())], _editConvention);
		await Abbreviations.SaveAsync(CurrentKey, _abbreviations, CancellationToken.None).ConfigureAwait(true);
		await CallAsync("setContext", FlowContext()).ConfigureAwait(true);
		SaveStatus = "Directions saved";
	}

	private string? DuplicateProblem()
	{
		var duplicate = _editRows
			.GroupBy(row => row.Abbreviation.Trim(), StringComparer.OrdinalIgnoreCase)
			.FirstOrDefault(group => group.Count() > 1);
		return duplicate is null ? null : $"\"{duplicate.Key}\" is used more than once.";
	}
}