namespace PanoramicData.Blazor.Test;

/// <summary>
/// The markup <see cref="PDTable{TItem}"/> rendered before row details were added (issue #422), captured from the
/// unchanged component. A table without a <see cref="PDTable{TItem}.RowDetailTemplate"/> must still render exactly this.
/// </summary>
/// <remarks>
/// Each literal is the <c>Markup</c> bUnit rendered for the matching configuration of
/// <see cref="PDTableRowDetailTests.NoTemplate_RendersTheSameMarkupAsBefore"/>, captured from the component as it
/// was on main before issue #422, unedited. Regenerate one only for a deliberate change to the table's markup.
/// </remarks>
internal static class PDTableGoldenMarkup
{
	/// <summary>Three rows, multiple selection, no checkboxes.</summary>
	internal const string Plain = """
		<div id="golden" class="pdtable  " tabindex="0" blazor:onmousedown="1" blazor:oncontextmenu:stopPropagation blazor:oncontextmenu:preventDefault blazor:ondrop="2" blazor:onkeydown="3" blazor:onkeydown:stopPropagation b-twnhedvmzg><table class="table " blazor:onmousedown="4" b-twnhedvmzg><thead class=" " b-twnhedvmzg><tr b-twnhedvmzg><th id="Name" class=" noselect" style="white-space: nowrap;" b-twnhedvmzg><div class="hdr" b-twnhedvmzg><span class="text-nowrap" b-twnhedvmzg>Name</span></div></th></tr></thead>
					<tbody b-twnhedvmzg><tr class="pdtablerow " id="1" blazor:oncontextmenu:preventDefault blazor:onmouseup="5" blazor:onclick="6" blazor:ondblclick="7" blazor:ondragstart="8" blazor:ondragend="9" blazor:ondrop:stopPropagation blazor:ondrop="10" b-twnhedvmzg><td class="noselect" b-twnhedvmzg>Alpha</td></tr><tr class="pdtablerow " id="2" blazor:oncontextmenu:preventDefault blazor:onmouseup="11" blazor:onclick="12" blazor:ondblclick="13" blazor:ondragstart="14" blazor:ondragend="15" blazor:ondrop:stopPropagation blazor:ondrop="16" b-twnhedvmzg><td class="noselect" b-twnhedvmzg>Beta</td></tr><tr class="pdtablerow " id="3" blazor:oncontextmenu:preventDefault blazor:onmouseup="17" blazor:onclick="18" blazor:ondblclick="19" blazor:ondragstart="20" blazor:ondragend="21" blazor:ondrop:stopPropagation blazor:ondrop="22" b-twnhedvmzg><td class="noselect" b-twnhedvmzg>Gamma</td></tr></tbody>
					<tfoot b-twnhedvmzg></tfoot></table></div>
		""";

	/// <summary>Three rows with the checkbox column.</summary>
	internal const string Checkboxes = """
		<div id="golden" class="pdtable  " tabindex="0" blazor:onmousedown="1" blazor:oncontextmenu:stopPropagation blazor:oncontextmenu:preventDefault blazor:ondrop="2" blazor:onkeydown="3" blazor:onkeydown:stopPropagation b-twnhedvmzg><table class="table " blazor:onmousedown="4" b-twnhedvmzg><thead class=" " b-twnhedvmzg><tr b-twnhedvmzg><th b-twnhedvmzg><input class="form-check-input" type="checkbox" blazor:onclick:stopPropagation blazor:oninput="5" blazor:onmousedown:stopPropagation blazor:onmouseup:stopPropagation b-twnhedvmzg /></th><th id="Name" class=" noselect" style="white-space: nowrap;" b-twnhedvmzg><div class="hdr" b-twnhedvmzg><span class="text-nowrap" b-twnhedvmzg>Name</span></div></th></tr></thead>
					<tbody b-twnhedvmzg><tr class="pdtablerow " id="1" blazor:oncontextmenu:preventDefault blazor:onmouseup="6" blazor:onclick="7" blazor:ondblclick="8" blazor:ondragstart="9" blazor:ondragend="10" blazor:ondrop:stopPropagation blazor:ondrop="11" b-twnhedvmzg><td b-twnhedvmzg><input class="form-check-input" type="checkbox" blazor:onclick:stopPropagation blazor:oninput="12" blazor:onmousedown:stopPropagation blazor:onmouseup:stopPropagation b-twnhedvmzg /></td><td class="noselect" b-twnhedvmzg>Alpha</td></tr><tr class="pdtablerow " id="2" blazor:oncontextmenu:preventDefault blazor:onmouseup="13" blazor:onclick="14" blazor:ondblclick="15" blazor:ondragstart="16" blazor:ondragend="17" blazor:ondrop:stopPropagation blazor:ondrop="18" b-twnhedvmzg><td b-twnhedvmzg><input class="form-check-input" type="checkbox" blazor:onclick:stopPropagation blazor:oninput="19" blazor:onmousedown:stopPropagation blazor:onmouseup:stopPropagation b-twnhedvmzg /></td><td class="noselect" b-twnhedvmzg>Beta</td></tr><tr class="pdtablerow " id="3" blazor:oncontextmenu:preventDefault blazor:onmouseup="20" blazor:onclick="21" blazor:ondblclick="22" blazor:ondragstart="23" blazor:ondragend="24" blazor:ondrop:stopPropagation blazor:ondrop="25" b-twnhedvmzg><td b-twnhedvmzg><input class="form-check-input" type="checkbox" blazor:onclick:stopPropagation blazor:oninput="26" blazor:onmousedown:stopPropagation blazor:onmouseup:stopPropagation b-twnhedvmzg /></td><td class="noselect" b-twnhedvmzg>Gamma</td></tr></tbody>
					<tfoot b-twnhedvmzg></tfoot></table></div>
		""";

