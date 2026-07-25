using Mahjong.Core.AI;
using Mahjong.Core.Domain;

namespace Mahjong.Tests.AI;

public class RandomAIStrategyTests
{
	/// <summary>
	/// パス条件: 同じRandomシードで初期化した場合、ConcealedTilesのインデックス（別途同じシードで
	/// 独立に計算した値）に対応する牌を返すこと（決定的な検証）。
	/// </summary>
	[Fact]
	public void ChooseDiscard_UsesInjectedRandomToPickConcealedTileByIndex()
	{
		var eastHand = new Hand(CreateThirteenFillerTiles());
		eastHand.Draw(new Tile(TileSuit.Honor, 7));
		var hands = new Dictionary<Seat, Hand>
		{
			[Seat.East] = eastHand,
			[Seat.South] = new Hand(CreateThirteenFillerTiles()),
			[Seat.West] = new Hand(CreateThirteenFillerTiles()),
			[Seat.North] = new Hand(CreateThirteenFillerTiles()),
		};
		var engine = new MahjongEngine(Wall.CreateShuffled(new Random(1)), hands, Seat.East, lastDiscard: null);
		var strategy = new RandomAIStrategy(new Random(1));
		var expectedIndex = new Random(1).Next(eastHand.ConcealedTiles.Count);

		var discard = strategy.ChooseDiscard(engine);

		Assert.Equal(eastHand.ConcealedTiles[expectedIndex], discard);
	}

	/// <summary>パス条件: リーチ中は、乱数に関わらず直前にツモった牌を返すこと（強制ツモ切り）。</summary>
	[Fact]
	public void ChooseDiscard_AfterRiichi_ReturnsDrawnTile()
	{
		List<Tile> startingTiles =
		[
			new Tile(TileSuit.Man, 1), new Tile(TileSuit.Man, 1), new Tile(TileSuit.Man, 1),
			new Tile(TileSuit.Pin, 2), new Tile(TileSuit.Pin, 2), new Tile(TileSuit.Pin, 2),
			new Tile(TileSuit.Sou, 3), new Tile(TileSuit.Sou, 3), new Tile(TileSuit.Sou, 3),
			new Tile(TileSuit.Honor, 1), new Tile(TileSuit.Honor, 1), new Tile(TileSuit.Honor, 1),
			new Tile(TileSuit.Man, 9),
		];
		var eastHand = new Hand(startingTiles);
		eastHand.Draw(new Tile(TileSuit.Sou, 9));
		eastHand.Riichi(new Tile(TileSuit.Sou, 9));
		eastHand.Draw(new Tile(TileSuit.Pin, 5));
		var hands = new Dictionary<Seat, Hand>
		{
			[Seat.East] = eastHand,
			[Seat.South] = new Hand(CreateThirteenFillerTiles()),
			[Seat.West] = new Hand(CreateThirteenFillerTiles()),
			[Seat.North] = new Hand(CreateThirteenFillerTiles()),
		};
		var engine = new MahjongEngine(Wall.CreateShuffled(new Random(1)), hands, Seat.East, lastDiscard: null);
		var strategy = new RandomAIStrategy(new Random(1));

		var discard = strategy.ChooseDiscard(engine);

		Assert.Equal(new Tile(TileSuit.Pin, 5), discard);
	}

	/// <summary>パス条件: 門前固定方針のため、ChoosePonTiles/ChooseChiTiles/ChooseOpenKanTiles は常に null を返すこと。</summary>
	[Fact]
	public void ChooseCallTiles_AlwaysReturnsNull()
	{
		var engine = MahjongEngine.Start(new Random(1));
		var strategy = new RandomAIStrategy(new Random(1));

		Assert.Null(strategy.ChoosePonTiles(engine, Seat.South));
		Assert.Null(strategy.ChooseChiTiles(engine, Seat.South));
		Assert.Null(strategy.ChooseOpenKanTiles(engine, Seat.South));
	}

	/// <summary>パス条件: ShouldTsumo/ShouldRon/ShouldDeclareKyuushuKyuuhai は常に true を返すこと。</summary>
	[Fact]
	public void ShouldTsumoRonKyuushuKyuuhai_AlwaysReturnsTrue()
	{
		var engine = MahjongEngine.Start(new Random(1));
		var strategy = new RandomAIStrategy(new Random(1));

		Assert.True(strategy.ShouldTsumo(engine));
		Assert.True(strategy.ShouldRon(engine, Seat.South));
		Assert.True(strategy.ShouldDeclareKyuushuKyuuhai(engine));
	}

	private static List<Tile> CreateThirteenFillerTiles()
	{
		var tiles = new List<Tile>();
		for (var rank = 1; rank <= 9; rank++)
		{
			tiles.Add(new Tile(TileSuit.Man, rank));
		}

		for (var rank = 1; rank <= 4; rank++)
		{
			tiles.Add(new Tile(TileSuit.Pin, rank));
		}

		return tiles;
	}
}
