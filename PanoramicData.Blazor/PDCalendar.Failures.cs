using PanoramicData.Blazor.Helpers;

namespace PanoramicData.Blazor;

/// <summary>
/// Passes failures in the host's own code to its <see cref="ExceptionHandler"/>, and keeps the calendar shown.
/// </summary>
public partial class PDCalendar<TItem>
{
	private readonly HashSet<(string Source, Type Kind)> _knownFailures = [];
	private readonly Queue<Exception> _newFailures = [];

	/// <summary>
	/// Handles an event as <see cref="ComponentBase"/> does, passing a failure to <see cref="ExceptionHandler"/> when
	/// the application gives one.
	/// </summary>
	Task IHandleEvent.HandleEventAsync(EventCallbackWorkItem item, object? arg)
		=> ComponentExceptionGuard.HandleEventAsync(item, arg, ExceptionHandler, StateHasChanged);

	/// <summary>
	/// Asks the host's code for something needed to draw the calendar, using a fallback when it fails.
	/// </summary>
	private T Ask<T>(string source, Func<T> question, T fallback)
	{
		try
		{
			return question();
		}
		catch (Exception ex) when (ExceptionHandler.HasDelegate)
		{
			NoteFailure(source, ex);
			return fallback;
		}
	}

	/// <summary>
	/// Notes a failure to pass on after drawing. Each kind is noted once: a host that draws again when told would never stop.
	/// </summary>
	private void NoteFailure(string source, Exception exception)
	{
		if (_knownFailures.Add((source, exception.GetType())))
		{
			_newFailures.Enqueue(exception);
		}
	}

	private async Task ReportFailuresAsync()
	{
		while (_newFailures.TryDequeue(out var failure))
		{
			await ComponentExceptionGuard.ReportAsync(ExceptionHandler, failure).ConfigureAwait(true);
		}
	}

	private Task OnTemplateFailedAsync(string template, Exception exception)
	{
		NoteFailure(template, exception);
		return ReportFailuresAsync();
	}

	/// <summary>
	/// Lays out the items, leaving out any whose times cannot be read.
	/// </summary>
	private IReadOnlyList<CalendarSegment<TItem>> ReadSegments()
	{
		if (StartSelector is null || EndSelector is null)
		{
			return [];
		}

		var items = ExceptionHandler.HasDelegate ? Items?.Where(HasReadableTimes) : Items;
		return Ask(nameof(Items), () => CalendarLayoutEngine.SplitByDay(items, StartSelector, EndSelector, _dates, Zone), []);
	}

	private bool HasReadableTimes(TItem item)
	{
		return item is not null
			&& Ask(nameof(StartSelector), () => StartSelector!(item) <= DateTimeOffset.MaxValue, false)
			&& Ask(nameof(EndSelector), () => EndSelector!(item) <= DateTimeOffset.MaxValue, false);
	}
}
