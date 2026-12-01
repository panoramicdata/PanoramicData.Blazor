namespace PanoramicData.Blazor.Demo.Pages;

public partial class PDTableRowDetailPage
{
	private static readonly string[] _months = ["Jan", "Feb", "Mar", "Apr", "May", "Jun", "Jul", "Aug", "Sep", "Oct", "Nov", "Dec"];

	private readonly PageCriteria _pageCriteria = new(1, 10);

	private readonly PersonDataProvider _personDataProvider = new();

	private PDTable<Person> Table { get; set; } = null!;

	private string _lastChange = "Use the arrow in the first column to expand a row.";

	private Task RefreshAsync() => Table.RefreshAsync();

	private void OnRowDetailExpandedChanged(TableRowDetailEventArgs<Person> args)
		=> _lastChange = $"{(args.IsExpanded ? "Expanded" : "Collapsed")} {args.Item.FirstName} {args.Item.LastName}";

	/// <summary>
	/// Made-up monthly figures between 100 and 999, the same every time for the same person.
	/// </summary>
	private static IEnumerable<(string Month, int Value)> MonthlySales(Person person)
		=> _months.Select((month, index) => (month, 100 + (((person.Id * 37) + (index * index * 71) + (person.Id * index * 13)) % 900)));
}
