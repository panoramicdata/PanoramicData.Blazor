namespace PanoramicData.Blazor;

/// <summary>
/// Shows a part of a calendar without its template when the template fails, and tries the template again each time the
/// calendar is drawn.
/// </summary>
public sealed class PDCalendarItemBoundary : ErrorBoundary
{
	private Exception? _failure;

	/// <summary>Gets or sets what is told of a failure, once the part has been drawn without its template.</summary>
	[Parameter] public Func<Exception, Task>? Failed { get; set; }

	/// <inheritdoc />
	protected override Task OnErrorAsync(Exception exception)
	{
		_failure = exception;
		return Task.CompletedTask;
	}

	/// <inheritdoc />
	protected override void OnParametersSet()
	{
		if (CurrentException is not null)
		{
			Recover();
		}

		base.OnParametersSet();
	}

	/// <inheritdoc />
	protected override async Task OnAfterRenderAsync(bool firstRender)
	{
		if (_failure is { } failure && Failed is not null)
		{
			_failure = null;
			await Failed(failure).ConfigureAwait(true);
		}
	}
}
