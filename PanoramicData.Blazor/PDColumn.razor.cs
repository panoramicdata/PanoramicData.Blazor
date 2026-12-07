using PanoramicData.Blazor.Helpers;

namespace PanoramicData.Blazor;

/// <summary>
/// Defines metadata and behavior for a table column bound to <typeparamref name="TItem"/>.
/// </summary>
/// <typeparam name="TItem">Row item type.</typeparam>
public partial class PDColumn<TItem> where TItem : class
{

	private string? _title;

	private Func<TItem, object>? _compiledFunc;
	private Func<TItem, object>? CompiledFunc => _compiledFunc ??= Field?.Compile();

	/// <summary>
	/// Gets the mutable runtime state for this column.
	/// </summary>
	public ColumnState State { get; internal set; } = new();

	/// <summary>
	/// Gets or sets the autocomplete attribute value.
	/// </summary>
	[Parameter] public string AutoComplete { get; set; } = string.Empty;

	/// <summary>
	/// Gets or sets whether this column can be shown or hidden by the user.
	/// </summary>
	[Parameter] public bool CanToggleVisible { get; set; } = true;

	/// <summary>
	/// Gets or sets the default sort direction for this column.
	/// </summary>
	[Parameter] public SortDirection DefaultSortDirection { get; set; }

	/// <summary>
	/// Gets or sets a short description of the columns purpose. Overrides DisplayAttribute description if set.
	/// </summary>
	[Parameter] public string? Description { get; set; }

	/// <summary>
	/// Gets or sets a function that returns the description for the field.
	/// </summary>
	/// <remarks>Defaults to Description property if set, otherwise looks for Display attribute.</remarks>
	[Parameter] public Func<FormField<TItem>, PDForm<TItem>?, string> DescriptionFunc { get; set; } = Constants.Functions.FormFieldDescription;

	/// <summary>
	/// Gets or sets optional display options.
	/// </summary>
	[Parameter] public FieldDisplayOptions DisplayOptions { get; set; } = new FieldDisplayOptions();

	/// <summary>
	/// Gets or sets whether this column is editable.
	/// </summary>
	[Parameter] public bool Editable { get; set; } = true;

	/// <summary>
	/// Gets or sets an HTML template for editing.
	/// </summary>
	[Parameter] public RenderFragment<TItem?>? EditTemplate { get; set; }

	/// <summary>
	/// Gets or sets whether this column can be filtered.
	/// </summary>
	[Parameter] public bool Filterable { get; set; }

	/// <summary>
	/// Optional format string for displaying the field value.
	/// </summary>
	[Parameter] public string? Format { get; set; }

	/// <summary>
	/// A Linq expression that selects the field to be data bound to.
	/// </summary>
	[Parameter] public Expression<Func<TItem, object>>? Field { get; set; }

	private static PropertyInfo? GetPropertyInfo(Expression value) => value switch
	{
		MemberExpression { Member: PropertyInfo propInfo } => propInfo,
		UnaryExpression unaryExpr => GetPropertyInfo(unaryExpr.Operand),
		_ => null
	};

	/// <summary>
	/// Gets whether the column's field is a computed value (for example <c>r =&gt; r.Name + "!"</c>) that selects
	/// no member, so it can be displayed but never written back.
	/// </summary>
	internal bool IsComputed => Field is not null && Field.GetPropertyMemberInfo() is null;

	/// <summary>
	/// Gets or sets the CSS class for the filter icon.
	/// </summary>
	[Parameter]
	public string FilterIcon { get; set; } = "fas fa-filter";

	/// <summary>
	/// Gets the active filter model associated with this column.
	/// </summary>
	public Filter Filter { get; private set; } = new Filter();

	/// <summary>
	/// Gets or sets the key to use for filtering.
	/// </summary>
	[Parameter]
	public string FilterKey { get; set; } = string.Empty;

	/// <summary>
	/// Gets or sets the options for the filter.
	/// </summary>
	[Parameter]
	public FilterOptions FilterOptions { get; set; } = new();

	/// <summary>
	/// Gets or sets whether to show suggested values in the filter.
	/// </summary>
	[Parameter]
	public bool FilterShowSuggestedValues { get; set; } = true;

