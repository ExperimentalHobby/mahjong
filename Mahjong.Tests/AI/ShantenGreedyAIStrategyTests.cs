using Mahjong.Core.AI;
using Mahjong.Core.Domain;

namespace Mahjong.Tests.AI;

public class ShantenGreedyAIStrategyTests
{
	private readonly ShantenGreedyAIStrategy _strategy = new();

	/// <summary>パス条件: 打牌後にシャンテン数が最小になる牌（浮き牌）を選ぶこと。</summary>
	[Fact]
	public void ChooseDiscard_OneTileMinimizesShanten_ChoosesThatTile()
	{
		List<Tile> startingTiles =
		[
			new Tile(TileSuit.Man, 1), new Tile(TileSuit.Man, 2), new Tile(TileSuit.Man, 3),
			new Tile(TileSuit.Pin, 1), new Tile(TileSuit.Pin, 2), new Tile(TileSuit.Pin, 3),
			new Tile(TileSuit.Sou, 1), new Tile(TileSuit.Sou, 2), new Tile(TileSuit.Sou, 3),
			new Tile(TileSuit.Honor, 1), new Tile(TileSuit.Honor, 1),
			new Tile(TileSuit.Man, 5), new Tile(TileSuit.Man, 7),
		];
		var eastHand = new Hand(startingTiles);
		eastHand.Draw(new Tile(TileSuit.Honor, 7));
		var hands = new Dictionary<Seat, Hand>
		{
			[Seat.East] = eastHand,
			[Seat.South] = new Hand(CreateThirteenFillerTiles()),
			[Seat.West] = new Hand(CreateThirteenFillerTiles()),
			[Seat.North] = new Hand(CreateThirteenFillerTiles()),
		};
		var engine = new MahjongEngine(Wall.CreateShuffled(new Random(1)), hands, Seat.East, lastDiscard: null);

		var discard = _strategy.ChooseDiscard(engine);

		Assert.Equal(new Tile(TileSuit.Honor, 7), discard);
	}

	/// <summary>パス条件: シャンテン数が同点の場合、幺九牌（老頭牌・字牌）を優先して選ぶこと。</summary>
	[Fact]
	public void ChooseDiscard_TiedShanten_PrefersYaochuuTile()
	{
		List<Tile> startingTiles =
		[
			new Tile(TileSuit.Man, 1), new Tile(TileSuit.Man, 1),
			new Tile(TileSuit.Pin, 1), new Tile(TileSuit.Pin, 1),
			new Tile(TileSuit.Sou, 1), new Tile(TileSuit.Sou, 1),
			new Tile(TileSuit.Honor, 1), new Tile(TileSuit.Honor, 1),
			new Tile(TileSuit.Honor, 2), new Tile(TileSuit.Honor, 2),
			new Tile(TileSuit.Honor, 3), new Tile(TileSuit.Honor, 3),
			new Tile(TileSuit.Man, 5),
		];
		var eastHand = new Hand(startingTiles);
		eastHand.Draw(new Tile(TileSuit.Honor, 4));
		var hands = new Dictionary<Seat, Hand>
		{
			[Seat.East] = eastHand,
			[Seat.South] = new Hand(CreateThirteenFillerTiles()),
			[Seat.West] = new Hand(CreateThirteenFillerTiles()),
			[Seat.North] = new Hand(CreateThirteenFillerTiles()),
		};
		var engine = new MahjongEngine(Wall.CreateShuffled(new Random(1)), hands, Seat.East, lastDiscard: null);

		var discard = _strategy.ChooseDiscard(engine);

		Assert.Equal(new Tile(TileSuit.Honor, 4), discard);
	}

	/// <summary>パス条件: リーチ中は、シャンテン数に関わらず直前にツモった牌を返すこと（強制ツモ切り）。</summary>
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

		var discard = _strategy.ChooseDiscard(engine);

