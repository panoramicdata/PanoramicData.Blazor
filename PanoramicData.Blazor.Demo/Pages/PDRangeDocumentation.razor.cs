namespace PanoramicData.Blazor.Demo.Pages;

public partial class PDRangeDocumentation
{
	protected NumericRange QuickRange { get; set; } = new(25, 75);

	private const string _example1Code = """
		<PDRange @bind-Range="_range"
		         Min="0"
		         Max="100" />
		<p>Range: @_range.Start to @_range.End</p>

		@code {
		    private NumericRange _range = new(25, 75);
		}
		""";

	protected NumericRange StyledRange { get; set; } = new(20, 70);

	private const string _stylingCode = """
		.pdrange-styled .plot-area .track.outer.start {
			fill: #f8d7da;
		}

		.pdrange-styled .plot-area .track.inner {
			fill: #0d6efd;
		}

		.pdrange-styled .plot-area .track.outer.end {
			fill: #fff3cd;
		}

		.pdrange-styled .plot-area .handle.start {
			fill: #198754;
		}

		.pdrange-styled .plot-area .handle.end {
			fill: #dc3545;
		}

		.pdrange-styled {
			--pd-range-playhead-color: #fd7e14;
		}
		""";
}
