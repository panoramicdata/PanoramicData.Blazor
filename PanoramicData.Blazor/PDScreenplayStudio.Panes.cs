using PanoramicData.Blazor.Screenplay;

namespace PanoramicData.Blazor;

public partial class PDScreenplayStudio
{
	private ScreenplayPane _pane = ScreenplayPane.Preview;
	private string? _pdf;
	private IReadOnlyList<ScreenplayHistoryEntry> _timeline = [];
	private string? _historyText;
	private long _historyVersion;
	private ScreenplayConvention _editConvention;
	private List<ScreenplayAbbreviationRow> _editRows = [];
	private string? _directionsError;

	private string _houseStyle = string.Empty;

	private IReadOnlyList<string> HouseStyles => Preview?.GetHouseStyles(EditedKey) ?? [];

	// The style chosen, or the script's first when the one chosen is not offered for it, as for another script type
	private string HouseStyle
	{
		get
		{
			var styles = HouseStyles;
			return styles.Contains(_houseStyle) ? _houseStyle : styles.Count > 0 ? styles[0] : string.Empty;
		}
		set => _houseStyle = value;
	}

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

	private async Task PrintPreviewAsync()
	{
		var pdf = await RenderPdfAsync().ConfigureAwait(true);
		_pdf = pdf is null ? null : $"data:application/pdf;base64,{Convert.ToBase64String(pdf)}";
	}

	/// <summary>Shows the preview pane and prints the script shown in it, as its Print preview button does.</summary>
	/// <returns>A task that completes when the preview is shown.</returns>
	public async Task ShowPreviewAsync()
	{
		_pane = ScreenplayPane.Preview;
		await PrintPreviewAsync().ConfigureAwait(true);
		StateHasChanged();
	}

	/// <summary>
	/// Prints the script shown as a PDF through <see cref="Preview"/>, such as for a host's Download PDF. Changes not yet sent to
	/// the host are saved first, so the PDF has the text as written.
	/// </summary>
	/// <returns>The PDF's bytes, or null when the host gave no <see cref="Preview"/>.</returns>
	public Task<byte[]?> RenderPdfAsync() => RenderPdfAsync(null);

	/// <summary>Prints the script shown as a PDF in a house style, as <see cref="RenderPdfAsync()"/> does.</summary>
	/// <param name="houseStyle">The house style; null for the one chosen, or the script's first.</param>
	/// <returns>The PDF's bytes, or null when the host gave no <see cref="Preview"/>.</returns>
	public async Task<byte[]?> RenderPdfAsync(string? houseStyle)
	{
		if (Preview is null)
		{
			return null;
		}

		var text = await GetTextAsync().ConfigureAwait(true);
		return await Preview.RenderPdfAsync(EditedKey, text, houseStyle ?? HouseStyle, CancellationToken.None).ConfigureAwait(true);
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