using AwesomeAssertions;
using Bunit;
using Microsoft.Extensions.DependencyInjection;
using PanoramicData.Blazor.Interfaces;
using PanoramicData.Blazor.Models;

namespace PanoramicData.Blazor.Test;

/// <summary>
/// Validation, reset, unload guard and lifecycle tests for <see cref="PDForm{TItem}"/>.
/// </summary>
public partial class PDFormTests
{
	private static Task DisposeFormAsync(IRenderedComponent<PDForm<Person>> form)
		=> form.InvokeAsync(() => form.Instance.DisposeAsync().AsTask());

	private static Task ShowHelpAsync(IRenderedComponent<PDForm<Person>> form)
		=> form.InvokeAsync(() => form.Instance.ShowHelp = true);

	/// <summary>
	/// Verifies that numeric limits on a field produce errors for values outside them, and none inside.
	/// </summary>
	[Theory]
	[InlineData(200, "Value must be 150 or less.")]
	[InlineData(-1, "Value must be 0 or greater.")]
	[InlineData(40, null)]
	public async Task ValidateFieldAsync_EnforcesNumericLimits(int age, string? expectedError)
	{
		var form = RenderForm();
		var field = AddField(form, p => p.Age, f =>
		{
			f.MaxValue = 150;
			f.MinValue = 0;
		});
		await EditNamedAsync(form, "Ann");

		var typed = await form.InvokeAsync(() => form.Instance.ValidateFieldAsync(field, age));

		typed.Should().Be(age);
		if (expectedError is null)
		{
			form.Instance.Errors.Should().NotContainKey("Age");
		}
		else
		{
			form.Instance.Errors["Age"].Should().Equal(expectedError);
		}
	}

	/// <summary>
	/// Verifies that a value that cannot be converted to the property type is reported as an error on the field.
	/// </summary>
	[Fact]
	public async Task ValidateFieldAsync_WithAnUnconvertibleValue_RecordsAnError()
	{
		var form = RenderForm();
		var field = AddField(form, p => p.Age);
		await EditNamedAsync(form, "Ann");

		var typed = await form.InvokeAsync(() => form.Instance.ValidateFieldAsync(field, "not a number"));

		typed.Should().BeNull();
		form.Instance.Errors.Should().ContainKey("Age").WhoseValue.Should().NotBeEmpty();
	}

	/// <summary>
	/// Verifies that custom validation can add errors to any field and remove errors raised by the standard rules.
	/// </summary>
	[Fact]
	public async Task CustomValidate_AddsAndRemovesErrors()
	{
		var form = RenderForm(p => p.Add(x => x.CustomValidate, args =>
		{
			if (args.Field.Name == "Name")
			{
				args.RemoveErrorMessages.Add("Name", "The Full name field is required.");
				args.AddErrorMessages.Add("Notes", "Notes are needed when there is no name.");
			}
		}));
		AddField(form, p => p.Name);

		await EditAsync(form, new Person(), FormModes.Create);

		form.Instance.Errors.Should().NotContainKey("Name");
		form.Instance.Errors["Notes"].Should().Equal("Notes are needed when there is no name.");
	}

	/// <summary>
	/// Verifies that removing errors through custom validation announces the change even when none are added.
	/// </summary>
	[Fact]
	public async Task CustomValidate_RemovingOnly_RaisesErrorsChanged()
	{
		var form = RenderForm(p => p.Add(x => x.CustomValidate, args =>
			args.RemoveErrorMessages.Add("Name", "The Full name field is required.")));
		AddField(form, p => p.Name);
		var changes = 0;
		form.Instance.ErrorsChanged += (_, _) => changes++;

		await EditAsync(form, new Person(), FormModes.Create);

		form.Instance.IsValid().Should().BeTrue();
		changes.Should().BeGreaterThan(0);
	}

