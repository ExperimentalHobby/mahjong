using System.Globalization;
using System.Windows.Data;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Mahjong.Core.Domain;

namespace Mahjong.Wpf.Converters;

/// <summary>牌（<see cref="Tile"/>）を、対応する牌画像の<see cref="ImageSource"/>に変換する。</summary>
public sealed class TileToImageSourceConverter : IValueConverter
{
	/// <inheritdoc/>
	public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
	{
		if (value is not Tile tile)
		{
			return null;
		}

		var uri = new Uri($"pack://application:,,,/Assets/Tiles/{GetFileName(tile)}", UriKind.Absolute);
		var image = new BitmapImage();
		image.BeginInit();
		image.UriSource = uri;
		// 多数の牌画像が一度に描画される場面（打牌直後の一斉更新など）で、遅延読み込みにより
		// 白地だけ先に表示されてから絵柄が追いつくちらつきを防ぐため、同期的に読み込みを確定させる。
		image.CacheOption = BitmapCacheOption.OnLoad;
		image.EndInit();
		image.Freeze();
		return image;
	}

	/// <inheritdoc/>
	public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
		throw new NotSupportedException();

	/// <summary><paramref name="tile"/>に対応する牌画像のファイル名（例:「Man1.png」「Pin5-Dora.png」「Ton.png」）を返す。</summary>
	internal static string GetFileName(Tile tile) => tile.Suit switch
	{
		TileSuit.Man => BuildNumberedFileName("Man", tile),
		TileSuit.Pin => BuildNumberedFileName("Pin", tile),
		TileSuit.Sou => BuildNumberedFileName("Sou", tile),
		TileSuit.Honor => $"{ToHonorFileNameBase(tile.Rank)}.png",
		_ => throw new InvalidOperationException($"未知のSuitです: {tile.Suit}"),
	};

	private static string BuildNumberedFileName(string suitPrefix, Tile tile) =>
		tile.IsRedFive ? $"{suitPrefix}5-Dora.png" : $"{suitPrefix}{tile.Rank}.png";

	private static string ToHonorFileNameBase(int rank) => rank switch
	{
		1 => "Ton",
		2 => "Nan",
		3 => "Shaa",
		4 => "Pei",
		5 => "Haku",
		6 => "Hatsu",
		7 => "Chun",
		_ => throw new InvalidOperationException($"未知の字牌Rankです: {rank}"),
	};
}
