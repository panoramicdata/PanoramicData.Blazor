namespace PanoramicData.Blazor.Models;

/// <summary>
/// Configuration options for PDStudio component.
/// </summary>
public class PDStudioOptions
{
	/// <summary>
	/// Gets or sets the programming language for the Monaco Editor.
	/// </summary>
	public string Language { get; set; } = "html";

	/// <summary>
	/// Gets or sets the theme for the Monaco Editor.
	/// </summary>
	public string Theme { get; set; } = "light";

	/// <summary>
	/// Gets or sets the splitter sizes: the editor above, the Results and Messages tabs below.
	/// </summary>
	public double[] MainSplitSizes { get; set; } = [75.0, 25.0];

	/// <summary>
	/// Gets or sets whether the Results and Messages tabs, and the host's own, show below the editor. Off, the editor,
	/// or the host's EditorContent, takes the whole height and there is no main split, for a host that shows its output
	/// itself.
	/// </summary>
	public bool ShowOutputPanel { get; set; } = true;

	/// <summary>
	/// No longer used: results are shown on a tab below the editor.
	/// </summary>
	public double[] TopSplitSizes { get; set; } = [50.0, 50.0];

	/// <summary>
	/// Gets or sets whether the Messages tab is shown. Messages are kept while it is hidden.
	/// </summary>
	public bool IsLoggingVisible { get; set; } = true;

	/// <summary>
	/// Gets or sets whether the Results tab is shown, for a host that shows its output somewhere else. Results are
	/// still taken while it is hidden, and the first tab shown is selected instead.
	/// </summary>
	public bool ShowResultsTab { get; set; } = true;

	/// <summary>
	/// Gets or sets the level the Messages tab starts filtered to; Debug and below show everything.
	/// </summary>
	public LogLevel DefaultLogLevel { get; set; } = LogLevel.Debug;

	/// <summary>
	/// Gets or sets whether to show the menu toolbar.
	/// </summary>
	public bool ShowMenu { get; set; } = true;

	/// <summary>
	/// Gets or sets whether to show the execution toolbar.
	/// </summary>
	public bool ShowToolbar { get; set; } = true;

	/// <summary>
	/// Gets or sets whether to show the status bar in results panel.
	/// </summary>
	public bool ShowStatusBar { get; set; } = true;

	/// <summary>
	/// Gets or sets whether editing is enabled during code execution.
	/// When false, a spinner overlay blocks interaction with Monaco Editor.
	/// </summary>
	public bool IsEditingEnabledDuringExecution { get; set; } = true;

	/// <summary>
	/// Gets or sets the execution timeout in seconds. Default is 30 seconds.
	/// Set to 0 or negative value to disable timeout.
	/// </summary>
	public int ExecutionTimeoutSeconds { get; set; } = 30;

	/// <summary>
	/// Gets or sets the size of the toolbar's buttons.
	/// </summary>
	public ButtonSizes ButtonSize { get; set; } = ButtonSizes.Small;

	/// <summary>
	/// Gets or sets the CSS class on each toolbar button's text, which sets the gap after its icon.
	/// </summary>
	public string ButtonTextCssClass { get; set; } = "ps-2";

	/// <summary>
	/// Gets or sets the Execute button's text.
	/// </summary>
	public string ExecuteButtonText { get; set; } = "Execute";

	/// <summary>
	/// Gets or sets the Execute button's CSS class.
	/// </summary>
	public string ExecuteButtonCssClass { get; set; } = "btn-success";

	/// <summary>
	/// Gets or sets Cancel's text, which the Execute button shows while code runs, or the Cancel button when
	/// <see cref="ShowCancelButton"/> is set.
	/// </summary>
	public string CancelButtonText { get; set; } = "Cancel";

	/// <summary>
	/// Gets or sets Cancel's CSS class, as for <see cref="CancelButtonText"/>.
	/// </summary>
	public string CancelButtonCssClass { get; set; } = "btn-danger";