	/// <summary>
	/// Verifies that re-validating a field whose custom validation adds its error back raises ErrorsChanged once,
	/// after custom validation, so a listener such as the footer never sees the error count drop to 0 (#247).
	/// </summary>
	[Fact]
	public async Task RevalidatingAFieldWhoseCustomValidationAddsItsErrorBack_NeverShowsNoErrors()
	{
		var form = RenderForm(p => p.Add(x => x.CustomValidate, args =>
		{
			if (args.Field.Name == "Name")
			{
				args.AddErrorMessages.Add("Name", "Already taken.");
			}
		}));
		var field = AddField(form, p => p.Name);
		await EditNamedAsync(form, "Ann");
		await SetValueAsync(form, field, "Bob");
		var errorCounts = new List<int>();
		form.Instance.ErrorsChanged += (_, _) => errorCounts.Add(form.Instance.Errors.Sum(e => e.Value.Count));

		await SetValueAsync(form, field, "Cal");

		errorCounts.Should().Equal(1);
	}

	/// <summary>Verifies that validating the whole form raises ErrorsChanged once, not once for each field (#247).</summary>
	[Fact]
	public async Task ValidateFormAsync_RaisesErrorsChangedOnce()
	{
		var form = RenderForm();
		AddField(form, p => p.Name);
		AddField(form, p => p.Age, f => f.MaxValue = 150);
		AddField(form, p => p.Notes);
		await EditAsync(form, new Person { Name = string.Empty, Age = 200 }, FormModes.Edit, validate: false);
		var changes = 0;
		form.Instance.ErrorsChanged += (_, _) => changes++;

		var fieldsWithErrors = await form.InvokeAsync(() => form.Instance.ValidateFormAsync());

		fieldsWithErrors.Should().Be(2);
		changes.Should().Be(1);
	}

	/// <summary>Verifies that a validation which touches no errors, such as a form with no fields, raises nothing.</summary>
	[Fact]
	public async Task ValidateFormAsync_WithNoFields_RaisesNothing()
	{
		var form = RenderForm();
		await EditAsync(form, new Person { Name = "Ann" }, FormModes.Edit, validate: false);
		var changes = 0;
		form.Instance.ErrorsChanged += (_, _) => changes++;

		await form.InvokeAsync(() => form.Instance.ValidateFormAsync());

		changes.Should().Be(0);
	}

	/// <summary>
	/// Verifies that field errors are de-duplicated, cleared per field, and announced each time.
	/// </summary>
	[Fact]
	public void SetFieldErrorsAndClearErrors_MaintainTheErrorList()
	{
		var form = RenderForm();
		var changes = 0;
		form.Instance.ErrorsChanged += (_, _) => changes++;

		form.Instance.SetFieldErrors("Name", "Too short", "Too short", "No digits");
		form.Instance.SetFieldErrors("Name", "No digits");
		form.Instance.Errors["Name"].Should().Equal("Too short", "No digits");
		form.Instance.IsValid().Should().BeFalse();

		form.Instance.ClearErrors("Name");

		form.Instance.IsValid().Should().BeTrue();
		changes.Should().Be(3);
	}

	/// <summary>
	/// Verifies that resetting discards edits and errors, asks listeners to reset, and disarms the unload guard.
	/// </summary>
	[Fact]
	public async Task ResetChanges_DiscardsEditsAndErrors()
	{
		var form = RenderForm();
		var field = AddField(form, p => p.Name);
		await EditNamedAsync(form, "Ann");
		await SetValueAsync(form, field, string.Empty);
		var resets = 0;
		form.Instance.ResetRequested += (_, _) => resets++;
		var disarmedBefore = UnloadListenerCalls(false);

		await form.InvokeAsync(() => form.Instance.ResetChanges());

		form.Instance.Delta.Should().BeEmpty();
		form.Instance.Errors.Should().BeEmpty();
		resets.Should().Be(1);
		UnloadListenerCalls(false).Should().Be(disarmedBefore + 1);
	}

	/// <summary>
	/// Verifies that the unload guard is left alone when the form is configured not to confirm on unload.
	/// </summary>
	[Fact]
	public async Task ConfirmOnUnloadOff_NeverTouchesTheUnloadGuard()
	{
		var form = RenderForm(p => p.Add(x => x.ConfirmOnUnload, false));
		var field = AddField(form, p => p.Name);
		await EditNamedAsync(form, "Ann");

		await SetValueAsync(form, field, "Bob");
		await SetValueAsync(form, field, "Ann");
		await DisposeFormAsync(form);

		_module.Invocations["setUnloadListener"].Should().BeEmpty();
	}

