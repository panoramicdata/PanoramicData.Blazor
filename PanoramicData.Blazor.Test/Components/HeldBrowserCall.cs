using Bunit;
using Microsoft.JSInterop.Infrastructure;

namespace PanoramicData.Blazor.Test.Components;

/// <summary>
/// A browser call held until the test releases it, with no time limit: a call held by bUnit's own handlers fails after
/// <see cref="BunitContext.DefaultWaitTimeout"/> (1 second), which a busy CI runner can pass before the release.
/// </summary>
/// <typeparam name="TResult">The call's result type: <see cref="IJSVoidResult"/> for a call with none.</typeparam>
internal sealed class HeldBrowserCall<TResult> : JSRuntimeInvocationHandlerBase<TResult>
{
	private readonly TaskCompletionSource<TResult> _released = new(TaskCreationOptions.RunContinuationsAsynchronously);
	private volatile bool _isMade;

	internal HeldBrowserCall(string identifier)
		: base(invocation => invocation.Identifier == identifier, isCatchAllHandler: false)
	{
	}

	/// <inheritdoc />
	public override bool IsVoidResultHandler => typeof(TResult) == typeof(IJSVoidResult);

	/// <summary>Whether the call has been made and is waiting.</summary>
	internal bool IsMade => _isMade;

	/// <summary>Lets this call, and any made after it, through with no result.</summary>
	internal void Release() => _released.TrySetResult(default!);

	/// <summary>Lets this call, and any made after it, through with the result given.</summary>
	/// <param name="result">The result the calls receive.</param>
	internal void Release(TResult result) => _released.TrySetResult(result);

	/// <inheritdoc />
	protected override Task<TResult> HandleAsync(JSRuntimeInvocation invocation)
	{
		_isMade = true;
		return _released.Task;
	}
}

/// <summary>Holds browser calls on a page or module interop with <see cref="HeldBrowserCall{TResult}"/>.</summary>
internal static class HeldBrowserCalls
{
	/// <summary>Holds every call to the void browser function with this name until released.</summary>
	/// <param name="interop">The page's or a module's interop.</param>
	/// <param name="identifier">The name of the browser function.</param>
	internal static HeldBrowserCall<IJSVoidResult> HoldVoid(this BunitJSInterop interop, string identifier)
		=> interop.Hold<IJSVoidResult>(identifier);

	/// <summary>Holds every call to the browser function with this name until released.</summary>
	/// <typeparam name="TResult">The function's result type.</typeparam>
	/// <param name="interop">The page's or a module's interop.</param>
	/// <param name="identifier">The name of the browser function.</param>
	internal static HeldBrowserCall<TResult> Hold<TResult>(this BunitJSInterop interop, string identifier)
	{
		var held = new HeldBrowserCall<TResult>(identifier);
		interop.AddInvocationHandler(held);
		return held;
	}
}