	/// <summary>
	/// Gets or sets whether Cancel is a button of its own, after Execute and enabled only while code runs, so the
	/// toolbar keeps its shape; false makes Execute turn into Cancel while code runs.
	/// </summary>
	public bool ShowCancelButton { get; set; }

	/// <summary>
	/// Gets or sets the height in pixels of the bar between the editor and the output, which is dragged to resize them.
	/// </summary>
	public int GutterSize { get; set; } = 4;

	/// <summary>
	/// Gets or sets the tooltip, and the label a screen reader reads, on the left panel's edge when
	/// <see cref="PDStudio.LeftPanelResizable"/> is true.
	/// </summary>
	public string LeftPanelResizeToolTip { get; set; } = "Drag to resize the panel, or double-click to give it its usual width";

	/// <summary>
	/// Gets or sets the tooltip on the bar between the editor and the tabs, wherever the bar is. It is shown when the host
	/// handles <see cref="PDStudio.MainSplitSizesChanged"/>, as only then can the bar be double-clicked back to its usual
	/// sizes.
	/// </summary>
	public string MainSplitResizeToolTip { get; set; } = "Drag to resize the editor and the tabs, or double-click to give them their usual sizes";

	/// <summary>
	/// Gets or sets an icon shown before the Results tab's title, such as "fas fa-table"; null for none.
	/// </summary>
	public string? ResultsTabIconCssClass { get; set; }

	/// <summary>
	/// Gets or sets an icon shown before the Messages tab's title, such as "fas fa-list"; null for none.
	/// </summary>
	public string? MessagesTabIconCssClass { get; set; }

	/// <summary>
	/// Gets or sets whether the New button is shown, for example false when the host has its own File menu.
	/// </summary>
	public bool ShowNewButton { get; set; } = true;

	/// <summary>
	/// Gets or sets the New button's text.
	/// </summary>
	public string NewButtonText { get; set; } = "New";

	/// <summary>
	/// Gets or sets the New button's CSS class.
	/// </summary>
	public string NewButtonCssClass { get; set; } = "btn-secondary";

	/// <summary>
	/// Gets or sets the Examples menu's text.
	/// </summary>
	public string ExamplesButtonText { get; set; } = "Examples";

	/// <summary>
	/// Gets or sets the Examples menu's CSS class.
	/// </summary>
	public string ExamplesButtonCssClass { get; set; } = "btn-secondary";

	/// <summary>
	/// Gets or sets the CSS for the results document, replacing the built-in styles, which are dark when
	/// <see cref="Theme"/> contains "dark". The results are shown in a sandboxed frame the page's styles never reach.
	/// </summary>
	public string? ResultsStyleSheet { get; set; }

	/// <summary>Gets or sets the Execute button's icon.</summary>
	public string ExecuteButtonIconCssClass { get; set; } = "fas fa-play";

	/// <summary>Gets or sets the Execute button's tooltip; null uses its text. The shortcut is added either way.</summary>
	public string? ExecuteButtonToolTip { get; set; }

	/// <summary>Gets or sets Cancel's icon, as for <see cref="CancelButtonText"/>.</summary>
	public string CancelButtonIconCssClass { get; set; } = "fas fa-stop";

	/// <summary>Gets or sets the New button's icon.</summary>
	public string NewButtonIconCssClass { get; set; } = "fas fa-file";

	/// <summary>Gets or sets the Examples menu's icon.</summary>
	public string ExamplesButtonIconCssClass { get; set; } = "fas fa-book-open";

	/// <summary>Gets or sets the Results tab's title.</summary>
	public string ResultsTabTitle { get; set; } = "Results";

	/// <summary>Gets or sets the Results tab's tooltip; null for none.</summary>
	public string? ResultsTabToolTip { get; set; }

	/// <summary>Gets or sets the Messages tab's title.</summary>
	public string MessagesTabTitle { get; set; } = "Messages";

	/// <summary>Gets or sets the Messages tab's tooltip; null for none.</summary>
	public string? MessagesTabToolTip { get; set; }

