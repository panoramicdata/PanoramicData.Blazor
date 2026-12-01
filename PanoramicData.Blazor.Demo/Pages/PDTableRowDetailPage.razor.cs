namespace PanoramicData.Blazor.Demo.Pages;

public partial class PDTableRowDetailPage
{
	private static readonly string[] _months = ["Jan", "Feb", "Mar", "Apr", "May", "Jun", "Jul", "Aug", "Sep", "Oct", "Nov", "Dec"];

	private readonly PageCriteria _pageCriteria = new(1, 10);

	private readonly PersonDataProvider _personDataProvider = new();

	private PDTable<Person> _table = null!;

	private string _lastChange = "Use the arrow in the first column to expand a row.";

	private Task RefreshAsync() => _table.RefreshAsync();

	private void OnRowDetailExpandedChanged(TableRowDetailEventArgs<Person> args)
		=> _lastChange = $"{(args.IsExpanded ? "Expanded" : "Collapsed")} {args.Item.FirstName} {args.Item.LastName}";

	/// <summary>
	/// Made-up monthly figures between 0 and 1000, the same every time for the same person.
	/// </summary>
	private static IEnumerable<(string Month, int Value)> MonthlySales(Person person)
	{
		var random = new Random(person.Id);
		return _months.Select(month => (month, random.Next(100, 1000)));
	}
}
