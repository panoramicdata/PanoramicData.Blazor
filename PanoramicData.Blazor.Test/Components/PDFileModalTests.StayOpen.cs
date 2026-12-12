using AwesomeAssertions;
using Bunit;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.JSInterop.Infrastructure;
using PanoramicData.Blazor.Models;

namespace PanoramicData.Blazor.Test;

/// <summary>
/// A host that asks several questions in turn keeping the dialog open between them with StayOpen, so each is asked in the
/// open dialog rather than closing it and showing it again.
/// </summary>
public partial class PDFileModalTests
{
	private const string DialogModulePath = "./_content/PanoramicData.Blazor/PDModal.razor.js";
	private const string FileModalModulePath = "./_content/PanoramicData.Blazor/PDFileModal.razor.js";

	private IRenderedComponent<PDFileModal>? _keptOpen;

	// As a host asking several questions in turn: each answer keepOpen accepts keeps the dialog open
	private IRenderedComponent<PDFileModal> RenderKeptOpen(
		Func<string, bool> keepOpen,
		Action<ComponentParameterCollectionBuilder<PDFileModal>>? configure = null,
		FileProvider? provider = null)
	{
		_keptOpen = Render<PDFileModal>(parameters =>
		{
			parameters
				.Add(p => p.DataProvider, provider ?? new FileProvider())
				.Add(p => p.CloseOnEscape, false)
				.Add(p => p.ModalHidden, result =>
				{
					_results.Add(result);
					if (keepOpen(result))
					{
						_keptOpen!.Instance.StayOpen();
					}
				});
			configure?.Invoke(parameters);
		});
		return _keptOpen;
	}

	// The dialog's own Bootstrap modal, rendered with Escape off unlike the overwrite question's
	private ShowsAndHides SetupDialog()
	{
		var dialog = new ShowsAndHides();
		JSInterop.SetupModule(DialogModulePath).SetupModule("initialize", IsEscapeOff).AddInvocationHandler(dialog);
		return dialog;
	}

	private static bool IsEscapeOff(JSRuntimeInvocation invocation)
		=> invocation.Arguments[1] is { } options && options.GetType().GetProperty("keyboard")?.GetValue(options) is false;

	private static int FocusCalls(BunitJSModuleInterop module)
		=> module.Invocations.Count(i => i.Identifier == "focusFilename");

	private static async Task AskAsync(IRenderedComponent<PDFileModal> component, string initialFilename)
	{
		await component.InvokeAsync(() => component.Instance.ShowSaveAsAsync(initialFilename));
		component.WaitForAssertion(() => Row(component, "/readme.txt"), Patience);
	}

	// Asks the first question and saves it, which the host keeps open or not
	private static async Task AskAndSaveFirstAsync(IRenderedComponent<PDFileModal> component)
	{
		await AskAsync(component, "/first.md");
		await OkButton(component).ClickAsync(new());
	}

	/// <summary>Verifies that, unless the host keeps it open, each answer closes the dialog and the next question shows it
	/// again, leaving the keyboard alone, as before; StayOpen outside a ModalHidden handler does nothing.</summary>
	[Fact]
	public async Task Without_StayOpen_each_answer_closes_the_dialog_as_before()
	{
		var dialog = SetupDialog();
		var focus = JSInterop.SetupModule(FileModalModulePath);
		var component = RenderKeptOpen(_ => false);
		await component.InvokeAsync(component.Instance.StayOpen);

		await AskAndSaveFirstAsync(component);
		await component.InvokeAsync(component.Instance.StayOpen);
		await AskAsync(component, "/second.md");

		_results.Should().Equal("/first.md");
		dialog.Calls.Should().Equal("show", "hide", "show");
		FocusCalls(focus).Should().Be(0);
	}

