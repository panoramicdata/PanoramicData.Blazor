using System.Collections;

namespace PanoramicData.Blazor.Extensions;

/// <summary>
/// Recognises properties that hold a list of values, and reads the values out of one (#402).
/// </summary>
internal static class ListValues
{
	/// <summary>
	/// Gets whether the type is a list of values: an array or any other sequence, but not text.
	/// </summary>
	internal static bool IsList(Type? type)
		=> type is not null && type != typeof(string) && (type.IsArray || IsSequence(type) || Array.Exists(type.GetInterfaces(), IsSequence));

	/// <summary>
	/// Gets each element of a list value, or the value itself when it is not a list.
	/// </summary>
	internal static IEnumerable<object?> Flatten(object? value)
		=> value is IEnumerable sequence and not string ? sequence.Cast<object?>() : [value];

	private static bool IsSequence(Type type)
		=> type.IsGenericType && type.GetGenericTypeDefinition() == typeof(IEnumerable<>);
}