	/// <summary>
	/// Gets or sets whether to show the select all / deselect all row in the filter values list.
	/// </summary>
	[Parameter]
	public bool FilterShowSelectAll { get; set; }

	/// <summary>
	/// Gets or sets the suggested values for the filter.
	/// </summary>
	[Parameter]
	public IEnumerable<object> FilterSuggestedValues { get; set; } = [];

	/// <summary>
	/// Gets or sets a function that transforms a raw filter value into a display label.
	/// The raw value is still used for filtering; only the displayed text changes.
	/// </summary>
	[Parameter]
	public Func<string, string>? FilterValueDisplayFunc { get; set; }

	/// <summary>
	/// Gets or sets the maximum number of values to show in the filter.
	/// </summary>
	[Parameter]
	public int? FilterMaxValues { get; set; }

	/// <summary>
	/// Gets the bound property name for the column field expression.
	/// </summary>
	/// <returns>Property name when available; otherwise an empty string.</returns>
	public string GetPropertyName()
		=> Field != null ? Field.GetPropertyName() : string.Empty;

	/// <summary>
	/// Renders the field value for this column and the given item.
	/// </summary>
	/// <param name="item">The current item.</param>
	/// <returns>The item fields value, formatted if the Format property is set.</returns>
	public string GetRenderValue(TItem item)
	{
		// If the item is null or the field is not set then nothing to output
		if (item is null)
		{
			return string.Empty;
		}

		// Get the value using the compiled and cached function
		try
		{
			var value = CompiledFunc?.Invoke(item);
			return value is null ? string.Empty : FormatRenderValue(item, value);
		}
		catch
		{
			// if field expression is nested member then parent object may be nullable
			return string.Empty;
		}
	}

	private string FormatRenderValue(TItem item, object value)
	{
		// password / sensitive info?
		if (IsPassword || IsSensitive(item, null))
		{
			return "".PadRight((value.ToString() ?? string.Empty).Length, '*');
		}

		// if enumeration value - does it have display attribute?
		value = GetEnumDisplayName(value);

		// return the string to be rendered
		return string.IsNullOrEmpty(Format)
			? value.ToString() ?? string.Empty
			: string.Format(CultureInfo.CurrentCulture, "{0:" + Format + "}", value);
	}

	private object GetEnumDisplayName(object value)
	{
		var memberInfo = Field?.GetPropertyMemberInfo();
		if (memberInfo is PropertyInfo propInfo && propInfo.PropertyType.IsEnum)
		{
			return propInfo.PropertyType.GetMember($"{value}")
							?.First()
							.GetCustomAttribute<DisplayAttribute>()
							?.Name ?? value;
		}

		return value;
	}

	/// <summary>
	/// Gets the column value from the given TItem.
	/// </summary>
	/// <param name="item">The TItem for the current row.</param>
	/// <returns>The columns value.</returns>
	public object? GetValue(TItem item) => CompiledFunc?.Invoke(item);

	/// <summary>
	/// Gets or sets an HTML template for the header content.
	/// </summary>
	[Parameter] public RenderFragment? HeaderTemplate { get; set; }

	/// <summary>
	/// Gets or sets an optional helper for filling in the field.
	/// </summary>
	[Parameter] public FormFieldHelper<TItem>? Helper { get; set; }

	/// <summary>
	/// Optional text for the alt attribute of the cell.
	/// </summary>
	[Parameter] public string? HelpText { get; set; }

	/// <summary>
	/// Gets or sets a URL to an external context sensitive help page.
	/// </summary>
	[Parameter] public string? HelpUrl { get; set; }

	/// <summary>
	/// The Id - this should be unique per column in a table
	/// </summary>
	[Parameter] public string Id { get; set; } = $"col-{ComponentIdSequence.Next()}";

	/// <summary>
	/// Gets whether this field contains passwords or other sensitive information.
	/// </summary>
	[Parameter] public bool IsPassword { get; set; }

	/// <summary>
	/// Gets or sets a function that determines whether this field contains sensitive values that should not be shown.
	/// </summary>
	[Parameter] public Func<TItem?, PDForm<TItem>?, bool> IsSensitive { get; set; } = Constants.Functions.FormFieldIsSensitive;

