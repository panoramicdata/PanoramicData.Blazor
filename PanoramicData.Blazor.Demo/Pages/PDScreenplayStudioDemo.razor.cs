using PanoramicData.Blazor.Demo.Services;

namespace PanoramicData.Blazor.Demo.Pages;

public partial class PDScreenplayStudioDemo
{
	private int _created;

	private DemoScreenplayService Service { get; } = new();

	private static List<MenuItem> FileMenuItems { get; } =
	[
		new() { Key = "new", Text = "New", IconCssClass = "fas fa-fw fa-file" },
		new() { Key = "close", Text = "Close tab", IconCssClass = "fas fa-fw fa-xmark" }
	];

	// The host owns the open scripts, and so their tabs' titles and unsaved marks
	private List<PDStudioDocument> Documents { get; set; } =
	[
		new(DemoScreenplays.LighthouseKey, "The Last Keeper.fountain"),
		new(DemoScreenplays.BlankKey, "Untitled.fountain")
	];

	private string? ChosenKey { get; set; } = DemoScreenplays.LighthouseKey;

	private bool Phone { get; set; }

	private void AnotherWriterTypes() => Service.AnotherWriterTypes(ChosenKey ?? DemoScreenplays.LighthouseKey);

	private void ConflictOnNextSave() => Service.ConflictOnNextSave();

	private void FailOnNextSave() => Service.FailOnNextSave();

	private void AddDocument()
	{
		_created++;
		var key = $"new-{_created}";
		Service.AddScript(key);
		Documents = [.. Documents, new PDStudioDocument(key, $"Script {_created}.fountain") { IsUntitled = true }];
		ChosenKey = key;
	}

	private void CloseDocument(string key)
	{
		Documents = [.. Documents.Where(document => document.Key != key)];
		ChosenKey = Documents.Count > 0 ? Documents[0].Key : null;
	}

	private Task OnFileMenuClick(string key)
	{
		if (key == "new")
		{
			AddDocument();
		}
		else if (ChosenKey is not null)
		{
			CloseDocument(ChosenKey);
		}

		return Task.CompletedTask;
	}

	// A save the host failed leaves the tab marked unsaved until a later one succeeds
	private void OnSaveState(ScreenplaySaveEventArgs report)
		=> Documents = [.. Documents.Select(document => document.Key == report.Key ? document with { IsUnsaved = report.State == ScreenplaySaveState.Failed } : document)];
}