using Mahjong.Core.Domain;
using Mahjong.Wpf.Converters;

namespace Mahjong.Wpf.Tests.Converters;

public class MeldTypeToLabelConverterTests
{
	private readonly MeldTypeToLabelConverter _converter = new();

	/// <summary>パス条件: MeldType.Ponが「ポン」に変換されること。</summary>
	[Fact]
	public void Convert_Pon_ReturnsPonLabel()
	{
		var result = _converter.Convert(MeldType.Pon, typeof(string), null, null!);

		Assert.Equal("ポン", result);
	}

	/// <summary>パス条件: MeldType.Chiが「チー」に変換されること。</summary>
	[Fact]
	public void Convert_Chi_ReturnsChiLabel()
	{
		var result = _converter.Convert(MeldType.Chi, typeof(string), null, null!);

		Assert.Equal("チー", result);
	}

	/// <summary>パス条件: MeldType.ClosedKanが「暗槓」に変換されること。</summary>
	[Fact]
	public void Convert_ClosedKan_ReturnsClosedKanLabel()
	{
		var result = _converter.Convert(MeldType.ClosedKan, typeof(string), null, null!);

		Assert.Equal("暗槓", result);
	}

	/// <summary>パス条件: MeldType.AddedKanが「加槓」に変換されること。</summary>
	[Fact]
	public void Convert_AddedKan_ReturnsAddedKanLabel()
	{
		var result = _converter.Convert(MeldType.AddedKan, typeof(string), null, null!);

		Assert.Equal("加槓", result);
	}

	/// <summary>パス条件: MeldType.OpenKanが「大明槓」に変換されること。</summary>
	[Fact]
	public void Convert_OpenKan_ReturnsOpenKanLabel()
	{
		var result = _converter.Convert(MeldType.OpenKan, typeof(string), null, null!);

		Assert.Equal("大明槓", result);
	}
}
