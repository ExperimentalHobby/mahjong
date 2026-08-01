using Mahjong.Core.Domain;
using Mahjong.Wpf.Converters;

namespace Mahjong.Wpf.Tests.Converters;

public class TileToImageSourceConverterTests
{
	/// <summary>パス条件: 通常の数牌（萬子1）のファイル名が「Man1.png」になること。</summary>
	[Fact]
	public void GetFileName_Man1_ReturnsMan1Png()
	{
		var fileName = TileToImageSourceConverter.GetFileName(new Tile(TileSuit.Man, 1));

		Assert.Equal("Man1.png", fileName);
	}

	/// <summary>パス条件: 通常の筒子5のファイル名が「Pin5.png」になること。</summary>
	[Fact]
	public void GetFileName_Pin5_ReturnsPin5Png()
	{
		var fileName = TileToImageSourceConverter.GetFileName(new Tile(TileSuit.Pin, 5));

		Assert.Equal("Pin5.png", fileName);
	}

	/// <summary>パス条件: 赤ドラの索子5のファイル名が「Sou5-Dora.png」になること。</summary>
	[Fact]
	public void GetFileName_RedFiveSou_ReturnsSou5DoraPng()
	{
		var fileName = TileToImageSourceConverter.GetFileName(new Tile(TileSuit.Sou, 5, isRedFive: true));

		Assert.Equal("Sou5-Dora.png", fileName);
	}

	/// <summary>パス条件: 字牌（東）のファイル名が「Ton.png」になること。</summary>
	[Fact]
	public void GetFileName_EastHonor_ReturnsTonPng()
	{
		var fileName = TileToImageSourceConverter.GetFileName(new Tile(TileSuit.Honor, 1));

		Assert.Equal("Ton.png", fileName);
	}

	/// <summary>パス条件: 字牌（中）のファイル名が「Chun.png」になること。</summary>
	[Fact]
	public void GetFileName_RedDragonHonor_ReturnsChunPng()
	{
		var fileName = TileToImageSourceConverter.GetFileName(new Tile(TileSuit.Honor, 7));

		Assert.Equal("Chun.png", fileName);
	}
}