	/// <summary>
	/// Verifies that a navigation away from a form with unsaved changes is held for confirmation, and one
	/// from a clean form is not.
	/// </summary>
	[Fact]
	public async Task Navigation_WithUnsavedChanges_AsksForConfirmation()
	{
		var common = JSInterop.SetupModule(JSInteropVersionHelper.CommonJsUrl);
		common.Setup<bool>("confirm", _ => true).SetResult(false);
		var form = RenderForm();
		var navigation = Services.GetRequiredService<INavigationCancelService>();
		var field = AddField(form, p => p.Name);
		await EditNamedAsync(form, "Ann");

		(await navigation.ProceedAsync("/elsewhere")).Should().BeTrue();
		await SetValueAsync(form, field, "Bob");

		(await navigation.ProceedAsync("/elsewhere")).Should().BeFalse();
		common.VerifyInvoke("confirm");
	}

	/// <summary>
	/// Verifies that disposing a dirty form disarms the unload guard and stops it holding navigation.
	/// </summary>
	[Fact]
	public async Task DisposeAsync_DisarmsTheGuards()
	{
		var form = RenderForm();
		var navigation = Services.GetRequiredService<INavigationCancelService>();
		var field = AddField(form, p => p.Name);
		await EditNamedAsync(form, "Ann");
		await SetValueAsync(form, field, "Bob");
		var disarmedBefore = UnloadListenerCalls(false);

		await DisposeFormAsync(form);

		UnloadListenerCalls(false).Should().Be(disarmedBefore + 1);
		(await navigation.ProceedAsync("/elsewhere")).Should().BeTrue();
	}

	/// <summary>
	/// Verifies that exceptions handed to the form are passed to the exception handler.
	/// </summary>
	[Fact]
	public async Task HandleExceptionAsync_RaisesTheExceptionHandler()
	{
		Exception? handled = null;
		var form = RenderForm(p => p.Add(x => x.ExceptionHandler, ex => handled = ex));
		var exception = new InvalidOperationException("boom");

		await HandleAsync(form, exception);

		handled.Should().BeSameAs(exception);
	}

	/// <summary>
	/// Verifies that changing whether help is shown re-renders the form only when the value changes.
	/// </summary>
	[Fact]
	public async Task ShowHelp_RerendersOnlyOnChange()
	{
		var form = RenderForm();
		var before = form.RenderCount;
		await ShowHelpAsync(form);
		var afterChange = form.RenderCount;

		await ShowHelpAsync(form);

		form.Instance.ShowHelp.Should().BeTrue();
		afterChange.Should().BeGreaterThan(before);
		form.RenderCount.Should().Be(afterChange);
	}

	/// <summary>
	/// Verifies that the deprecated item and mode setters still set the item and mode, reset edits and
	/// clear errors.
	/// </summary>
	[Fact]
	[Obsolete("Pins the behaviour of the deprecated SetItem and SetMode methods.")]
	public async Task DeprecatedSetItemAndSetMode_StillWork()
	{
		var form = RenderForm();
		var field = AddField(form, p => p.Name);
		var person = new Person { Name = "Ann" };
		form.Instance.SetItem(person);
		await form.InvokeAsync(() => form.Instance.SetMode(FormModes.Edit));
		await SetValueAsync(form, field, string.Empty);
		form.Instance.Errors.Should().NotBeEmpty();

		await form.InvokeAsync(() => form.Instance.SetMode(FormModes.Create));

		form.Instance.Item.Should().BeSameAs(person);
		form.Instance.Mode.Should().Be(FormModes.Create);
		form.Instance.PreviousMode.Should().Be(FormModes.Edit);
		form.Instance.Delta.Should().BeEmpty();
		form.Instance.Errors.Should().BeEmpty();
		field.SuppressErrors.Should().BeTrue();
	}
}