	/// <summary>
	/// Gets or sets whether this field contains longer sections of text.
	/// </summary>
	[Parameter] public bool IsTextArea { get; set; }

	/// <summary>
	/// Gets or sets whether the column is visible or not.
	/// </summary>
	/// <remarks>To be visible both this parameter and ShowInList must equal true.</remarks>
	[Parameter] public bool IsVisible { get; set; } = true;

	/// <summary>
	/// Gets or sets whether this field contains an image
	/// If the field is a string, then the string is treated as the image URL
	/// </summary>
	[Parameter] public bool IsImage { get; set; }

	/// <summary>
	/// Gets or sets the minimum value for numeric values.
	/// </summary>
	[Parameter] public double? MinValue { get; set; }

	/// <summary>
	/// Gets or sets the maximum length for entered text.
	/// </summary>
	[Parameter] public int? MaxLength { get; set; }

	/// <summary>
	/// Gets or sets the maximum value for numeric values.
	/// </summary>
	[Parameter] public double? MaxValue { get; set; }

	/// <summary>
	/// Gets or sets an optional name for the column. Useful for calculated columns that
	/// have no header text / title.
	/// </summary>
	[Parameter] public string Name { get; set; } = string.Empty;

	/// <summary>
	/// Gets or sets the name of the column group this column belongs to, used by
	/// <see cref="PDColumnGrouper{TItem}"/> facets. A null or empty value means the column is ungrouped
	/// and is always shown regardless of the active facet.
	/// </summary>
	/// <remarks>When this column is wrapped in a <see cref="PDColumnGroup"/> the group name is inherited
	/// automatically; an explicit value set here takes precedence.</remarks>
	[Parameter] public string? Group { get; set; }

	/// <summary>
	/// Gets or sets an optional icon CSS class (e.g. "fas fa-chart-bar") for this column's group facet pill,
	/// letting the group's metadata be declared inline via <see cref="Group"/> without a
	/// <see cref="PDColumnGroup"/> wrapper. Only needs setting on one column of the group.
	/// </summary>
	[Parameter] public string? GroupIcon { get; set; }

	/// <summary>
	/// Gets or sets the order of this column's group facet pill (lower appears first) when declared inline
	/// via <see cref="Group"/>. Only needs setting on one column of the group.
	/// </summary>
	[Parameter] public int? GroupOrdinal { get; set; }

	/// <summary>
	/// Gets or sets an optional tooltip description for this column's group facet pill when declared inline
	/// via <see cref="Group"/>. Only needs setting on one column of the group.
	/// </summary>
	[Parameter] public string? GroupDescription { get; set; }

	/// <summary>
	/// Gets a function that returns available value choices.
	/// </summary>
	[Parameter] public Func<FormField<TItem>, TItem?, OptionInfo[]>? Options { get; set; }

	/// <summary>
	/// Gets an asynchronous function that returns available value choices.
	/// </summary>
	[Parameter] public Func<FormField<TItem>, TItem?, Task<OptionInfo[]>>? OptionsAsync { get; set; }

	/// <summary>
	/// Gets or sets the preferred ordinal position of the column (from left to right).
	/// </summary>
	/// <remarks>The default is 1000 for all columns, columns of equal ordinality will remain in their defined order.</remarks>
	[Parameter] public int Ordinal { get; set; } = 1000;

	/// <summary>
	/// Gets or sets the PropertyInfo for the column's field.
	/// </summary>
	public PropertyInfo? PropertyInfo { get; set; }

	/// <summary>
	/// Gets or sets a function that determines whether this field is read-only when the linked form mode is Create.
	/// </summary>
	[Parameter] public Func<TItem?, bool> ReadOnlyInCreate { get; set; } = Constants.Functions.False;

	/// <summary>
	/// Gets or sets a function that determines whether this field is read-only when the linked form mode is Edit.
	/// </summary>
	[Parameter] public Func<TItem?, bool> ReadOnlyInEdit { get; set; } = Constants.Functions.False;

	/// <summary>
	/// Gets or sets whether a 'copy to clipboard' button is displayed for the field.
	/// </summary>
	[Parameter] public Func<TItem?, bool> ShowCopyButton { get; set; } = Constants.Functions.False;

