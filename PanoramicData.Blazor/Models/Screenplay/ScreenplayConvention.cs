namespace PanoramicData.Blazor.Models;

/// <summary>How a script words its stage directions.</summary>
public enum ScreenplayConvention
{
	/// <summary>The default: <c>CINDERELLA exits.</c>, <c>CINDERELLA and BUTTONS exit.</c></summary>
	Modern,

	/// <summary>The classic form: <c>Exit CINDERELLA.</c>, <c>Exeunt CINDERELLA and BUTTONS.</c></summary>
	Classic
}