	/// <summary>Gets or sets whether the Messages tab comes after the host's own tabs, rather than before them.</summary>
	public bool MessagesTabLast { get; set; }

	/// <summary>
	/// Gets or sets classes added to the Messages tab's level list and filter box, such as "border" where a host's theme
	/// draws form controls without one; null for none.
	/// </summary>
	public string? MessagesFilterCssClass { get; set; }

	/// <summary>
	/// Gets or sets whether the Messages tab's count shows only the latest run's problems, those written since it started:
	/// none while none is a warning or an error, "1 warning" or "N warnings" while there are warnings and no errors, and
	/// "1 error" or "N errors" once there are errors. A clean run after a failed one takes the count away, as the result
	/// dot turns green, while the lines stay until Clear; before any run, and after Clear, every line counts. Off, the
	/// default, it counts every message.
	/// </summary>
	public bool MessagesBadgeCountsProblemsOnly { get; set; }

	/// <summary>
	/// Gets or sets the Messages tab count's tooltip, with <see cref="MessagesBadgeCountsProblemsOnly"/>: a format given what
	/// it counts, such as "1 error and 2 warnings".
	/// </summary>
	public string MessagesProblemsToolTip { get; set; } = "Warnings and errors since the last run started: {0}";

	/// <summary>Gets or sets the text shown in the results before anything has run.</summary>
	public string ResultsPlaceholderText { get; set; } = "Execute code to see results here";

	/// <summary>
	/// Gets or sets the text shown in the results while code runs and has returned nothing yet, such as "Running the query";
	/// null, the default, keeps <see cref="ResultsPlaceholderText"/>.
	/// </summary>
	public string? ResultsRunningText { get; set; }

	/// <summary>
	/// Gets or sets how long, in milliseconds, code runs before the studio shows that it is running, such as 300, so that a
	/// quick run does not flash its running message: until then the previous results and status stay, and a run that ends
	/// sooner goes straight from them to its own. Cancel works at once. 0, the default, shows the message at once. A host's
	/// own tab keeps the same time with <see cref="PDStudio.IsRunningMessageShown"/>.
	/// </summary>
	public int RunningMessageDelayMs { get; set; }

	/// <summary>
	/// Gets or sets how long, in milliseconds, the running message stays once it shows, such as 500, even when the run ends
	/// sooner: its results show after that. 0, the default, lets the results show as soon as they arrive.
	/// </summary>
	public int RunningMessageMinimumMs { get; set; }

	/// <summary>
	/// Gets or sets whether the results grid draws only the rows in view, and a few either side, rather than every row, so a
	/// large result shows quickly, including on switching back to its document. Rows are then one line high, and selecting
	/// text copies only the rows drawn. Off, the default, draws every row.
	/// </summary>
	public bool VirtualizeResultRows { get; set; }

	/// <summary>Gets or sets how many messages are kept; the oldest are dropped first.</summary>
	public int MaxMessages { get; set; } = 1000;

	/// <summary>
	/// Gets or sets the highest level at which a Messages line is written to the server log, where the studio writes each
	/// one as well: a line above it is written at this level instead, such as a run's error line at Information where
	/// errors in the log raise alerts. The Messages tab, its level filter and its count still take each line's own level,
	/// and the studio's own failures keep theirs. Null, the default, writes each line at its own level.
	/// </summary>
	public LogLevel? MessagesServerLogMaxLevel { get; set; }

	/// <summary>Gets or sets the document strip's + button's tooltip.</summary>
	public string NewDocumentToolTip { get; set; } = "New Tab";

	/// <summary>Gets or sets a document tab's close button's tooltip.</summary>
	public string CloseDocumentToolTip { get; set; } = "Close";

	/// <summary>Gets or sets what a document tab's unsaved dot says.</summary>
	public string UnsavedDocumentToolTip { get; set; } = "Unsaved changes";

	/// <summary>Gets or sets the tooltip of the arrow that scrolls the document strip back.</summary>
	public string ScrollDocumentsBackToolTip { get; set; } = "Earlier tabs";

