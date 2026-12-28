namespace PanoramicData.Blazor;

/// <summary>
/// When a <see cref="PDStudio"/>'s running message shows: only once a run has gone on for a delay, and then for at least a
/// minimum time, however soon the run ends.
/// </summary>
internal sealed class PDStudioRunningMessage : IDisposable
{
	private CancellationTokenSource? _wait;

	private long _shownAt;

	/// <summary>Gets whether the message shows now.</summary>
	internal bool IsShown { get; private set; }

	/// <summary>Shows the message once the delay has passed.</summary>
	/// <param name="delay">How long to wait; zero shows it at once.</param>
	/// <param name="clock">The clock to wait on.</param>
	/// <returns>True once it shows; false when the run ended, or another wait began, first.</returns>
	internal async Task<bool> ShowAfterAsync(TimeSpan delay, TimeProvider clock)
	{
		if (!await WaitAsync(delay, clock))
		{
			return false;
		}

		_shownAt = clock.GetTimestamp();
		IsShown = true;
		return true;
	}

	/// <summary>Hides the message once it has shown for its minimum time; one yet to show never does.</summary>
	/// <param name="minimum">The least time it shows for.</param>
	/// <param name="clock">The clock to wait on.</param>
	/// <returns>True once it is hidden; false when another run began first, and goes on showing it.</returns>
	internal async Task<bool> HideAfterAsync(TimeSpan minimum, TimeProvider clock)
	{
		var remaining = IsShown ? minimum - clock.GetElapsedTime(_shownAt) : TimeSpan.Zero;
		if (!await WaitAsync(remaining, clock))
		{
			return false;
		}

		IsShown = false;
		return true;
	}

	/// <summary>Stops waiting to show or hide the message, leaving it as it is.</summary>
	internal void StopWaiting()
	{
		_wait?.Cancel();
		_wait?.Dispose();
		_wait = null;
	}

	/// <summary>Hides the message now, whatever its minimum time.</summary>
	internal void Reset()
	{
		StopWaiting();
		IsShown = false;
	}

	/// <inheritdoc />
	public void Dispose() => StopWaiting();

	private async Task<bool> WaitAsync(TimeSpan time, TimeProvider clock)
	{
		StopWaiting();
		if (time <= TimeSpan.Zero)
		{
			return true;
		}

		var wait = new CancellationTokenSource();
		_wait = wait;
		try
		{
			await Task.Delay(time, clock, wait.Token);
		}
		catch (OperationCanceledException)
		{
			return false;
		}

		// The time can pass just before it is stopped, with this still queued behind whatever stopped it
		return !wait.IsCancellationRequested;
	}
}
