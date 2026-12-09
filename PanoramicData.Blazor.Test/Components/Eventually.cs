namespace PanoramicData.Blazor.Test.Components;

/// <summary>
/// Waits for something that happens without a render, such as a browser call made after an awaited one: bUnit's
/// WaitForAssertion checks again only when the component renders, so on a slow machine it checks once and times out.
/// </summary>
internal static class Eventually
{
	private static readonly TimeSpan _timeout = TimeSpan.FromSeconds(10);

	/// <summary>Checks the assertion until it passes, failing with its own message once the time is up.</summary>
	/// <param name="assertion">The assertion, which throws until what it checks has happened.</param>
	internal static async Task HoldsAsync(Action assertion)
	{
		var deadline = DateTime.UtcNow + _timeout;
		while (true)
		{
			try
			{
				assertion();
				return;
			}
			catch (Exception) when (DateTime.UtcNow < deadline)
			{
				await Task.Delay(20, TestContext.Current.CancellationToken);
			}
		}
	}
}
