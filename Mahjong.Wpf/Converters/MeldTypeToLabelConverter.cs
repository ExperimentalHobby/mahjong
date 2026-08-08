using System.Globalization;
using System.Windows.Data;
using Mahjong.Core.Domain;

namespace Mahjong.Wpf.Converters;

/// <summary>副露の種類（<see cref="MeldType"/>）を、対局画面に表示する日本語ラベルに変換する。</summary>
public sealed class MeldTypeToLabelConverter : IValueConverter
{
	/// <inheritdoc/>
	public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture) => value switch
	{
		MeldType.Pon => "ポン",
		MeldType.Chi => "チー",
		MeldType.OpenKan => "大明槓",
		MeldType.ClosedKan => "暗槓",
		MeldType.AddedKan => "加槓",
		_ => null,
	};

	/// <inheritdoc/>
	public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
		throw new NotSupportedException();
}