	/// <summary>Verifies that an answer kept open asks the next question in the open dialog, not shown again, with the
	/// title and Cancel texts set on the instance just before, the new name, and the keyboard in the file name box.</summary>
	[Fact]
	public async Task An_answer_kept_open_asks_the_next_question_in_the_open_dialog()
	{
		var dialog = SetupDialog();
		var focus = JSInterop.SetupModule(FileModalModulePath);
		var component = RenderKeptOpen(_ => true);
		await AskAndSaveFirstAsync(component);

		await component.InvokeAsync(() =>
		{
			var modal = component.Instance;
			SetOnInstance(modal, nameof(PDFileModal.SaveTitle), "Save 2 of 3");
			SetOnInstance(modal, nameof(PDFileModal.CancelButtonText), "Skip");
			SetOnInstance(modal, nameof(PDFileModal.CancelAllButtonText), "Skip All");
			return modal.ShowSaveAsAsync("/second.md");
		});

		dialog.Calls.Should().Equal("show");
		component.Find(".modal-title").TextContent.Should().Be("Save 2 of 3");
		FooterButton(component, "Cancel").TextContent.Trim().Should().Be("Skip");
		CancelAllItem(component).ClassList.Should().NotContain("pd-hidden");
		FooterButton(component, "CancelAll").TextContent.Trim().Should().Be("Skip All");
		FilenameBox(component).GetAttribute("value").Should().Be("second.md");
		OkButton(component).HasAttribute("disabled").Should().BeFalse();
		focus.VerifyInvoke("focusFilename").Arguments[0].Should().Be(component.Instance.Modal.Id);

		await OkButton(component).ClickAsync(new());
		_results.Should().Equal("/first.md", "/second.md");
	}

	/// <summary>Verifies that a question answered and kept open gives no second answer while the dialog waits for the
	/// host's next question.</summary>
	[Fact]
	public async Task An_answer_kept_open_is_not_given_twice_before_the_next_question()
	{
		var dialog = SetupDialog();
		var component = RenderKeptOpen(_ => true);
		await AskAndSaveFirstAsync(component);

		await OkButton(component).ClickAsync(new());
		await FooterButton(component, "Cancel").ClickAsync(new MouseEventArgs());

		_results.Should().Equal("/first.md");
		dialog.Calls.Should().Equal("show");
	}

	/// <summary>Verifies that a question asked in the open dialog without a name does not offer the last answer's.</summary>
	[Fact]
	public async Task A_question_asked_in_place_without_a_name_starts_empty()
	{
		var component = RenderKeptOpen(_ => true);
		await AskAndSaveFirstAsync(component);

		await component.InvokeAsync(() => component.Instance.ShowSaveAsAsync());

		FilenameBox(component).GetAttribute("value").Should().BeNullOrEmpty();
		OkButton(component).HasAttribute("disabled").Should().BeTrue();
	}

	/// <summary>Verifies that a question asked in the open dialog lists its folder afresh, with a file the host has just
	/// saved, and in its own pattern, though the folder is the one showing.</summary>
	[Fact]
	public async Task A_question_asked_in_place_lists_its_folder_afresh_in_its_pattern()
	{
		var provider = new FileProvider();
		var component = RenderKeptOpen(_ => true, provider: provider);
		await AskAndSaveFirstAsync(component);
		provider.Add(new() { Path = "/first.md", Name = "first.md", EntryType = FileExplorerItemType.File, FileSize = 5 });

		await component.InvokeAsync(() => component.Instance.ShowSaveAsAsync("/second.md", "*.md"));

		component.WaitForAssertion(() => Row(component, "/first.md"), Patience);
		component.FindAll("tr[id='/readme.txt']").Should().BeEmpty();
	}

	/// <summary>Verifies that a question asked while ModalHidden is still being handled, before the dialog has rendered
	/// its new pattern, lists the folder in that pattern.</summary>
	[Fact]
	public async Task A_question_asked_while_handling_the_answer_lists_the_folder_in_its_pattern()
	{
		Task? next = null;
		IRenderedComponent<PDFileModal>? component = null;
		component = Render<PDFileModal>(parameters => parameters
			.Add(p => p.DataProvider, new FileProvider())
			.Add(p => p.ModalHidden, _ =>
			{
				component!.Instance.StayOpen();
				next = component.Instance.ShowSaveAsAsync("/second.md", "*.md");
			}));
		await AskAsync(component, "/first.md");

		await OkButton(component).ClickAsync(new());

		component.WaitForAssertion(() => component.FindAll("tr[id='/readme.txt']").Should().BeEmpty(), Patience);
		await next!.WaitAsync(Patience, Xunit.TestContext.Current.CancellationToken);
	}