	/// <summary>
	/// This sets whether something CAN be shown in the list, use DTTable ColumnsToDisplay to dynamically
	/// change which to display from those that CAN be shown in the list
	/// </summary>
	[Parameter] public bool ShowInList { get; set; } = true;

	/// <summary>
	/// Gets or sets a function that determines whether this field is visible when the linked form mode is Edit.
	/// </summary>
	[Parameter] public Func<TItem?, bool> ShowInEdit { get; set; } = Constants.Functions.True;

	/// <summary>
	/// Gets or sets a function that determines whether this field is visible when the linked form mode is Create.
	/// </summary>
	[Parameter] public Func<TItem?, bool> ShowInCreate { get; set; } = Constants.Functions.True;

	/// <summary>
	/// Gets or sets a function that determines whether this field is visible when the linked form mode is Create.
	/// </summary>
	[Parameter] public Func<TItem?, bool> ShowInDelete { get; set; } = Constants.Functions.False;

	/// <summary>
	/// Gets or sets whether the validation result should be shown when displayed in a linked form.
	/// </summary>
	[Parameter] public bool ShowValidationResult { get; set; } = true;

	/// <summary>
	/// Sets the column identifier.
	/// </summary>
	/// <param name="id">Column identifier.</param>
	public void SetId(string id)
	{
		Id = id;
	}

	/// <summary>
	/// Sets the field value on the supplied row item.
	/// </summary>
	/// <param name="item">Row item to update.</param>
	/// <param name="value">New field value.</param>
	public void SetValue(TItem? item, object? value)
	{
		// a null item can occur when an async operation completes and the item reference is no longer valid
		ArgumentNullException.ThrowIfNull(item);

		// a null Field represents a calculated / display only column
		if (Field != null)
		{
			var propInfo = GetPropertyInfo(Field!.Body)
				?? throw new PDTableException("Unable to determine column data type from Field expression");

			if (propInfo.PropertyType.IsAssignableFrom(value?.GetType()))
			{
				propInfo.SetValue(item, value);
			}
			else
			{
				var stringValue = value?.ToString() ?? string.Empty;
				TypeConverter typeConverter = TypeDescriptor.GetConverter(propInfo.PropertyType);
				object? propValue = typeConverter.ConvertFromString(stringValue);
				propInfo.SetValue(item, propValue);
			}
		}
	}

	/// <summary>
	/// Gets or sets whether this column can be sorted.
	/// </summary>
	[Parameter] public bool Sortable { get; set; } = true;

	/// <summary>
	/// Gets or sets the field the column is sorted by, when it differs from the <see cref="Field"/> it shows, for example
	/// to sort a list column by a text form of the list. The <see cref="Field"/> is used when this is not set.
	/// </summary>
	[Parameter] public Expression<Func<TItem, object>>? SortField { get; set; }

	internal Expression<Func<TItem, object>>? GetSortField() => SortField ?? Field;

	/// <summary>
	/// Gets or sets the current sort direction of this column.
	/// </summary>
	public SortDirection SortDirection { get; set; }

	/// <summary>
	/// Returns the markup to represent the current sort state.
	/// </summary>
	public string SortIcon
	{
		get
		{
			var html = SortDirection switch
			{
				SortDirection.Ascending => "<i class=\"ms-1 pd-sort fas fa-sort-up fa-stack-1x\"></i>",
				SortDirection.Descending => "<i class=\"ms-1 pd-sort fas fa-sort-down fa-stack-1x\"></i>",
				_ => ""
			};
			return $"<span class=\"fa-stack\"><i class=\"ms-1 pd-sort fas fa-sort fa-stack-1x\"></i>{html}</span>";
		}
	}

	/// <summary>
	/// The parent PDTable instance.
	/// </summary>
	[CascadingParameter(Name = "Table")]
	public PDTable<TItem> Table { get; set; } = null!;

	/// <summary>
	/// Optional enclosing column group metadata supplied by a <see cref="PDColumnGroup"/> wrapper.
	/// </summary>
	[CascadingParameter(Name = "ColumnGroup")]
	private ColumnGroupContext? GroupContext { get; set; }

	/// <summary>
	/// Gets the effective column group name: an explicit <see cref="Group"/> if set, otherwise the name
	/// inherited from an enclosing <see cref="PDColumnGroup"/>. Null or empty means the column is ungrouped.
	/// </summary>
	public string? GroupName => !string.IsNullOrEmpty(Group) ? Group : GroupContext?.Name;