		Assert.Equal(new Tile(TileSuit.Pin, 5), discard);
	}

	/// <summary>パス条件: リーチ候補がある場合、ChooseRiichiTile が候補の中から1枚返すこと。</summary>
	[Fact]
	public void ChooseRiichiTile_RiichiCandidatesExist_ReturnsOneOfThem()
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
		var hands = new Dictionary<Seat, Hand>
		{
			[Seat.East] = eastHand,
			[Seat.South] = new Hand(CreateThirteenFillerTiles()),
			[Seat.West] = new Hand(CreateThirteenFillerTiles()),
			[Seat.North] = new Hand(CreateThirteenFillerTiles()),
		};
		var engine = new MahjongEngine(Wall.CreateShuffled(new Random(1)), hands, Seat.East, lastDiscard: null);

		var riichiTile = _strategy.ChooseRiichiTile(engine);

		Assert.NotNull(riichiTile);
		Assert.Contains(riichiTile.Value, eastHand.GetRiichiCandidates());
	}

	/// <summary>パス条件: リーチ候補が無い場合（副露あり）、ChooseRiichiTile が null を返すこと。</summary>
	[Fact]
	public void ChooseRiichiTile_NoRiichiCandidates_ReturnsNull()
	{
		List<Tile> startingTiles =
		[
			new Tile(TileSuit.Pin, 1), new Tile(TileSuit.Pin, 1),
			new Tile(TileSuit.Man, 1), new Tile(TileSuit.Man, 1), new Tile(TileSuit.Man, 1),
			new Tile(TileSuit.Sou, 2), new Tile(TileSuit.Sou, 3), new Tile(TileSuit.Sou, 4),
			new Tile(TileSuit.Honor, 1), new Tile(TileSuit.Honor, 1),
			new Tile(TileSuit.Sou, 7), new Tile(TileSuit.Sou, 8), new Tile(TileSuit.Man, 9),
		];
		var eastHand = new Hand(startingTiles);
		eastHand.Pon(new Tile(TileSuit.Pin, 1), new Tile(TileSuit.Pin, 1), new Tile(TileSuit.Pin, 1));
		eastHand.Discard(new Tile(TileSuit.Man, 9));
		eastHand.Draw(new Tile(TileSuit.Honor, 7));
		var hands = new Dictionary<Seat, Hand>
		{
			[Seat.East] = eastHand,
			[Seat.South] = new Hand(CreateThirteenFillerTiles()),
			[Seat.West] = new Hand(CreateThirteenFillerTiles()),
			[Seat.North] = new Hand(CreateThirteenFillerTiles()),
		};
		var engine = new MahjongEngine(Wall.CreateShuffled(new Random(1)), hands, Seat.East, lastDiscard: null);

		Assert.Null(_strategy.ChooseRiichiTile(engine));
	}

	/// <summary>パス条件: 暗槓候補がある場合、ChooseClosedKanTile がその牌を返すこと。</summary>
	[Fact]
	public void ChooseClosedKanTile_CandidateExists_ReturnsThatTile()
	{
		List<Tile> startingTiles =
		[
			new Tile(TileSuit.Man, 1), new Tile(TileSuit.Man, 1), new Tile(TileSuit.Man, 1),
			new Tile(TileSuit.Pin, 2), new Tile(TileSuit.Pin, 3), new Tile(TileSuit.Pin, 4),
			new Tile(TileSuit.Sou, 5), new Tile(TileSuit.Sou, 6), new Tile(TileSuit.Sou, 7),
			new Tile(TileSuit.Honor, 1), new Tile(TileSuit.Honor, 2),
			new Tile(TileSuit.Man, 9), new Tile(TileSuit.Pin, 9),
		];
		var eastHand = new Hand(startingTiles);
		eastHand.Draw(new Tile(TileSuit.Man, 1));
		var hands = new Dictionary<Seat, Hand>
		{
			[Seat.East] = eastHand,
			[Seat.South] = new Hand(CreateThirteenFillerTiles()),
			[Seat.West] = new Hand(CreateThirteenFillerTiles()),
			[Seat.North] = new Hand(CreateThirteenFillerTiles()),
		};
		var engine = new MahjongEngine(Wall.CreateShuffled(new Random(1)), hands, Seat.East, lastDiscard: null);

		Assert.Equal(new Tile(TileSuit.Man, 1), _strategy.ChooseClosedKanTile(engine));
	}

	/// <summary>パス条件: 暗槓候補が無い場合、ChooseClosedKanTile が null を返すこと。</summary>
	[Fact]
	public void ChooseClosedKanTile_NoCandidate_ReturnsNull()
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

		Assert.Null(_strategy.ChooseClosedKanTile(engine));
	}

	/// <summary>パス条件: 加槓候補がある場合、ChooseAddedKanTile がその牌を返すこと。</summary>
	[Fact]
	public void ChooseAddedKanTile_CandidateExists_ReturnsThatTile()
	{
		List<Tile> startingTiles =
		[
			new Tile(TileSuit.Pin, 1), new Tile(TileSuit.Pin, 1),
			new Tile(TileSuit.Man, 1), new Tile(TileSuit.Man, 1), new Tile(TileSuit.Man, 1),
			new Tile(TileSuit.Sou, 2), new Tile(TileSuit.Sou, 3), new Tile(TileSuit.Sou, 4),
			new Tile(TileSuit.Honor, 1), new Tile(TileSuit.Honor, 1),
			new Tile(TileSuit.Sou, 7), new Tile(TileSuit.Sou, 8), new Tile(TileSuit.Man, 9),
		];
		var eastHand = new Hand(startingTiles);
		eastHand.Pon(new Tile(TileSuit.Pin, 1), new Tile(TileSuit.Pin, 1), new Tile(TileSuit.Pin, 1));
		eastHand.Discard(new Tile(TileSuit.Man, 9));
		eastHand.Draw(new Tile(TileSuit.Pin, 1));
		var hands = new Dictionary<Seat, Hand>
		{
			[Seat.East] = eastHand,
			[Seat.South] = new Hand(CreateThirteenFillerTiles()),
			[Seat.West] = new Hand(CreateThirteenFillerTiles()),
			[Seat.North] = new Hand(CreateThirteenFillerTiles()),
		};
		var engine = new MahjongEngine(Wall.CreateShuffled(new Random(1)), hands, Seat.East, lastDiscard: null);

		Assert.Equal(new Tile(TileSuit.Pin, 1), _strategy.ChooseAddedKanTile(engine));
	}

	/// <summary>パス条件: 加槓候補が無い場合、ChooseAddedKanTile が null を返すこと。</summary>
	[Fact]
	public void ChooseAddedKanTile_NoCandidate_ReturnsNull()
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

		Assert.Null(_strategy.ChooseAddedKanTile(engine));
	}

	/// <summary>パス条件: 門前固定方針のため、ChoosePonTiles は常に null を返すこと。</summary>
	[Fact]
	public void ChoosePonTiles_AlwaysReturnsNull()
	{
		var engine = MahjongEngine.Start(new Random(1));

		Assert.Null(_strategy.ChoosePonTiles(engine, Seat.South));
	}

	/// <summary>パス条件: 門前固定方針のため、ChooseChiTiles は常に null を返すこと。</summary>
	[Fact]
	public void ChooseChiTiles_AlwaysReturnsNull()
	{
		var engine = MahjongEngine.Start(new Random(1));

		Assert.Null(_strategy.ChooseChiTiles(engine, Seat.South));
	}

	/// <summary>パス条件: 門前固定方針のため、ChooseOpenKanTiles は常に null を返すこと。</summary>
	[Fact]
	public void ChooseOpenKanTiles_AlwaysReturnsNull()
	{
		var engine = MahjongEngine.Start(new Random(1));

		Assert.Null(_strategy.ChooseOpenKanTiles(engine, Seat.South));
	}

	/// <summary>パス条件: ShouldTsumo は常に true を返すこと。</summary>
	[Fact]
	public void ShouldTsumo_AlwaysReturnsTrue()
	{
		var engine = MahjongEngine.Start(new Random(1));

		Assert.True(_strategy.ShouldTsumo(engine));
	}

	/// <summary>パス条件: ShouldRon は常に true を返すこと。</summary>
	[Fact]
	public void ShouldRon_AlwaysReturnsTrue()
	{
		var engine = MahjongEngine.Start(new Random(1));

		Assert.True(_strategy.ShouldRon(engine, Seat.South));
	}

	/// <summary>パス条件: ShouldDeclareKyuushuKyuuhai は常に true を返すこと。</summary>
	[Fact]
	public void ShouldDeclareKyuushuKyuuhai_AlwaysReturnsTrue()
	{
		var engine = MahjongEngine.Start(new Random(1));

		Assert.True(_strategy.ShouldDeclareKyuushuKyuuhai(engine));
	}

	/// <summary>
	/// パス条件（結合テスト）: 制御された牌山で複数巡ツモ・打牌を繰り返すと、シャンテン数が単調に改善
	/// （悪化しない）し、最終的に開始時よりシャンテン数が減っていること。
	/// </summary>
	[Fact]
	public void ChooseDiscard_RepeatedOverMultipleTurns_ShantenMonotonicallyImproves()
	{
		List<Tile> startingTiles =
		[
			new Tile(TileSuit.Man, 1), new Tile(TileSuit.Man, 2), new Tile(TileSuit.Man, 4),
			new Tile(TileSuit.Pin, 1), new Tile(TileSuit.Pin, 2), new Tile(TileSuit.Pin, 4),
			new Tile(TileSuit.Sou, 1), new Tile(TileSuit.Sou, 2), new Tile(TileSuit.Sou, 4),
			new Tile(TileSuit.Honor, 1), new Tile(TileSuit.Honor, 2),
			new Tile(TileSuit.Honor, 3), new Tile(TileSuit.Honor, 4),
		];
		var eastHand = new Hand(startingTiles);
		var hands = new Dictionary<Seat, Hand>
		{
			[Seat.East] = eastHand,
			[Seat.South] = new Hand(CreateThirteenFillerTiles()),
			[Seat.West] = new Hand(CreateThirteenFillerTiles()),
			[Seat.North] = new Hand(CreateThirteenFillerTiles()),
		};
		var filler = new Tile(TileSuit.Honor, 5);
		List<Tile> drawOrder =
		[
			new Tile(TileSuit.Man, 3), filler, filler, filler,
			new Tile(TileSuit.Pin, 3), filler, filler, filler,
			new Tile(TileSuit.Sou, 3), filler, filler, filler,
			new Tile(TileSuit.Honor, 1), filler, filler, filler,
		];
		drawOrder.Reverse();
		var wall = new Wall(drawOrder, deadWall: [new Tile(TileSuit.Honor, 6), new Tile(TileSuit.Honor, 6)]);
		var engine = new MahjongEngine(wall, hands, Seat.East, lastDiscard: null);

		var initialShanten = eastHand.CalculateShanten();
		var previousShanten = initialShanten;
		for (var i = 0; i < 4; i++)
		{
			engine.DrawForCurrentPlayer();
			var discard = _strategy.ChooseDiscard(engine);
			engine.Discard(discard);
			var currentShanten = eastHand.CalculateShanten();
			Assert.True(currentShanten <= previousShanten);
			previousShanten = currentShanten;

			for (var seat = 0; seat < 3; seat++)
			{
				engine.DrawForCurrentPlayer();
				engine.Discard(engine.Hands[engine.CurrentTurn].ConcealedTiles[^1]);
			}
		}

		Assert.True(previousShanten < initialShanten);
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
