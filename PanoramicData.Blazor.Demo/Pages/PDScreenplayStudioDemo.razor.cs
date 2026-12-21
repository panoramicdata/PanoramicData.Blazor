using PanoramicData.Blazor.Demo.Services;

namespace PanoramicData.Blazor.Demo.Pages;

public partial class PDScreenplayStudioDemo
{
	private DemoScreenplayService Service { get; } = new();

	private static IReadOnlyList<PDStudioDocument> Documents { get; } =
	[
		new(DemoScreenplays.LighthouseKey, "The Last Keeper.fountain"),
		new(DemoScreenplays.BlankKey, "Untitled.fountain")
	];

	private string? ChosenKey { get; set; } = DemoScreenplays.LighthouseKey;

	private bool Phone { get; set; }

	private void AnotherWriterTypes() => Service.AnotherWriterTypes(ChosenKey ?? DemoScreenplays.LighthouseKey);

	private void ConflictOnNextSave() => Service.ConflictOnNextSave();
}