	/// <summary>
	/// Optional CSS class for the column cell.
	/// </summary>
	[Parameter] public string? TdClass { get; set; }

	/// <summary>
	/// Optional CSS class for the column header.
	/// </summary>
	[Parameter] public string? ThClass { get; set; }

	/// <summary>
	/// If set will override the FieldExpression's name.
	/// </summary>
	[Parameter]
	public string? Title { get; set; }

	/// <summary>
	/// Gets or sets a function that returns the title for the column.
	/// </summary>
	/// <remarks>When set, takes precedence over the <see cref="Title"/> property.</remarks>
	[Parameter]
	public Func<TItem?, string>? TitleFunc { get; set; }

	/// <summary>
	/// Gets or sets an HTML template for the fields value.
	/// </summary>
	[Parameter] public RenderFragment<TItem>? Template { get; set; }

	/// <summary>
	/// Gets or sets the number of rows of text displayed by default in a text area.,
	/// </summary>
	[Parameter] public int TextAreaRows { get; set; } = 4;

	/// <summary>
	/// The data type of the columns field value.
	/// </summary>
	[Parameter] public Type? Type { get; set; }

	/// <summary>
	/// Gets or sets whether the contents of this cell are user selectable.
	/// </summary>
	/// <remarks>When set to a null (default) will use Table property value.</remarks>
	[Parameter] public bool? UserSelectable { get; set; }

	/// <summary>
	/// Gets the display title for this column.
	/// </summary>
	/// <param name="item">Optional row item for title functions that depend on row context.</param>
	/// <returns>Resolved title text.</returns>
	/// <remarks>A runtime title set with <see cref="SetTitle(string)"/>, for example from a
	/// <see cref="PDColumnConfig.Title"/>, takes precedence over <see cref="TitleFunc"/> and <see cref="Title"/>.</remarks>
	public string GetTitle(TItem? item)
		=> _title ?? (TitleFunc is null ? Title ?? GetFieldTitle() : TitleFunc(item));

	/// <summary>
	/// Gets the display title for this column without row context.
	/// </summary>
	/// <returns>Resolved title text.</returns>
	/// <remarks>A runtime title set with <see cref="SetTitle(string)"/>, for example from a
	/// <see cref="PDColumnConfig.Title"/>, takes precedence over <see cref="TitleFunc"/> and <see cref="Title"/>.</remarks>
	public string GetTitle() => GetTitle(default);

	private string GetFieldTitle()
	{
		var memberInfo = Field?.GetPropertyMemberInfo();
		return memberInfo is PropertyInfo propInfo
			? propInfo.GetCustomAttribute<DisplayAttribute>()?.Name ?? propInfo.Name
			: memberInfo?.Name ?? string.Empty;
	}

	/// <summary>
	/// Initializes column state and registers the column with the parent table.
	/// </summary>
	/// <returns>An initialization task.</returns>
	protected override async Task OnInitializedAsync()
	{
		if (Table == null)
		{
			throw new InvalidOperationException($"Error initializing column {Id}. " +
				"Table reference is null which implies it did not initialize or that the column " +
				$"type '{typeof(TItem)}' does not match the table type.");
		}

		// default state
		State.Visible = IsVisible;
		State.Ordinal = Ordinal;

		// register any column group metadata declared via an enclosing PDColumnGroup
		if (GroupContext is not null)
		{
			Table.RegisterColumnGroup(GroupContext);
		}
		else if (!string.IsNullOrEmpty(Group) && (GroupIcon is not null || GroupOrdinal is not null || GroupDescription is not null))
		{
			// group metadata declared inline on the column (no PDColumnGroup wrapper); de-duped by name in the table
			Table.RegisterColumnGroup(new ColumnGroupContext
			{
				Name = Group,
				Icon = GroupIcon,
				Ordinal = GroupOrdinal ?? 1000,
				Description = GroupDescription
			});
		}

		// register with table
		await Table.AddColumnAsync(this).ConfigureAwait(true);
	}

