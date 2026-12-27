using AwesomeAssertions;
using Bunit;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.JSInterop;

namespace PanoramicData.Blazor.Test;

/// <summary>
/// Tests that <see cref="PDModal"/> keeps a request to show it that comes before its script has loaded, as a quick click
/// on a slow connection does.
/// </summary>
public partial class PDModalTests
{
	/// <summary>Verifies that an early request opens the dialog once its script has loaded, unless it was hidden again.</summary>
	[Theory]
	[InlineData(false, 1)]
	[InlineData(true, 0)]
	public async Task A_request_to_show_before_the_script_loads_is_kept(bool hiddenAgain, int shows)
	{
		var loaded = new TaskCompletionSource();
		var module = new RecordingObject();
		Services.AddSingleton<IJSRuntime>(new SlowRuntime(loaded.Task, module));
		var component = Render<PDModal>();
		await component.InvokeAsync(component.Instance.ShowAsync);
		if (hiddenAgain)
		{
			await component.InvokeAsync(component.Instance.HideAsync);
		}

		module.Calls.Should().BeEmpty();
		await component.InvokeAsync(loaded.SetResult);

		component.WaitForAssertion(() => module.Calls.Should().Contain("initialize"), Patience);
		component.WaitForAssertion(() => module.Calls.Count(call => call == "show").Should().Be(shows), Patience);
	}

	/// <summary>A JS object that hands itself back on initialise and records every call.</summary>
	private sealed class RecordingObject : FakeJsObject
	{
		public List<string> Calls { get; } = [];

		public override ValueTask DisposeAsync() => ValueTask.CompletedTask;

		public override object? Resolve(string identifier, object?[] args)
		{
			Calls.Add(identifier);
			return identifier == "initialize" && args.Length > 0 ? this : null;
		}
	}

	private static async ValueTask<TValue> ImportWhenLoadedAsync<TValue>(Task loaded, IJSObjectReference module, string identifier, object?[]? args, CancellationToken cancellationToken)
	{
		await loaded.WaitAsync(cancellationToken);
		return identifier == "import" && args is { Length: > 0 }
			? (TValue)module
			: throw new InvalidOperationException($"Unexpected JS call '{identifier}'.");
	}

	/// <summary>A runtime whose imports finish only when told to.</summary>
	private sealed class SlowRuntime(Task loaded, IJSObjectReference module) : IJSRuntime
	{
		public ValueTask<TValue> InvokeAsync<TValue>(string identifier, object?[]? args)
			=> ImportWhenLoadedAsync<TValue>(loaded, module, identifier, args, CancellationToken.None);

		public ValueTask<TValue> InvokeAsync<TValue>(string identifier, CancellationToken cancellationToken, object?[]? args)
			=> ImportWhenLoadedAsync<TValue>(loaded, module, identifier, args, cancellationToken);
	}
}