	/// <summary>Verifies that declining to overwrite, from a question asked in the open dialog, returns to it with the
	/// keyboard in the file name box once Bootstrap has shown it again.</summary>
	[Fact]
	public async Task Declining_to_overwrite_in_the_open_dialog_returns_to_it_with_the_keyboard_in_the_name()
	{
		var dialog = SetupDialog();
		var focus = JSInterop.SetupModule(FileModalModulePath);
		var component = RenderKeptOpen(_ => true);
		await AskAndSaveFirstAsync(component);
		await component.InvokeAsync(() => component.Instance.ShowSaveAsAsync("/readme.txt"));

		var save = OkButton(component).ClickAsync(new());
		await ConfirmButton(component, "No").ClickAsync(new());
		await save;
		await component.InvokeAsync(component.Instance.Modal.OnModalShown);

		_results.Should().Equal("/first.md");
		dialog.Calls.Should().Equal("show", "hide", "show");
		FocusCalls(focus).Should().Be(2);
	}

	/// <summary>Verifies that agreeing to overwrite, from a question asked in the open dialog, returns to it, kept open
	/// for the next question.</summary>
	[Fact]
	public async Task Agreeing_to_overwrite_in_the_open_dialog_keeps_it_open_for_the_next_question()
	{
		var dialog = SetupDialog();
		var component = RenderKeptOpen(_ => true);
		await AskAndSaveFirstAsync(component);
		await component.InvokeAsync(() => component.Instance.ShowSaveAsAsync("/readme.txt"));

		var save = OkButton(component).ClickAsync(new());
		await ConfirmButton(component, "Yes").ClickAsync(new());
		await save;
		await component.InvokeAsync(() => component.Instance.ShowSaveAsAsync("/third.md"));

		_results.Should().Equal("/first.md", "/readme.txt");
		dialog.Calls.Should().Equal("show", "hide", "show");
	}

	/// <summary>Verifies that a refusal set on the instance still shows in the open dialog, keeping it on that question,
	/// and that the next question asked there clears it.</summary>
	[Fact]
	public async Task A_refusal_still_shows_in_the_open_dialog_and_the_next_question_clears_it()
	{
		var dialog = SetupDialog();
		var component = RenderKeptOpen(_ => true);
		await AskAndSaveFirstAsync(component);
		await component.InvokeAsync(() =>
		{
			SetOnInstance(component.Instance, nameof(PDFileModal.SaveAsRefusal), (Func<string, string?>)RefuseReadme);
			return component.Instance.ShowSaveAsAsync("/readme.txt");
		});

		await OkButton(component).ClickAsync(new());
		Refusal(component)!.TextContent.Should().Be(OpenElsewhere);
		await FooterButton(component, "Cancel").ClickAsync(new MouseEventArgs());
		await component.InvokeAsync(() => component.Instance.ShowSaveAsAsync("/other.md"));

		Refusal(component).Should().BeNull();
		_results.Should().Equal("/first.md", string.Empty);
		dialog.Calls.Should().Equal("show");
	}

	/// <summary>Verifies that an answer the host does not keep open, such as Skip All, closes a dialog it kept open for
	/// the answer before.</summary>
	[Fact]
	public async Task An_answer_not_kept_open_closes_the_dialog_kept_open_before()
	{
		var dialog = SetupDialog();
		var component = RenderKeptOpen(
			result => result != PDFileModal.CancelAllResult,
			p => p.Add(x => x.CancelAllButtonText, "Skip All"));
		await AskAndSaveFirstAsync(component);
		await component.InvokeAsync(() => component.Instance.ShowSaveAsAsync("/second.md"));

		await FooterButton(component, "CancelAll").ClickAsync(new MouseEventArgs());

		_results.Should().Equal("/first.md", PDFileModal.CancelAllResult);
		dialog.Calls.Should().Equal("show", "hide");
	}