	/// <summary>
	/// Applies parameter-driven derived values such as field type metadata.
	/// </summary>
	protected override void OnParametersSet()
	{
		// Validate that enough parameters have been set correctly
		if (Type == null)
		{
			Type = Field?.GetPropertyMemberInfo()?.GetMemberUnderlyingType();
		}

		PropertyInfo = typeof(TItem).GetProperties().SingleOrDefault(p => p.Name == Field?.GetPropertyMemberInfo()?.Name);
	}

	/// <summary>
	/// Sets the runtime ordinal for this column.
	/// </summary>
	/// <param name="ordinal">Display order value.</param>
	public void SetOrdinal(int ordinal)
	{
		State.Ordinal = ordinal;
		StateHasChanged();
	}

	/// <summary>
	/// Sets whether this column should be shown in list displays.
	/// </summary>
	/// <param name="showInList">True to show in list mode; otherwise false.</param>
	public void SetShowInList(bool showInList)
	{
		ShowInList = showInList;
		StateHasChanged();
	}

	/// <summary>
	/// Sets a runtime title override for this column, which takes precedence over <see cref="TitleFunc"/> and
	/// <see cref="Title"/>.
	/// </summary>
	/// <param name="title">Title text.</param>
	public void SetTitle(string title)
	{
		_title = title;
		StateHasChanged();
	}

	/// <summary>
	/// Sets runtime visibility for this column.
	/// </summary>
	/// <param name="isVisible">True to show; false to hide.</param>
	public void SetVisible(bool isVisible)
	{
		State.Visible = isVisible;
		StateHasChanged();
	}

	/// <summary>
	/// Gets the filter data type inferred from the bound field.
	/// </summary>
	/// <returns>Filter data type.</returns>
	public FilterDataTypes GetFilterDataType()
	{
		if (Field?.GetPropertyMemberInfo() is not PropertyInfo propInfo)
		{
			return FilterDataTypes.Numeric;
		}

		// a nullable value type filters as its underlying type
		var type = Nullable.GetUnderlyingType(propInfo.PropertyType) ?? propInfo.PropertyType;
		if (type.IsEnum)
		{
			return FilterDataTypes.Enum;
		}

		if (ListValues.IsList(type))
		{
			return FilterDataTypes.List;
		}

		return type.FullName switch
		{
			"System.Boolean" => FilterDataTypes.Bool,
			"System.String" => FilterDataTypes.Text,
			"System.DateTime" or "System.DateTimeOffset" => FilterDataTypes.Date,
			_ => FilterDataTypes.Numeric
		};
	}

	/// <summary>
	/// Determines whether the filter value type can be null.
	/// </summary>
	/// <returns>True when filter values are nullable.</returns>
	public bool GetFilterIsNullable()
	{
		var memberInfo = Field?.GetPropertyMemberInfo();
		if (memberInfo is PropertyInfo propInfo)
		{
			if (propInfo.PropertyType.FullName == "System.String")
			{
				return true;
			}

			return Nullable.GetUnderlyingType(propInfo.PropertyType) != null;
		}

		return false;
	}

	/// <summary>
	/// Gets the filter key path for this column.
	/// </summary>
	/// <returns>Filter key string.</returns>
	public string GetFilterKey()
	{
		if (Field != null)
		{
			return FilterKeyVisitor.GetFilterKey(Field);
		}

		return Id;
	}

	private sealed class FilterKeyVisitor(Expression parameter) : ExpressionVisitor
	{
		public string FilterKey { get; private set; } = string.Empty;

		public override Expression? Visit(Expression? node)
		{
			if (node != null)
			{
				var chain = node.MemberClauses().ToList();
				if (chain.Count != 0 && chain.First().Expression == parameter)
				{
					FilterKey = string.Join(".", chain.Select(
						mexpr => mexpr.Member.GetCustomAttribute<FilterKeyAttribute>()?.Value
								?? mexpr.Member.GetCustomAttribute<DisplayAttribute>()?.ShortName
								?? mexpr.Member.Name.LowerFirstChar()
					));
					return node;
				}
			}

			return base.Visit(node);
		}

		public static string GetFilterKey(Expression<Func<TItem, object>> expr)
		{
			var visitor = new FilterKeyVisitor(expr.Parameters[0]);
			visitor.Visit(expr);
			return visitor.FilterKey;
		}

	}
}