	/// <summary>Gets or sets the tooltip of the arrow that scrolls the document strip forward.</summary>
	public string ScrollDocumentsForwardToolTip { get; set; } = "Later tabs";

	/// <summary>Gets or sets what an untitled document's title says it can do.</summary>
	public string RenameDocumentToolTip { get; set; } = "Double-click to rename";

	/// <summary>
	/// Gets or sets how the document tabs look: Underline, the default, or Filled, where the strip is shaded and the chosen
	/// tab takes the editor's colour. Each look's colours are CSS settings on the strip.
	/// </summary>
	public PDStudioDocumentTabStyle DocumentTabStyle { get; set; } = PDStudioDocumentTabStyle.Underline;

	/// <summary>
	/// Gets or sets whether a button at the document strip's end lists every open tab, to choose one from; off by default.
	/// </summary>
	public bool ShowDocumentList { get; set; }

	/// <summary>Gets or sets the tooltip of the button that lists every open tab, and the list's label.</summary>
	public string DocumentListToolTip { get; set; } = "All open tabs";

	/// <summary>
	/// Gets or sets whether the running document is marked beyond its own tab: the overflow arrow on the side it is hidden,
	/// and its entry in the open tabs list, show its pulse; off by default.
	/// </summary>
	public bool ShowRunningOnArrowsAndList { get; set; }

	/// <summary>
	/// Gets or sets an overflow arrow's tooltip while the running document is hidden on its side, with
	/// <see cref="ShowRunningOnArrowsAndList"/>: a format given the arrow's own tooltip and the running document's title.
	/// </summary>
	public string HiddenRunningDocumentToolTip { get; set; } = "{0}. Running: {1}";

	/// <summary>
	/// Gets or sets the tooltip of the running document's entry in the open tabs list, and what a screen reader reads after
	/// its title, with <see cref="ShowRunningOnArrowsAndList"/>.
	/// </summary>
	public string RunningDocumentText { get; set; } = "Running";

	/// <summary>Gets or sets the icon of the lock after a read-only document's title.</summary>
	public string ReadOnlyDocumentIconCssClass { get; set; } = "fas fa-lock";

	/// <summary>
	/// Gets or sets what a screen reader reads after a read-only document's title, as its lock is hidden from screen readers.
	/// </summary>
	public string ReadOnlyDocumentText { get; set; } = "Read-only";

	/// <summary>
	/// Gets or sets Execute's tooltip on a document while another runs, a format given the running document's title, as
	/// only one document runs at a time.
	/// </summary>
	public string RunningElsewhereToolTip { get; set; } = "{0} is running";

	/// <summary>
	/// Gets or sets Cancel's tooltip on a document while another runs, a format given the running document's title, as
	/// Cancel there stops that run.
	/// </summary>
	public string StopRunningElsewhereToolTip { get; set; } = "Stop {0}";

	/// <summary>
	/// Gets or sets the status bar's tooltip while another document runs, a format given the running document's title;
	/// clicking the status bar then shows that document.
	/// </summary>
	public string GoToRunningDocumentToolTip { get; set; } = "Go to {0}";

	/// <summary>Gets or sets the tooltip of a document's result dot after a run that succeeded.</summary>
	public string LastRunSucceededToolTip { get; set; } = "Last run succeeded";

	/// <summary>Gets or sets the tooltip of a document's result dot after a run that failed.</summary>
	public string LastRunFailedToolTip { get; set; } = "Last run failed";

	/// <summary>Gets or sets the tooltip of a document's result dot after a run that was stopped.</summary>
	public string LastRunStoppedToolTip { get; set; } = "Last run stopped";

	/// <summary>
	/// Gets or sets the tooltip of a result dot whose document has changed since that run, a format given the dot's own
	/// tooltip.
	/// </summary>
	public string ChangedSinceLastRunToolTip { get; set; } = "{0}, before your latest changes";

	/// <summary>
	/// Gets or sets custom properties for extensibility.
	/// </summary>
	public Dictionary<string, object> CustomProperties { get; set; } = [];
}