	/// <summary>Verifies that a dialog closed between questions, by Escape say, is shown again for the next.</summary>
	[Fact]
	public async Task A_dialog_closed_between_questions_shows_again_for_the_next()
	{
		var dialog = SetupDialog();
		var focus = JSInterop.SetupModule(FileModalModulePath);
		var component = RenderKeptOpen(_ => true);
		await AskAndSaveFirstAsync(component);

		await component.InvokeAsync(component.Instance.Modal.OnModalHidden);
		await AskAsync(component, "/second.md");

		dialog.Calls.Should().Equal("show", "show");
		FocusCalls(focus).Should().Be(0);
	}

	/// <summary>Verifies that an Open question can be asked in the open dialog, in Open mode and its pattern.</summary>
	[Fact]
	public async Task An_open_question_can_be_asked_in_the_open_dialog()
	{
		var dialog = SetupDialog();
		var component = RenderKeptOpen(_ => true);
		await AskAndSaveFirstAsync(component);

		await component.InvokeAsync(() => component.Instance.ShowOpenAsync(false, "*.md"));

		dialog.Calls.Should().Equal("show");
		component.Find(".modal-title").TextContent.Should().Be("File Open");
		OkButton(component).TextContent.Trim().Should().Be("Open");
		FilenameBox(component).ClassList.Should().Contain("d-none");
		component.WaitForAssertion(() => component.FindAll("tr[id='/readme.txt']").Should().BeEmpty(), Patience);
	}

	/// <summary>Verifies that a question awaited after the dialog was kept open closes it, as the methods that wait for the
	/// user always do, so the question after that shows it again.</summary>
	[Theory]
	[InlineData(false)]
	[InlineData(true)]
	public async Task A_question_awaited_after_keeping_the_dialog_open_closes_it(bool open)
	{
		var dialog = SetupDialog();
		var component = RenderKeptOpen(_ => true);
		await AskAndSaveFirstAsync(component);

		var answer = component.InvokeAsync(() => open
			? component.Instance.ShowOpenAndWaitResultAsync()
			: component.Instance.ShowSaveAsAndWaitResultAsync("/second.md"));
		await FooterButton(component, "Cancel").ClickAsync(new MouseEventArgs());
		(await answer.WaitAsync(Patience, Xunit.TestContext.Current.CancellationToken)).Should().BeEmpty();
		await AskAsync(component, "/third.md");

		dialog.Calls.Should().Equal("show", "show", "hide", "show");
	}

	/// <summary>Verifies that a ModalHidden handler that fails after StayOpen still closes the dialog, and the next
	/// question shows it again.</summary>
	[Fact]
	public async Task A_failing_handler_closes_the_dialog_even_after_StayOpen()
	{
		var dialog = SetupDialog();
		IRenderedComponent<PDFileModal>? component = null;
		component = Render<PDFileModal>(parameters => parameters
			.Add(p => p.DataProvider, new FileProvider())
			.Add(p => p.CloseOnEscape, false)
			.Add(p => p.ModalHidden, _ =>
			{
				component!.Instance.StayOpen();
				throw new InvalidOperationException("The host could not save.");
			}));

		await AskAndSaveFirstAsync(component);
		await AskAsync(component, "/second.md");

		dialog.Calls.Should().Equal("show", "hide", "show");
	}

	/// <summary>Records in order each show and hide a Bootstrap modal is given, which bUnit's own record groups by name.</summary>
	private sealed class ShowsAndHides : JSRuntimeInvocationHandlerBase<IJSVoidResult>
	{
		internal ShowsAndHides()
			: base(invocation => invocation.Identifier is "show" or "hide", isCatchAllHandler: false)
		{
		}

		internal List<string> Calls { get; } = [];

		/// <inheritdoc />
		public override bool IsVoidResultHandler => true;

		/// <inheritdoc />
		protected override Task<IJSVoidResult> HandleAsync(JSRuntimeInvocation invocation)
		{
			Calls.Add(invocation.Identifier);
			return Task.FromResult<IJSVoidResult>(null!);
		}
	}
}