	/// <summary>No rows: the no-data message row.</summary>
	internal const string Nodata = """
		<div id="golden" class="pdtable  " tabindex="0" blazor:onmousedown="1" blazor:oncontextmenu:stopPropagation blazor:oncontextmenu:preventDefault blazor:ondrop="2" blazor:onkeydown="3" blazor:onkeydown:stopPropagation b-twnhedvmzg><table class="table " blazor:onmousedown="4" b-twnhedvmzg><thead class=" " b-twnhedvmzg><tr b-twnhedvmzg><th id="Name" class=" noselect" style="white-space: nowrap;" b-twnhedvmzg><div class="hdr" b-twnhedvmzg><span class="text-nowrap" b-twnhedvmzg>Name</span></div></th></tr></thead>
					<tbody b-twnhedvmzg><tr b-twnhedvmzg><td colspan="1" style="text-align: center;" b-twnhedvmzg>No data</td></tr></tbody>
					<tfoot b-twnhedvmzg></tfoot></table></div>
		""";

	/// <summary>Four rows in a striped table.</summary>
	internal const string Striped = """
		<div id="golden" class="pdtable  " tabindex="0" blazor:onmousedown="1" blazor:oncontextmenu:stopPropagation blazor:oncontextmenu:preventDefault blazor:ondrop="2" blazor:onkeydown="3" blazor:onkeydown:stopPropagation b-twnhedvmzg><table class="table table-striped" blazor:onmousedown="4" b-twnhedvmzg><thead class=" " b-twnhedvmzg><tr b-twnhedvmzg><th id="Name" class=" noselect" style="white-space: nowrap;" b-twnhedvmzg><div class="hdr" b-twnhedvmzg><span class="text-nowrap" b-twnhedvmzg>Name</span></div></th></tr></thead>
					<tbody b-twnhedvmzg><tr class="pdtablerow " id="1" blazor:oncontextmenu:preventDefault blazor:onmouseup="5" blazor:onclick="6" blazor:ondblclick="7" blazor:ondragstart="8" blazor:ondragend="9" blazor:ondrop:stopPropagation blazor:ondrop="10" b-twnhedvmzg><td class="noselect" b-twnhedvmzg>Alpha</td></tr><tr class="pdtablerow " id="2" blazor:oncontextmenu:preventDefault blazor:onmouseup="11" blazor:onclick="12" blazor:ondblclick="13" blazor:ondragstart="14" blazor:ondragend="15" blazor:ondrop:stopPropagation blazor:ondrop="16" b-twnhedvmzg><td class="noselect" b-twnhedvmzg>Beta</td></tr><tr class="pdtablerow " id="3" blazor:oncontextmenu:preventDefault blazor:onmouseup="17" blazor:onclick="18" blazor:ondblclick="19" blazor:ondragstart="20" blazor:ondragend="21" blazor:ondrop:stopPropagation blazor:ondrop="22" b-twnhedvmzg><td class="noselect" b-twnhedvmzg>Gamma</td></tr><tr class="pdtablerow " id="4" blazor:oncontextmenu:preventDefault blazor:onmouseup="23" blazor:onclick="24" blazor:ondblclick="25" blazor:ondragstart="26" blazor:ondragend="27" blazor:ondrop:stopPropagation blazor:ondrop="28" b-twnhedvmzg><td class="noselect" b-twnhedvmzg>Delta</td></tr></tbody>
					<tfoot b-twnhedvmzg></tfoot></table></div>
		""";

}
