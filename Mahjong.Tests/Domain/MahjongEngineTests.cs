using Mahjong.Core.Domain;

namespace Mahjong.Tests.Domain;

public class MahjongEngineTests
{
	/// <summary>
	/// パス条件: Start() に dealerSeat・roundWind・honbaCount・riichiStickPot・scores を指定すると、
	/// それぞれが新しい局に反映されること（局の推移で次局を組み立てるために使う）。
	/// </summary>
	[Fact]
	public void Start_WithNextHandParameters_ReflectsSpecifiedValues()
	{
		var scores = new Dictionary<Seat, int>
		{
			[Seat.East] = 28000,
			[Seat.South] = 26000,
			[Seat.West] = 23000,
			[Seat.North] = 23000,
		};

		var engine = MahjongEngine.Start(
			new Random(1), dealerSeat: Seat.South, roundWind: Seat.South, honbaCount: 2, riichiStickPot: 1000,
			scores: scores);

		Assert.Equal(Seat.South, engine.DealerSeat);
		Assert.Equal(Seat.South, engine.CurrentTurn);
		Assert.Equal(Seat.South, engine.RoundWind);
		Assert.Equal(2, engine.HonbaCount);
		Assert.Equal(1000, engine.RiichiStickPot);
		Assert.Equal(28000, engine.Scores[Seat.East]);
		Assert.Equal(26000, engine.Scores[Seat.South]);
	}

	/// <summary>パス条件: Start() 直後は CurrentTurn が East で、4人全員の Hands がそれぞれ13枚配られていること。</summary>
	[Fact]
	public void Start_DealsThirteenTilesToEachSeatAndStartsWithEast()
	{
		var engine = MahjongEngine.Start(new Random(1));

		Assert.Equal(Seat.East, engine.CurrentTurn);
		foreach (var seat in new[] { Seat.East, Seat.South, Seat.West, Seat.North })
		{
			Assert.Equal(13, engine.Hands[seat].ConcealedTiles.Count);
		}
	}

	/// <summary>パス条件: Start() 直後は Scores が4座席とも25000点で初期化されていること。</summary>
	[Fact]
	public void Start_InitializesScoresToTwentyFiveThousandForEachSeat()
	{
		var engine = MahjongEngine.Start(new Random(1));

		foreach (var seat in new[] { Seat.East, Seat.South, Seat.West, Seat.North })
		{
			Assert.Equal(25000, engine.Scores[seat]);
		}
	}

	/// <summary>パス条件: Start() で dealerSeat を指定しない場合、DealerSeat は Seat.East になること。</summary>
	[Fact]
	public void DealerSeat_DefaultsToEast()
	{
		var engine = MahjongEngine.Start(new Random(1));

		Assert.Equal(Seat.East, engine.DealerSeat);
	}

	/// <summary>パス条件: 内部コンストラクタで dealerSeat を指定すると、DealerSeat がその値になること。</summary>
	[Fact]
	public void DealerSeat_WhenSpecified_ReturnsSpecifiedSeat()
	{
		var hands = new Dictionary<Seat, Hand>
		{
			[Seat.East] = new Hand(CreateThirteenFillerTiles()),
			[Seat.South] = new Hand(CreateThirteenFillerTiles()),
			[Seat.West] = new Hand(CreateThirteenFillerTiles()),
			[Seat.North] = new Hand(CreateThirteenFillerTiles()),
		};
		var engine = new MahjongEngine(
			Wall.CreateShuffled(new Random(1)), hands, Seat.South, lastDiscard: null, dealerSeat: Seat.South);

		Assert.Equal(Seat.South, engine.DealerSeat);
	}

	/// <summary>パス条件: DrawForCurrentPlayer() で現在の手番のHandに1枚加わり、LiveWallCountが1減ること。</summary>
	[Fact]
	public void DrawForCurrentPlayer_AddsTileToCurrentHandAndReducesLiveWallCount()
	{
		var engine = MahjongEngine.Start(new Random(1));
		var liveWallCountBefore = engine.LiveWallCount;

		engine.DrawForCurrentPlayer();

		Assert.Equal(14, engine.Hands[engine.CurrentTurn].ConcealedTiles.Count);
		Assert.Equal(liveWallCountBefore - 1, engine.LiveWallCount);
	}

	/// <summary>パス条件: Discard() で現在の手番のHandから指定牌が取り除かれ、CurrentTurnが次の席（東→南）に進むこと。</summary>
	[Fact]
	public void Discard_RemovesTileFromCurrentHandAndAdvancesTurn()
	{
		var engine = MahjongEngine.Start(new Random(1));
		engine.DrawForCurrentPlayer();
		var drawnTile = engine.Hands[Seat.East].ConcealedTiles[^1];

		engine.Discard(drawnTile);

		Assert.Equal(13, engine.Hands[Seat.East].ConcealedTiles.Count);
		Assert.Equal(Seat.South, engine.CurrentTurn);
	}

	/// <summary>パス条件: 4回分のDrawForCurrentPlayer()→Discard()で手番が東→南→西→北→東と一巡すること。</summary>
	[Fact]
	public void FourTurns_CycleThroughAllSeatsBackToEast()
	{
		var engine = MahjongEngine.Start(new Random(1));
		Seat[] expectedOrder = [Seat.South, Seat.West, Seat.North, Seat.East];

		foreach (var expectedNext in expectedOrder)
		{
			engine.DrawForCurrentPlayer();
			var drawnTile = engine.Hands[engine.CurrentTurn].ConcealedTiles[^1];

			engine.Discard(drawnTile);

			Assert.Equal(expectedNext, engine.CurrentTurn);
		}
	}

	/// <summary>パス条件: Clone() で複製したエンジンに対する操作が元のエンジンに影響しないこと。</summary>
	[Fact]
	public void Clone_IsIndependentFromOriginal()
	{
		var engine = MahjongEngine.Start(new Random(1));
		var clone = engine.Clone();

		engine.DrawForCurrentPlayer();
		var drawnTile = engine.Hands[Seat.East].ConcealedTiles[^1];
		engine.Discard(drawnTile);

		Assert.Equal(Seat.South, engine.CurrentTurn);
		Assert.Equal(Seat.East, clone.CurrentTurn);
		Assert.Equal(13, clone.Hands[Seat.East].ConcealedTiles.Count);
		Assert.Equal(engine.LiveWallCount + 1, clone.LiveWallCount);
	}

	/// <summary>パス条件: ツモ和了成立後に Clone() すると、複製したエンジンにも WinningYaku が保持されること。</summary>
	[Fact]
	public void Clone_PreservesWinningYaku()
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
		eastHand.Draw(new Tile(TileSuit.Man, 9));
		var hands = new Dictionary<Seat, Hand>
		{
			[Seat.East] = eastHand,
			[Seat.South] = new Hand(CreateThirteenFillerTiles()),
			[Seat.West] = new Hand(CreateThirteenFillerTiles()),
			[Seat.North] = new Hand(CreateThirteenFillerTiles()),
		};
		var engine = new MahjongEngine(Wall.CreateShuffled(new Random(1)), hands, Seat.East, lastDiscard: null);
		engine.CallTsumo();

		var clone = engine.Clone();

		Assert.Contains(Yaku.Toitoitsu, clone.WinningYaku[Seat.East]);
	}

	/// <summary>パス条件: ツモ和了成立後に Clone() すると、複製したエンジンにも WinningHan が保持されること。</summary>
	[Fact]
	public void Clone_PreservesWinningHan()
	{
		List<Tile> startingTiles =
		[
			new Tile(TileSuit.Man, 2), new Tile(TileSuit.Man, 3), new Tile(TileSuit.Man, 4),
			new Tile(TileSuit.Pin, 3), new Tile(TileSuit.Pin, 4), new Tile(TileSuit.Pin, 5),
			new Tile(TileSuit.Sou, 5), new Tile(TileSuit.Sou, 6), new Tile(TileSuit.Sou, 7),
			new Tile(TileSuit.Man, 8), new Tile(TileSuit.Man, 8), new Tile(TileSuit.Man, 8),
			new Tile(TileSuit.Pin, 2),
		];
		var eastHand = new Hand(startingTiles);
		eastHand.Draw(new Tile(TileSuit.Honor, 7));
		eastHand.Discard(new Tile(TileSuit.Honor, 7));
		eastHand.Draw(new Tile(TileSuit.Pin, 2));
		var hands = new Dictionary<Seat, Hand>
		{
			[Seat.East] = eastHand,
			[Seat.South] = new Hand(CreateThirteenFillerTiles()),
			[Seat.West] = new Hand(CreateThirteenFillerTiles()),
			[Seat.North] = new Hand(CreateThirteenFillerTiles()),
		};
		var engine = new MahjongEngine(Wall.CreateShuffled(new Random(1)), hands, Seat.East, lastDiscard: null);
		engine.CallTsumo();

		var clone = engine.Clone();

		Assert.Equal(2, clone.WinningHan[Seat.East]);
	}

	/// <summary>パス条件: ツモ和了成立後に Clone() すると、複製したエンジンにも WinningFu が保持されること。</summary>
	[Fact]
	public void Clone_PreservesWinningFu()
	{
		List<Tile> startingTiles =
		[
			new Tile(TileSuit.Man, 2), new Tile(TileSuit.Man, 3), new Tile(TileSuit.Man, 4),
			new Tile(TileSuit.Pin, 3), new Tile(TileSuit.Pin, 4), new Tile(TileSuit.Pin, 5),
			new Tile(TileSuit.Sou, 5), new Tile(TileSuit.Sou, 6), new Tile(TileSuit.Sou, 7),
			new Tile(TileSuit.Man, 8), new Tile(TileSuit.Man, 8), new Tile(TileSuit.Man, 8),
			new Tile(TileSuit.Pin, 2),
		];
		var eastHand = new Hand(startingTiles);
		eastHand.Draw(new Tile(TileSuit.Honor, 7));
		eastHand.Discard(new Tile(TileSuit.Honor, 7));
		eastHand.Draw(new Tile(TileSuit.Pin, 2));
		var hands = new Dictionary<Seat, Hand>
		{
			[Seat.East] = eastHand,
			[Seat.South] = new Hand(CreateThirteenFillerTiles()),
			[Seat.West] = new Hand(CreateThirteenFillerTiles()),
			[Seat.North] = new Hand(CreateThirteenFillerTiles()),
		};
		var engine = new MahjongEngine(Wall.CreateShuffled(new Random(1)), hands, Seat.East, lastDiscard: null);
		engine.CallTsumo();

		var clone = engine.Clone();

		Assert.Equal(30, clone.WinningFu[Seat.East]);
	}

	/// <summary>パス条件: ツモ和了成立後に Clone() すると、複製したエンジンにも WinningPoints が保持されること。</summary>
	[Fact]
	public void Clone_PreservesWinningPoints()
	{
		List<Tile> startingTiles =
		[
			new Tile(TileSuit.Man, 2), new Tile(TileSuit.Man, 3), new Tile(TileSuit.Man, 4),
			new Tile(TileSuit.Pin, 3), new Tile(TileSuit.Pin, 4), new Tile(TileSuit.Pin, 5),
			new Tile(TileSuit.Sou, 5), new Tile(TileSuit.Sou, 6), new Tile(TileSuit.Sou, 7),
			new Tile(TileSuit.Man, 8), new Tile(TileSuit.Man, 8), new Tile(TileSuit.Man, 8),
			new Tile(TileSuit.Pin, 2),
		];
		var eastHand = new Hand(startingTiles);
		eastHand.Draw(new Tile(TileSuit.Honor, 7));
		eastHand.Discard(new Tile(TileSuit.Honor, 7));
		eastHand.Draw(new Tile(TileSuit.Pin, 2));
		var hands = new Dictionary<Seat, Hand>
		{
			[Seat.East] = eastHand,
			[Seat.South] = new Hand(CreateThirteenFillerTiles()),
			[Seat.West] = new Hand(CreateThirteenFillerTiles()),
			[Seat.North] = new Hand(CreateThirteenFillerTiles()),
		};
		var engine = new MahjongEngine(Wall.CreateShuffled(new Random(1)), hands, Seat.East, lastDiscard: null);
		engine.CallTsumo();

		var clone = engine.Clone();

		Assert.Equal(3000, clone.WinningPoints[Seat.East]);
	}

	/// <summary>パス条件: ツモ和了成立後に Clone() すると、複製したエンジンにも Scores が保持されること。</summary>
	[Fact]
	public void Clone_PreservesScores()
	{
		List<Tile> startingTiles =
		[
			new Tile(TileSuit.Man, 2), new Tile(TileSuit.Man, 3), new Tile(TileSuit.Man, 4),
			new Tile(TileSuit.Pin, 3), new Tile(TileSuit.Pin, 4), new Tile(TileSuit.Pin, 5),
			new Tile(TileSuit.Sou, 5), new Tile(TileSuit.Sou, 6), new Tile(TileSuit.Sou, 7),
			new Tile(TileSuit.Man, 8), new Tile(TileSuit.Man, 8), new Tile(TileSuit.Man, 8),
			new Tile(TileSuit.Pin, 2),
		];
		var eastHand = new Hand(startingTiles);
		eastHand.Draw(new Tile(TileSuit.Honor, 7));
		eastHand.Discard(new Tile(TileSuit.Honor, 7));
		eastHand.Draw(new Tile(TileSuit.Pin, 2));
		var hands = new Dictionary<Seat, Hand>
		{
			[Seat.East] = eastHand,
			[Seat.South] = new Hand(CreateThirteenFillerTiles()),
			[Seat.West] = new Hand(CreateThirteenFillerTiles()),
			[Seat.North] = new Hand(CreateThirteenFillerTiles()),
		};
		var engine = new MahjongEngine(Wall.CreateShuffled(new Random(1)), hands, Seat.East, lastDiscard: null);
		engine.CallTsumo();

		var clone = engine.Clone();

		Assert.Equal(28000, clone.Scores[Seat.East]);
		Assert.Equal(24000, clone.Scores[Seat.South]);
	}

	/// <summary>パス条件: Clone() 後も DealerSeat が保持されること。</summary>
	[Fact]
	public void Clone_PreservesDealerSeat()
	{
		var hands = new Dictionary<Seat, Hand>
		{
			[Seat.East] = new Hand(CreateThirteenFillerTiles()),
			[Seat.South] = new Hand(CreateThirteenFillerTiles()),
			[Seat.West] = new Hand(CreateThirteenFillerTiles()),
			[Seat.North] = new Hand(CreateThirteenFillerTiles()),
		};
		var engine = new MahjongEngine(
			Wall.CreateShuffled(new Random(1)), hands, Seat.South, lastDiscard: null, dealerSeat: Seat.South);

		var clone = engine.Clone();

		Assert.Equal(Seat.South, clone.DealerSeat);
	}

	/// <summary>パス条件: ダブロン成立後に Clone() すると、複製したエンジンにも Winners・WinningYaku が保持されること。</summary>
	[Fact]
	public void Clone_PreservesWinnersAndWinningYaku_AfterDoubleRon()
	{
		var discardedTile = new Tile(TileSuit.Man, 9);
		var hands = new Dictionary<Seat, Hand>
		{
			[Seat.East] = new Hand(
			[
				new Tile(TileSuit.Man, 1), new Tile(TileSuit.Man, 1), new Tile(TileSuit.Man, 1),
				new Tile(TileSuit.Pin, 2), new Tile(TileSuit.Pin, 2), new Tile(TileSuit.Pin, 2),
				new Tile(TileSuit.Sou, 3), new Tile(TileSuit.Sou, 3), new Tile(TileSuit.Sou, 3),
				new Tile(TileSuit.Honor, 1), new Tile(TileSuit.Honor, 1), new Tile(TileSuit.Honor, 1),
				new Tile(TileSuit.Man, 9),
			]),
			[Seat.South] = new Hand(
			[
				new Tile(TileSuit.Man, 4), new Tile(TileSuit.Man, 4), new Tile(TileSuit.Man, 4),
				new Tile(TileSuit.Pin, 5), new Tile(TileSuit.Pin, 5), new Tile(TileSuit.Pin, 5),
				new Tile(TileSuit.Sou, 6), new Tile(TileSuit.Sou, 6), new Tile(TileSuit.Sou, 6),
				new Tile(TileSuit.Honor, 2), new Tile(TileSuit.Honor, 2), new Tile(TileSuit.Honor, 2),
				new Tile(TileSuit.Man, 9),
			]),
			[Seat.West] = new Hand(CreateThirteenFillerTiles()),
			[Seat.North] = new Hand(CreateThirteenFillerTiles()),
		};
		var engine = new MahjongEngine(
			Wall.CreateShuffled(new Random(1)), hands, Seat.West, (discardedTile, Seat.North));
		engine.CallRon([Seat.East, Seat.South]);

		var clone = engine.Clone();

		Assert.Equal(2, clone.Winners.Count);
		Assert.Contains(Seat.East, clone.Winners);
		Assert.Contains(Seat.South, clone.Winners);
		Assert.Contains(Yaku.Toitoitsu, clone.WinningYaku[Seat.East]);
		Assert.Contains(Yaku.Toitoitsu, clone.WinningYaku[Seat.South]);
	}

	/// <summary>パス条件: トリプルロン（三家和）成立後に Clone() すると、複製したエンジンにも IsTripleRonDraw が保持されること。</summary>
	[Fact]
	public void Clone_PreservesIsTripleRonDraw()
	{
		var discardedTile = new Tile(TileSuit.Man, 9);
		var hands = new Dictionary<Seat, Hand>
		{
			[Seat.East] = new Hand(
			[
				new Tile(TileSuit.Man, 1), new Tile(TileSuit.Man, 1), new Tile(TileSuit.Man, 1),
				new Tile(TileSuit.Pin, 2), new Tile(TileSuit.Pin, 2), new Tile(TileSuit.Pin, 2),
				new Tile(TileSuit.Sou, 3), new Tile(TileSuit.Sou, 3), new Tile(TileSuit.Sou, 3),
				new Tile(TileSuit.Honor, 1), new Tile(TileSuit.Honor, 1), new Tile(TileSuit.Honor, 1),
				new Tile(TileSuit.Man, 9),
			]),
			[Seat.South] = new Hand(
			[
				new Tile(TileSuit.Man, 4), new Tile(TileSuit.Man, 4), new Tile(TileSuit.Man, 4),
				new Tile(TileSuit.Pin, 5), new Tile(TileSuit.Pin, 5), new Tile(TileSuit.Pin, 5),
				new Tile(TileSuit.Sou, 6), new Tile(TileSuit.Sou, 6), new Tile(TileSuit.Sou, 6),
				new Tile(TileSuit.Honor, 2), new Tile(TileSuit.Honor, 2), new Tile(TileSuit.Honor, 2),
				new Tile(TileSuit.Man, 9),
			]),
			[Seat.West] = new Hand(
			[
				new Tile(TileSuit.Pin, 1), new Tile(TileSuit.Pin, 1), new Tile(TileSuit.Pin, 1),
				new Tile(TileSuit.Pin, 4), new Tile(TileSuit.Pin, 4), new Tile(TileSuit.Pin, 4),
				new Tile(TileSuit.Sou, 1), new Tile(TileSuit.Sou, 1), new Tile(TileSuit.Sou, 1),
				new Tile(TileSuit.Honor, 3), new Tile(TileSuit.Honor, 3), new Tile(TileSuit.Honor, 3),
				new Tile(TileSuit.Man, 9),
			]),
			[Seat.North] = new Hand(CreateThirteenFillerTiles()),
		};
		var engine = new MahjongEngine(
			Wall.CreateShuffled(new Random(1)), hands, Seat.North, (discardedTile, Seat.North));
		engine.CallRon([Seat.East, Seat.South, Seat.West]);

		var clone = engine.Clone();

		Assert.True(clone.IsTripleRonDraw);
		Assert.Empty(clone.Winners);
	}

	/// <summary>
	/// パス条件: 四風連打（中途流局）成立後に Clone() すると、複製したエンジンにも IsSuufonRendaDraw が
	/// 保持されること（IsSuuchaRiichiDraw・IsKyuushuKyuuhaiDraw・IsSuukaikanDrawも同じ並びでClone()に
	/// 反映されていることの代表確認）。
	/// </summary>
	[Fact]
	public void Clone_PreservesIsSuufonRendaDraw()
	{
		var eastWind = new Tile(TileSuit.Honor, 1);
		var hands = new Dictionary<Seat, Hand>
		{
			[Seat.East] = CreateHandReadyToDiscardTile(eastWind),
			[Seat.South] = CreateHandReadyToDiscardTile(eastWind),
			[Seat.West] = CreateHandReadyToDiscardTile(eastWind),
			[Seat.North] = CreateHandReadyToDiscardTile(eastWind),
		};
		var engine = new MahjongEngine(Wall.CreateShuffled(new Random(1)), hands, Seat.East, lastDiscard: null);
		engine.Discard(eastWind);
		engine.Discard(eastWind);
		engine.Discard(eastWind);
		engine.Discard(eastWind);

		var clone = engine.Clone();

		Assert.True(clone.IsSuufonRendaDraw);
	}

	/// <summary>パス条件: Riichi() 後、手番が次の座席に進み、LastDiscard に打牌した牌と打牌者が記録されること。</summary>
	[Fact]
	public void Riichi_MovesTurnToNextSeatAndRecordsLastDiscard()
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
		var riichiTile = new Tile(TileSuit.Sou, 9);

		engine.Riichi(riichiTile);

		Assert.Equal(Seat.South, engine.CurrentTurn);
		Assert.Equal((riichiTile, Seat.East), engine.LastDiscard);
		Assert.True(engine.Hands[Seat.East].IsRiichi);
	}

	/// <summary>パス条件: Discard() 後、LastDiscard に打牌した牌と打牌者（座席）が記録されること。</summary>
	[Fact]
	public void Discard_RecordsLastDiscard()
	{
		var engine = MahjongEngine.Start(new Random(1));
		engine.DrawForCurrentPlayer();
		var drawnTile = engine.Hands[Seat.East].ConcealedTiles[^1];

		engine.Discard(drawnTile);

		Assert.Equal((drawnTile, Seat.East), engine.LastDiscard);
	}

	/// <summary>パス条件: DrawForCurrentPlayer() を呼ぶと LastDiscard が null にクリアされること（誰も鳴かなかった扱い）。</summary>
	[Fact]
	public void DrawForCurrentPlayer_ClearsLastDiscard()
	{
		var engine = MahjongEngine.Start(new Random(1));
		engine.DrawForCurrentPlayer();
		var drawnTile = engine.Hands[Seat.East].ConcealedTiles[^1];
		engine.Discard(drawnTile);

		engine.DrawForCurrentPlayer();

		Assert.Null(engine.LastDiscard);
	}

	/// <summary>
	/// パス条件: 他家が直前の捨て牌に対してポンを宣言すると、
	/// その家のHand.Meldsに追加され、CurrentTurnがポンした家に移ること。
	/// </summary>
	[Fact]
	public void CallPon_ByOtherSeat_AddsMeldAndMovesTurnToCaller()
	{
		var discardedTile = new Tile(TileSuit.Pin, 9);
		var hands = new Dictionary<Seat, Hand>
		{
			[Seat.East] = new Hand(CreateThirteenFillerTiles()),
			[Seat.South] = new Hand(
			[
				discardedTile, discardedTile,
				new Tile(TileSuit.Man, 1), new Tile(TileSuit.Man, 2), new Tile(TileSuit.Man, 3),
				new Tile(TileSuit.Man, 4), new Tile(TileSuit.Man, 5), new Tile(TileSuit.Man, 6),
				new Tile(TileSuit.Man, 7), new Tile(TileSuit.Man, 8), new Tile(TileSuit.Man, 9),
				new Tile(TileSuit.Pin, 1), new Tile(TileSuit.Pin, 2),
			]),
			[Seat.West] = new Hand(CreateThirteenFillerTiles()),
			[Seat.North] = new Hand(CreateThirteenFillerTiles()),
		};
		var engine = new MahjongEngine(
			Wall.CreateShuffled(new Random(1)), hands, Seat.South, (discardedTile, Seat.East));

		engine.CallPon(Seat.South, discardedTile, discardedTile);

		var meld = Assert.Single(engine.Hands[Seat.South].Melds);
		Assert.Equal(MeldType.Pon, meld.Type);
		Assert.Equal(Seat.South, engine.CurrentTurn);
		Assert.Null(engine.LastDiscard);
	}

	/// <summary>パス条件: 自分の捨て牌に対して自分でポンしようとすると ArgumentException になること。</summary>
	[Fact]
	public void CallPon_BySameSeatAsDiscarder_Throws()
	{
		var discardedTile = new Tile(TileSuit.Pin, 9);
		var hands = new Dictionary<Seat, Hand>
		{
			[Seat.East] = new Hand(
			[
				discardedTile, discardedTile,
				new Tile(TileSuit.Man, 1), new Tile(TileSuit.Man, 2), new Tile(TileSuit.Man, 3),
				new Tile(TileSuit.Man, 4), new Tile(TileSuit.Man, 5), new Tile(TileSuit.Man, 6),
				new Tile(TileSuit.Man, 7), new Tile(TileSuit.Man, 8), new Tile(TileSuit.Man, 9),
				new Tile(TileSuit.Pin, 1), new Tile(TileSuit.Pin, 2),
			]),
			[Seat.South] = new Hand(CreateThirteenFillerTiles()),
			[Seat.West] = new Hand(CreateThirteenFillerTiles()),
			[Seat.North] = new Hand(CreateThirteenFillerTiles()),
		};
		var engine = new MahjongEngine(
			Wall.CreateShuffled(new Random(1)), hands, Seat.South, (discardedTile, Seat.East));

		Assert.Throws<ArgumentException>(() => engine.CallPon(Seat.East, discardedTile, discardedTile));
	}

	/// <summary>パス条件: LastDiscardが無い状態でCallPon()を呼ぶと InvalidOperationException になること。</summary>
	[Fact]
	public void CallPon_WithoutLastDiscard_Throws()
	{
		var engine = MahjongEngine.Start(new Random(1));
		engine.DrawForCurrentPlayer();
		var pinOne = new Tile(TileSuit.Pin, 1);

		Assert.Throws<InvalidOperationException>(() => engine.CallPon(Seat.South, pinOne, pinOne));
	}

	/// <summary>
	/// パス条件: 上家（打牌者の下家＝NextSeat(打牌者)）がチーを宣言すると、
	/// Hand.Meldsに追加され、CurrentTurnがチーした家に移ること。
	/// </summary>
	[Fact]
	public void CallChi_ByNextSeat_AddsMeldAndMovesTurnToCaller()
	{
		var discardedTile = new Tile(TileSuit.Sou, 1);
		var hands = new Dictionary<Seat, Hand>
		{
			[Seat.East] = new Hand(CreateThirteenFillerTiles()),
			[Seat.South] = new Hand(
			[
				new Tile(TileSuit.Sou, 2), new Tile(TileSuit.Sou, 3),
				new Tile(TileSuit.Man, 1), new Tile(TileSuit.Man, 2), new Tile(TileSuit.Man, 3),
				new Tile(TileSuit.Man, 4), new Tile(TileSuit.Man, 5), new Tile(TileSuit.Man, 6),
				new Tile(TileSuit.Man, 7), new Tile(TileSuit.Man, 8), new Tile(TileSuit.Man, 9),
				new Tile(TileSuit.Pin, 1), new Tile(TileSuit.Pin, 2),
			]),
			[Seat.West] = new Hand(CreateThirteenFillerTiles()),
			[Seat.North] = new Hand(CreateThirteenFillerTiles()),
		};
		var engine = new MahjongEngine(
			Wall.CreateShuffled(new Random(1)), hands, Seat.South, (discardedTile, Seat.East));

		engine.CallChi(Seat.South, new Tile(TileSuit.Sou, 2), new Tile(TileSuit.Sou, 3));

		var meld = Assert.Single(engine.Hands[Seat.South].Melds);
		Assert.Equal(MeldType.Chi, meld.Type);
		Assert.Equal(Seat.South, engine.CurrentTurn);
		Assert.Null(engine.LastDiscard);
	}

	/// <summary>パス条件: 上家以外（対面・下家側）がチーしようとすると ArgumentException になること。</summary>
	[Fact]
	public void CallChi_ByNonNextSeat_Throws()
	{
		var discardedTile = new Tile(TileSuit.Sou, 1);
		var hands = new Dictionary<Seat, Hand>
		{
			[Seat.East] = new Hand(CreateThirteenFillerTiles()),
			[Seat.South] = new Hand(CreateThirteenFillerTiles()),
			[Seat.West] = new Hand(
			[
				new Tile(TileSuit.Sou, 2), new Tile(TileSuit.Sou, 3),
				new Tile(TileSuit.Man, 1), new Tile(TileSuit.Man, 2), new Tile(TileSuit.Man, 3),
				new Tile(TileSuit.Man, 4), new Tile(TileSuit.Man, 5), new Tile(TileSuit.Man, 6),
				new Tile(TileSuit.Man, 7), new Tile(TileSuit.Man, 8), new Tile(TileSuit.Man, 9),
				new Tile(TileSuit.Pin, 1), new Tile(TileSuit.Pin, 2),
			]),
			[Seat.North] = new Hand(CreateThirteenFillerTiles()),
		};
		var engine = new MahjongEngine(
			Wall.CreateShuffled(new Random(1)), hands, Seat.South, (discardedTile, Seat.East));

		Assert.Throws<ArgumentException>(
			() => engine.CallChi(Seat.West, new Tile(TileSuit.Sou, 2), new Tile(TileSuit.Sou, 3)));
	}

	/// <summary>
	/// パス条件: 鳴き成立後、鳴いた家がDiscard()すると、そこからさらに次の席へ手番が進むこと
	/// （本来の手番順をスキップして鳴いた家から再開することの確認）。
	/// </summary>
	[Fact]
	public void AfterCall_Discard_AdvancesFromCallerSkippingOriginalOrder()
	{
		var discardedTile = new Tile(TileSuit.Pin, 9);
		var hands = new Dictionary<Seat, Hand>
		{
			[Seat.East] = new Hand(CreateThirteenFillerTiles()),
			[Seat.South] = new Hand(CreateThirteenFillerTiles()),
			[Seat.West] = new Hand(
			[
				discardedTile, discardedTile,
				new Tile(TileSuit.Man, 1), new Tile(TileSuit.Man, 2), new Tile(TileSuit.Man, 3),
				new Tile(TileSuit.Man, 4), new Tile(TileSuit.Man, 5), new Tile(TileSuit.Man, 6),
				new Tile(TileSuit.Man, 7), new Tile(TileSuit.Man, 8), new Tile(TileSuit.Man, 9),
				new Tile(TileSuit.Pin, 1), new Tile(TileSuit.Pin, 2),
			]),
			[Seat.North] = new Hand(CreateThirteenFillerTiles()),
		};
		var engine = new MahjongEngine(
			Wall.CreateShuffled(new Random(1)), hands, Seat.South, (discardedTile, Seat.East));

		engine.CallPon(Seat.West, discardedTile, discardedTile);
		engine.Discard(new Tile(TileSuit.Man, 1));

		Assert.Equal(Seat.North, engine.CurrentTurn);
	}

	/// <summary>パス条件: 2人が同じ捨て牌に対して同時にロンを宣言すると、頭跳ねせず両者ともWinnersに含まれること（ダブロン）。</summary>
	[Fact]
	public void CallRon_TwoCallers_BothIncludedInWinners()
	{
		var discardedTile = new Tile(TileSuit.Man, 9);
		var hands = new Dictionary<Seat, Hand>
		{
			[Seat.East] = new Hand(
			[
				new Tile(TileSuit.Man, 1), new Tile(TileSuit.Man, 1), new Tile(TileSuit.Man, 1),
				new Tile(TileSuit.Pin, 2), new Tile(TileSuit.Pin, 2), new Tile(TileSuit.Pin, 2),
				new Tile(TileSuit.Sou, 3), new Tile(TileSuit.Sou, 3), new Tile(TileSuit.Sou, 3),
				new Tile(TileSuit.Honor, 1), new Tile(TileSuit.Honor, 1), new Tile(TileSuit.Honor, 1),
				new Tile(TileSuit.Man, 9),
			]),
			[Seat.South] = new Hand(
			[
				new Tile(TileSuit.Man, 4), new Tile(TileSuit.Man, 4), new Tile(TileSuit.Man, 4),
				new Tile(TileSuit.Pin, 5), new Tile(TileSuit.Pin, 5), new Tile(TileSuit.Pin, 5),
				new Tile(TileSuit.Sou, 6), new Tile(TileSuit.Sou, 6), new Tile(TileSuit.Sou, 6),
				new Tile(TileSuit.Honor, 2), new Tile(TileSuit.Honor, 2), new Tile(TileSuit.Honor, 2),
				new Tile(TileSuit.Man, 9),
			]),
			[Seat.West] = new Hand(CreateThirteenFillerTiles()),
			[Seat.North] = new Hand(CreateThirteenFillerTiles()),
		};
		var engine = new MahjongEngine(
			Wall.CreateShuffled(new Random(1)), hands, Seat.West, (discardedTile, Seat.North));

		engine.CallRon([Seat.East, Seat.South]);

		Assert.Equal(2, engine.Winners.Count);
		Assert.Contains(Seat.East, engine.Winners);
		Assert.Contains(Seat.South, engine.Winners);
	}

	/// <summary>パス条件: ダブロン成立時、和了者ごとにWinningYakuが各自の手牌に基づいて設定されること。</summary>
	[Fact]
	public void CallRon_TwoCallers_SetsWinningYakuPerCaller()
	{
		var discardedTile = new Tile(TileSuit.Man, 9);
		var hands = new Dictionary<Seat, Hand>
		{
			[Seat.East] = new Hand(
			[
				new Tile(TileSuit.Man, 1), new Tile(TileSuit.Man, 1), new Tile(TileSuit.Man, 1),
				new Tile(TileSuit.Pin, 2), new Tile(TileSuit.Pin, 2), new Tile(TileSuit.Pin, 2),
				new Tile(TileSuit.Sou, 3), new Tile(TileSuit.Sou, 3), new Tile(TileSuit.Sou, 3),
				new Tile(TileSuit.Honor, 1), new Tile(TileSuit.Honor, 1), new Tile(TileSuit.Honor, 1),
				new Tile(TileSuit.Man, 9),
			]),
			[Seat.South] = new Hand(
			[
				new Tile(TileSuit.Man, 4), new Tile(TileSuit.Man, 4), new Tile(TileSuit.Man, 4),
				new Tile(TileSuit.Pin, 5), new Tile(TileSuit.Pin, 5), new Tile(TileSuit.Pin, 5),
				new Tile(TileSuit.Sou, 6), new Tile(TileSuit.Sou, 6), new Tile(TileSuit.Sou, 6),
				new Tile(TileSuit.Honor, 2), new Tile(TileSuit.Honor, 2), new Tile(TileSuit.Honor, 2),
				new Tile(TileSuit.Man, 9),
			]),
			[Seat.West] = new Hand(CreateThirteenFillerTiles()),
			[Seat.North] = new Hand(CreateThirteenFillerTiles()),
		};
		var engine = new MahjongEngine(
			Wall.CreateShuffled(new Random(1)), hands, Seat.West, (discardedTile, Seat.North));

		engine.CallRon([Seat.East, Seat.South]);

		Assert.Contains(Yaku.Toitoitsu, engine.WinningYaku[Seat.East]);
		Assert.Contains(Yaku.Toitoitsu, engine.WinningYaku[Seat.South]);
	}

	/// <summary>
	/// パス条件: ロン牌が3つ目の刻子を完成させる場合、その刻子は暗刻に数えられないため
	/// WinningYaku に Yaku.Sanankou が含まれないこと。
	/// </summary>
	[Fact]
	public void CallRon_RonTileCompletesThirdTriplet_WinningYakuDoesNotContainSanankou()
	{
		var discardedTile = new Tile(TileSuit.Man, 1);
		var hands = new Dictionary<Seat, Hand>
		{
			[Seat.East] = new Hand(CreateThirteenFillerTiles()),
			[Seat.South] = new Hand(
			[
				new Tile(TileSuit.Man, 1), new Tile(TileSuit.Man, 1),
				new Tile(TileSuit.Pin, 2), new Tile(TileSuit.Pin, 2), new Tile(TileSuit.Pin, 2),
				new Tile(TileSuit.Sou, 3), new Tile(TileSuit.Sou, 3), new Tile(TileSuit.Sou, 3),
				new Tile(TileSuit.Man, 5), new Tile(TileSuit.Man, 6), new Tile(TileSuit.Man, 7),
				new Tile(TileSuit.Man, 9), new Tile(TileSuit.Man, 9),
			]),
			[Seat.West] = new Hand(CreateThirteenFillerTiles()),
			[Seat.North] = new Hand(CreateThirteenFillerTiles()),
		};
		var engine = new MahjongEngine(
			Wall.CreateShuffled(new Random(1)), hands, Seat.South, (discardedTile, Seat.East));

		engine.CallRon(Seat.South);

		Assert.DoesNotContain(Yaku.Sanankou, engine.WinningYaku[Seat.South]);
	}

	/// <summary>
	/// パス条件: 同じ3暗刻の手をツモで和了した場合、全ての暗刻が数えられるため
	/// WinningYaku に Yaku.Sanankou が含まれること。
	/// </summary>
	[Fact]
	public void CallTsumo_ThreeConcealedTriplets_WinningYakuContainsSanankou()
	{
		List<Tile> startingTiles =
		[
			new Tile(TileSuit.Man, 1), new Tile(TileSuit.Man, 1),
			new Tile(TileSuit.Pin, 2), new Tile(TileSuit.Pin, 2), new Tile(TileSuit.Pin, 2),
			new Tile(TileSuit.Sou, 3), new Tile(TileSuit.Sou, 3), new Tile(TileSuit.Sou, 3),
			new Tile(TileSuit.Man, 5), new Tile(TileSuit.Man, 6), new Tile(TileSuit.Man, 7),
			new Tile(TileSuit.Man, 9), new Tile(TileSuit.Man, 9),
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

		engine.CallTsumo();

		Assert.Contains(Yaku.Sanankou, engine.WinningYaku[Seat.East]);
	}

	/// <summary>
	/// パス条件: 3人が同じ捨て牌に対して同時にロンを宣言すると、IsTripleRonDraw が true になり、
	/// Winners は空のままであること（三家和）。
	/// </summary>
	[Fact]
	public void CallRon_ThreeCallers_SetsIsTripleRonDrawAndWinnersRemainsEmpty()
	{
		var discardedTile = new Tile(TileSuit.Man, 9);
		var hands = new Dictionary<Seat, Hand>
		{
			[Seat.East] = new Hand(
			[
				new Tile(TileSuit.Man, 1), new Tile(TileSuit.Man, 1), new Tile(TileSuit.Man, 1),
				new Tile(TileSuit.Pin, 2), new Tile(TileSuit.Pin, 2), new Tile(TileSuit.Pin, 2),
				new Tile(TileSuit.Sou, 3), new Tile(TileSuit.Sou, 3), new Tile(TileSuit.Sou, 3),
				new Tile(TileSuit.Honor, 1), new Tile(TileSuit.Honor, 1), new Tile(TileSuit.Honor, 1),
				new Tile(TileSuit.Man, 9),
			]),
			[Seat.South] = new Hand(
			[
				new Tile(TileSuit.Man, 4), new Tile(TileSuit.Man, 4), new Tile(TileSuit.Man, 4),
				new Tile(TileSuit.Pin, 5), new Tile(TileSuit.Pin, 5), new Tile(TileSuit.Pin, 5),
				new Tile(TileSuit.Sou, 6), new Tile(TileSuit.Sou, 6), new Tile(TileSuit.Sou, 6),
				new Tile(TileSuit.Honor, 2), new Tile(TileSuit.Honor, 2), new Tile(TileSuit.Honor, 2),
				new Tile(TileSuit.Man, 9),
			]),
			[Seat.West] = new Hand(
			[
				new Tile(TileSuit.Pin, 1), new Tile(TileSuit.Pin, 1), new Tile(TileSuit.Pin, 1),
				new Tile(TileSuit.Pin, 4), new Tile(TileSuit.Pin, 4), new Tile(TileSuit.Pin, 4),
				new Tile(TileSuit.Sou, 1), new Tile(TileSuit.Sou, 1), new Tile(TileSuit.Sou, 1),
				new Tile(TileSuit.Honor, 3), new Tile(TileSuit.Honor, 3), new Tile(TileSuit.Honor, 3),
				new Tile(TileSuit.Man, 9),
			]),
			[Seat.North] = new Hand(CreateThirteenFillerTiles()),
		};
		var engine = new MahjongEngine(
			Wall.CreateShuffled(new Random(1)), hands, Seat.North, (discardedTile, Seat.North));

		engine.CallRon([Seat.East, Seat.South, Seat.West]);

		Assert.True(engine.IsTripleRonDraw);
		Assert.Empty(engine.Winners);
	}

	/// <summary>パス条件: CallRon(callers) に空のリストを渡すと ArgumentException になること。</summary>
	[Fact]
	public void CallRon_EmptyCallers_Throws()
	{
		var discardedTile = new Tile(TileSuit.Man, 9);
		var hands = new Dictionary<Seat, Hand>
		{
			[Seat.East] = new Hand(CreateThirteenFillerTiles()),
			[Seat.South] = new Hand(CreateThirteenFillerTiles()),
			[Seat.West] = new Hand(CreateThirteenFillerTiles()),
			[Seat.North] = new Hand(CreateThirteenFillerTiles()),
		};
		var engine = new MahjongEngine(
			Wall.CreateShuffled(new Random(1)), hands, Seat.South, (discardedTile, Seat.East));

		Assert.Throws<ArgumentException>(() => engine.CallRon([]));
	}

	/// <summary>パス条件: CallRon(callers) に同じ座席を複数回指定すると ArgumentException になること。</summary>
	[Fact]
	public void CallRon_DuplicateCallers_Throws()
	{
		var discardedTile = new Tile(TileSuit.Man, 9);
		var hands = new Dictionary<Seat, Hand>
		{
			[Seat.East] = new Hand(CreateThirteenFillerTiles()),
			[Seat.South] = new Hand(CreateThirteenFillerTiles()),
			[Seat.West] = new Hand(CreateThirteenFillerTiles()),
			[Seat.North] = new Hand(CreateThirteenFillerTiles()),
		};
		var engine = new MahjongEngine(
			Wall.CreateShuffled(new Random(1)), hands, Seat.South, (discardedTile, Seat.East));

		Assert.Throws<ArgumentException>(() => engine.CallRon([Seat.South, Seat.South]));
	}

	/// <summary>
	/// パス条件: CallRon(callers) の複数座席のうち、いずれかが打牌者自身の場合 ArgumentException になること。
	/// </summary>
	[Fact]
	public void CallRon_CallersIncludeDiscarder_Throws()
	{
		var discardedTile = new Tile(TileSuit.Man, 9);
		var hands = new Dictionary<Seat, Hand>
		{
			[Seat.East] = new Hand(CreateThirteenFillerTiles()),
			[Seat.South] = new Hand(
			[
				new Tile(TileSuit.Man, 1), new Tile(TileSuit.Man, 1), new Tile(TileSuit.Man, 1),
				new Tile(TileSuit.Pin, 2), new Tile(TileSuit.Pin, 2), new Tile(TileSuit.Pin, 2),
				new Tile(TileSuit.Sou, 3), new Tile(TileSuit.Sou, 3), new Tile(TileSuit.Sou, 3),
				new Tile(TileSuit.Honor, 1), new Tile(TileSuit.Honor, 1), new Tile(TileSuit.Honor, 1),
				new Tile(TileSuit.Man, 9),
			]),
			[Seat.West] = new Hand(CreateThirteenFillerTiles()),
			[Seat.North] = new Hand(CreateThirteenFillerTiles()),
		};
		var engine = new MahjongEngine(
			Wall.CreateShuffled(new Random(1)), hands, Seat.West, (discardedTile, Seat.East));

		Assert.Throws<ArgumentException>(() => engine.CallRon([Seat.South, Seat.East]));
	}

	/// <summary>
	/// パス条件: CallRon(callers) の複数座席のうち、いずれかの手牌が捨て牌を加えても和了形にならない場合、
	/// ArgumentException になり、Winners が変化しないこと（All-or-nothingの検証確認）。
	/// </summary>
	[Fact]
	public void CallRon_OneOfMultipleCallersHandDoesNotComplete_ThrowsAndWinnersRemainsEmpty()
	{
		var discardedTile = new Tile(TileSuit.Man, 9);
		var hands = new Dictionary<Seat, Hand>
		{
			[Seat.East] = new Hand(CreateThirteenFillerTiles()),
			[Seat.South] = new Hand(
			[
				new Tile(TileSuit.Man, 1), new Tile(TileSuit.Man, 1), new Tile(TileSuit.Man, 1),
				new Tile(TileSuit.Pin, 2), new Tile(TileSuit.Pin, 2), new Tile(TileSuit.Pin, 2),
				new Tile(TileSuit.Sou, 3), new Tile(TileSuit.Sou, 3), new Tile(TileSuit.Sou, 3),
				new Tile(TileSuit.Honor, 1), new Tile(TileSuit.Honor, 1), new Tile(TileSuit.Honor, 1),
				new Tile(TileSuit.Man, 9),
			]),
			[Seat.West] = new Hand(CreateThirteenFillerTiles()),
			[Seat.North] = new Hand(CreateThirteenFillerTiles()),
		};
		var engine = new MahjongEngine(
			Wall.CreateShuffled(new Random(1)), hands, Seat.North, (discardedTile, Seat.East));

		Assert.Throws<ArgumentException>(() => engine.CallRon([Seat.South, Seat.West]));
		Assert.Empty(engine.Winners);
	}

	/// <summary>
	/// パス条件: 自分の待ち牌（両面待ち: 3m/6m）を過去に自分で捨てていた場合、もう一方の待ち牌が出ても
	/// ロンすると ArgumentException になること（通常フリテン）。
	/// </summary>
	[Fact]
	public void CallRon_DiscardFuriten_Throws()
	{
		var southHand = new Hand(CreateRyanmenTenpaiTiles());
		southHand.Draw(new Tile(TileSuit.Man, 3));
		southHand.Discard(new Tile(TileSuit.Man, 3));
		var hands = new Dictionary<Seat, Hand>
		{
			[Seat.East] = new Hand(CreateThirteenFillerTiles()),
			[Seat.South] = southHand,
			[Seat.West] = new Hand(CreateThirteenFillerTiles()),
			[Seat.North] = new Hand(CreateThirteenFillerTiles()),
		};
		var engine = new MahjongEngine(
			Wall.CreateShuffled(new Random(1)), hands, Seat.South, (new Tile(TileSuit.Man, 6), Seat.East));

		Assert.Throws<ArgumentException>(() => engine.CallRon(Seat.South));
	}

	/// <summary>
	/// パス条件: 他家のポンによりロン可能な牌（3m）を見送った場合、同巡内であれば別の待ち牌（6m）が出ても
	/// ロンすると ArgumentException になること（同巡内フリテン）。
	/// </summary>
	[Fact]
	public void CallRon_TemporaryFuritenAfterMissedRon_Throws()
	{
		var manThree = new Tile(TileSuit.Man, 3);
		var manSix = new Tile(TileSuit.Man, 6);
		var southHand = new Hand(CreateRyanmenTenpaiTiles());
		List<Tile> westTiles =
		[
			manThree, manThree, manSix,
			new Tile(TileSuit.Pin, 4), new Tile(TileSuit.Pin, 5), new Tile(TileSuit.Pin, 6),
			new Tile(TileSuit.Pin, 7), new Tile(TileSuit.Pin, 8), new Tile(TileSuit.Pin, 9),
			new Tile(TileSuit.Sou, 4), new Tile(TileSuit.Sou, 5), new Tile(TileSuit.Sou, 6),
			new Tile(TileSuit.Sou, 7),
		];
		var hands = new Dictionary<Seat, Hand>
		{
			[Seat.East] = new Hand(CreateThirteenFillerTiles()),
			[Seat.South] = southHand,
			[Seat.West] = new Hand(westTiles),
			[Seat.North] = new Hand(CreateThirteenFillerTiles()),
		};
		var engine = new MahjongEngine(Wall.CreateShuffled(new Random(1)), hands, Seat.West, (manThree, Seat.East));
		engine.CallPon(Seat.West, manThree, manThree);
		engine.Discard(manSix);

		Assert.Throws<ArgumentException>(() => engine.CallRon(Seat.South));
	}

	/// <summary>
	/// パス条件: 同巡内フリテンは自分が打牌すればクリアされ、以降は待ち牌が出ればロンできること。
	/// </summary>
	[Fact]
	public void CallRon_AfterOwnDiscardClearsTemporaryFuriten_Succeeds()
	{
		var southHand = new Hand(CreateRyanmenTenpaiTiles());
		southHand.Draw(new Tile(TileSuit.Honor, 7));
		List<Tile> westTiles =
		[
			new Tile(TileSuit.Man, 3),
			new Tile(TileSuit.Pin, 4), new Tile(TileSuit.Pin, 5), new Tile(TileSuit.Pin, 6),
			new Tile(TileSuit.Pin, 7), new Tile(TileSuit.Pin, 8), new Tile(TileSuit.Pin, 9),
			new Tile(TileSuit.Sou, 4), new Tile(TileSuit.Sou, 5), new Tile(TileSuit.Sou, 6),
			new Tile(TileSuit.Sou, 7), new Tile(TileSuit.Sou, 8), new Tile(TileSuit.Sou, 9),
		];
		var hands = new Dictionary<Seat, Hand>
		{
			[Seat.East] = new Hand(CreateThirteenFillerTiles()),
			[Seat.South] = southHand,
			[Seat.West] = new Hand(westTiles),
			[Seat.North] = new Hand(CreateThirteenFillerTiles()),
		};
		var engine = new MahjongEngine(
			Wall.CreateShuffled(new Random(1)), hands, Seat.South, lastDiscard: null,
			temporarilyFuritenSeats: [Seat.South]);
		engine.Discard(new Tile(TileSuit.Honor, 7));
		engine.DrawForCurrentPlayer();
		engine.Discard(new Tile(TileSuit.Man, 3));

		engine.CallRon(Seat.South);

		Assert.Contains(Seat.South, engine.Winners);
	}

	/// <summary>
	/// パス条件: リーチ後フリテン（永続）は自分の打牌後もクリアされず、以降ずっとロン不可のままであること。
	/// </summary>
	[Fact]
	public void CallRon_PermanentFuritenAfterRiichi_RemainsThrowsAfterOwnDiscard()
	{
		var southHand = new Hand(CreateRyanmenTenpaiTiles());
		southHand.Draw(new Tile(TileSuit.Honor, 7));
		List<Tile> westTiles =
		[
			new Tile(TileSuit.Man, 3),
			new Tile(TileSuit.Pin, 4), new Tile(TileSuit.Pin, 5), new Tile(TileSuit.Pin, 6),
			new Tile(TileSuit.Pin, 7), new Tile(TileSuit.Pin, 8), new Tile(TileSuit.Pin, 9),
			new Tile(TileSuit.Sou, 4), new Tile(TileSuit.Sou, 5), new Tile(TileSuit.Sou, 6),
			new Tile(TileSuit.Sou, 7), new Tile(TileSuit.Sou, 8), new Tile(TileSuit.Sou, 9),
		];
		var hands = new Dictionary<Seat, Hand>
		{
			[Seat.East] = new Hand(CreateThirteenFillerTiles()),
			[Seat.South] = southHand,
			[Seat.West] = new Hand(westTiles),
			[Seat.North] = new Hand(CreateThirteenFillerTiles()),
		};
		var engine = new MahjongEngine(
			Wall.CreateShuffled(new Random(1)), hands, Seat.South, lastDiscard: null,
			temporarilyFuritenSeats: [Seat.South], permanentlyFuritenSeats: [Seat.South]);
		engine.Discard(new Tile(TileSuit.Honor, 7));
		engine.DrawForCurrentPlayer();
		engine.Discard(new Tile(TileSuit.Man, 3));

		Assert.Throws<ArgumentException>(() => engine.CallRon(Seat.South));
	}

	private static List<Tile> CreateRyanmenTenpaiTiles() =>
	[
		new Tile(TileSuit.Man, 1), new Tile(TileSuit.Man, 2), new Tile(TileSuit.Man, 3),
		new Tile(TileSuit.Pin, 1), new Tile(TileSuit.Pin, 2), new Tile(TileSuit.Pin, 3),
		new Tile(TileSuit.Sou, 1), new Tile(TileSuit.Sou, 2), new Tile(TileSuit.Sou, 3),
		new Tile(TileSuit.Honor, 1), new Tile(TileSuit.Honor, 1),
		new Tile(TileSuit.Man, 4), new Tile(TileSuit.Man, 5),
	];

	/// <summary>パス条件: 他家の捨て牌が自分の和了牌のときロンを宣言すると、Winnerがその家になること。</summary>
	[Fact]
	public void CallRon_WhenHandCompletesWithDiscardedTile_SetsWinner()
	{
		var discardedTile = new Tile(TileSuit.Man, 9);
		var hands = new Dictionary<Seat, Hand>
		{
			[Seat.East] = new Hand(CreateThirteenFillerTiles()),
			[Seat.South] = new Hand(
			[
				new Tile(TileSuit.Man, 1), new Tile(TileSuit.Man, 1), new Tile(TileSuit.Man, 1),
				new Tile(TileSuit.Pin, 2), new Tile(TileSuit.Pin, 2), new Tile(TileSuit.Pin, 2),
				new Tile(TileSuit.Sou, 3), new Tile(TileSuit.Sou, 3), new Tile(TileSuit.Sou, 3),
				new Tile(TileSuit.Honor, 1), new Tile(TileSuit.Honor, 1), new Tile(TileSuit.Honor, 1),
				new Tile(TileSuit.Man, 9),
			]),
			[Seat.West] = new Hand(CreateThirteenFillerTiles()),
			[Seat.North] = new Hand(CreateThirteenFillerTiles()),
		};
		var engine = new MahjongEngine(
			Wall.CreateShuffled(new Random(1)), hands, Seat.South, (discardedTile, Seat.East));

		engine.CallRon(Seat.South);

		Assert.Equal([Seat.South], engine.Winners);
	}

	/// <summary>パス条件: 他家の捨て牌が自分の和了牌のときロンを宣言すると、WinningYaku に成立した役が設定されること。</summary>
	[Fact]
	public void CallRon_WhenHandCompletesWithDiscardedTile_SetsWinningYaku()
	{
		var discardedTile = new Tile(TileSuit.Man, 9);
		var hands = new Dictionary<Seat, Hand>
		{
			[Seat.East] = new Hand(CreateThirteenFillerTiles()),
			[Seat.South] = new Hand(
			[
				new Tile(TileSuit.Man, 1), new Tile(TileSuit.Man, 1), new Tile(TileSuit.Man, 1),
				new Tile(TileSuit.Pin, 2), new Tile(TileSuit.Pin, 2), new Tile(TileSuit.Pin, 2),
				new Tile(TileSuit.Sou, 3), new Tile(TileSuit.Sou, 3), new Tile(TileSuit.Sou, 3),
				new Tile(TileSuit.Honor, 1), new Tile(TileSuit.Honor, 1), new Tile(TileSuit.Honor, 1),
				new Tile(TileSuit.Man, 9),
			]),
			[Seat.West] = new Hand(CreateThirteenFillerTiles()),
			[Seat.North] = new Hand(CreateThirteenFillerTiles()),
		};
		var engine = new MahjongEngine(
			Wall.CreateShuffled(new Random(1)), hands, Seat.South, (discardedTile, Seat.East));

		engine.CallRon(Seat.South);

		Assert.Contains(Yaku.Toitoitsu, engine.WinningYaku[Seat.South]);
	}

	/// <summary>パス条件: 通常役でロン和了した場合、WinningHan に正しい翻数が設定されること。</summary>
	[Fact]
	public void CallRon_MenzenTanyao_SetsWinningHan()
	{
		var discardedTile = new Tile(TileSuit.Pin, 2);
		var hands = new Dictionary<Seat, Hand>
		{
			[Seat.East] = new Hand(CreateThirteenFillerTiles()),
			[Seat.South] = new Hand(
			[
				new Tile(TileSuit.Man, 2), new Tile(TileSuit.Man, 3), new Tile(TileSuit.Man, 4),
				new Tile(TileSuit.Pin, 3), new Tile(TileSuit.Pin, 4), new Tile(TileSuit.Pin, 5),
				new Tile(TileSuit.Sou, 5), new Tile(TileSuit.Sou, 6), new Tile(TileSuit.Sou, 7),
				new Tile(TileSuit.Man, 8), new Tile(TileSuit.Man, 8), new Tile(TileSuit.Man, 8),
				new Tile(TileSuit.Pin, 2),
			]),
			[Seat.West] = new Hand(CreateThirteenFillerTiles()),
			[Seat.North] = new Hand(CreateThirteenFillerTiles()),
		};
		var engine = new MahjongEngine(
			Wall.CreateShuffled(new Random(1)), hands, Seat.South, (discardedTile, Seat.East));

		engine.CallRon(Seat.South);

		Assert.Equal([Yaku.Tanyao], engine.WinningYaku[Seat.South]);
		Assert.Equal(1, engine.WinningHan[Seat.South]);
	}

	/// <summary>
	/// パス条件: リーチ宣言後にロン和了した場合、WinningYaku に Yaku.Riichi が含まれ、
	/// WinningHan にリーチ分の1翻が加算されること（Tanyao=1 + Riichi=1 = 2）。
	/// </summary>
	[Fact]
	public void CallRon_AfterRiichi_WinningYakuAndWinningHanIncludeRiichi()
	{
		var discardedTile = new Tile(TileSuit.Pin, 2);
		var southHand = new Hand(
		[
			new Tile(TileSuit.Man, 2), new Tile(TileSuit.Man, 3), new Tile(TileSuit.Man, 4),
			new Tile(TileSuit.Pin, 3), new Tile(TileSuit.Pin, 4), new Tile(TileSuit.Pin, 5),
			new Tile(TileSuit.Sou, 5), new Tile(TileSuit.Sou, 6), new Tile(TileSuit.Sou, 7),
			new Tile(TileSuit.Man, 8), new Tile(TileSuit.Man, 8), new Tile(TileSuit.Man, 8),
			new Tile(TileSuit.Pin, 9),
		]);
		southHand.Draw(discardedTile);
		southHand.Riichi(new Tile(TileSuit.Pin, 9));
		var hands = new Dictionary<Seat, Hand>
		{
			[Seat.East] = new Hand(CreateThirteenFillerTiles()),
			[Seat.South] = southHand,
			[Seat.West] = new Hand(CreateThirteenFillerTiles()),
			[Seat.North] = new Hand(CreateThirteenFillerTiles()),
		};
		var wall = new Wall(
			liveWall: [new Tile(TileSuit.Sou, 9)],
			deadWall: [new Tile(TileSuit.Honor, 5), new Tile(TileSuit.Honor, 1)]);
		var engine = new MahjongEngine(wall, hands, Seat.South, (discardedTile, Seat.East));

		engine.CallRon(Seat.South);

		Assert.Contains(Yaku.Riichi, engine.WinningYaku[Seat.South]);
		Assert.Equal(2, engine.WinningHan[Seat.South]);
	}

	/// <summary>パス条件: 通常役でロン和了した場合、WinningFu に正しい符が設定されること。</summary>
	[Fact]
	public void CallRon_MenzenTanyao_SetsWinningFu()
	{
		var discardedTile = new Tile(TileSuit.Pin, 2);
		var hands = new Dictionary<Seat, Hand>
		{
			[Seat.East] = new Hand(CreateThirteenFillerTiles()),
			[Seat.South] = new Hand(
			[
				new Tile(TileSuit.Man, 2), new Tile(TileSuit.Man, 3), new Tile(TileSuit.Man, 4),
				new Tile(TileSuit.Pin, 3), new Tile(TileSuit.Pin, 4), new Tile(TileSuit.Pin, 5),
				new Tile(TileSuit.Sou, 5), new Tile(TileSuit.Sou, 6), new Tile(TileSuit.Sou, 7),
				new Tile(TileSuit.Man, 8), new Tile(TileSuit.Man, 8), new Tile(TileSuit.Man, 8),
				new Tile(TileSuit.Pin, 2),
			]),
			[Seat.West] = new Hand(CreateThirteenFillerTiles()),
			[Seat.North] = new Hand(CreateThirteenFillerTiles()),
		};
		var engine = new MahjongEngine(
			Wall.CreateShuffled(new Random(1)), hands, Seat.South, (discardedTile, Seat.East));

		engine.CallRon(Seat.South);

		Assert.Equal(40, engine.WinningFu[Seat.South]);
	}

	/// <summary>
	/// パス条件: 子がロン和了した場合、WinningPoints に正しい点数が設定されること
	/// （1翻40符・子 → 基本点320、*4=1280→1300点）。
	/// </summary>
	[Fact]
	public void CallRon_NonDealer_SetsWinningPoints()
	{
		var discardedTile = new Tile(TileSuit.Pin, 2);
		var hands = new Dictionary<Seat, Hand>
		{
			[Seat.East] = new Hand(CreateThirteenFillerTiles()),
			[Seat.South] = new Hand(
			[
				new Tile(TileSuit.Man, 2), new Tile(TileSuit.Man, 3), new Tile(TileSuit.Man, 4),
				new Tile(TileSuit.Pin, 3), new Tile(TileSuit.Pin, 4), new Tile(TileSuit.Pin, 5),
				new Tile(TileSuit.Sou, 5), new Tile(TileSuit.Sou, 6), new Tile(TileSuit.Sou, 7),
				new Tile(TileSuit.Man, 8), new Tile(TileSuit.Man, 8), new Tile(TileSuit.Man, 8),
				new Tile(TileSuit.Pin, 2),
			]),
			[Seat.West] = new Hand(CreateThirteenFillerTiles()),
			[Seat.North] = new Hand(CreateThirteenFillerTiles()),
		};
		var engine = new MahjongEngine(
			Wall.CreateShuffled(new Random(1)), hands, Seat.South, (discardedTile, Seat.East));

		engine.CallRon(Seat.South);

		Assert.Equal(1300, engine.WinningPoints[Seat.South]);
	}

	/// <summary>
	/// パス条件: 子がロン和了した場合、和了者（南）の持ち点が1300点増え、捨て牌者（東）の持ち点が
	/// 同額減ること。
	/// </summary>
	[Fact]
	public void CallRon_NonDealer_UpdatesScores()
	{
		var discardedTile = new Tile(TileSuit.Pin, 2);
		var hands = new Dictionary<Seat, Hand>
		{
			[Seat.East] = new Hand(CreateThirteenFillerTiles()),
			[Seat.South] = new Hand(
			[
				new Tile(TileSuit.Man, 2), new Tile(TileSuit.Man, 3), new Tile(TileSuit.Man, 4),
				new Tile(TileSuit.Pin, 3), new Tile(TileSuit.Pin, 4), new Tile(TileSuit.Pin, 5),
				new Tile(TileSuit.Sou, 5), new Tile(TileSuit.Sou, 6), new Tile(TileSuit.Sou, 7),
				new Tile(TileSuit.Man, 8), new Tile(TileSuit.Man, 8), new Tile(TileSuit.Man, 8),
				new Tile(TileSuit.Pin, 2),
			]),
			[Seat.West] = new Hand(CreateThirteenFillerTiles()),
			[Seat.North] = new Hand(CreateThirteenFillerTiles()),
		};
		var engine = new MahjongEngine(
			Wall.CreateShuffled(new Random(1)), hands, Seat.South, (discardedTile, Seat.East));

		engine.CallRon(Seat.South);

		Assert.Equal(26300, engine.Scores[Seat.South]);
		Assert.Equal(23700, engine.Scores[Seat.East]);
	}

	/// <summary>
	/// パス条件: 親（東家）がロン和了した場合、WinningPoints に正しい点数が設定されること
	/// （1翻40符・親 → 基本点320、*6=1920→2000点。子のロン（1300点）と異なる倍率であることの確認）。
	/// </summary>
	[Fact]
	public void CallRon_Dealer_SetsWinningPoints()
	{
		var discardedTile = new Tile(TileSuit.Pin, 2);
		var hands = new Dictionary<Seat, Hand>
		{
			[Seat.East] = new Hand(
			[
				new Tile(TileSuit.Man, 2), new Tile(TileSuit.Man, 3), new Tile(TileSuit.Man, 4),
				new Tile(TileSuit.Pin, 3), new Tile(TileSuit.Pin, 4), new Tile(TileSuit.Pin, 5),
				new Tile(TileSuit.Sou, 5), new Tile(TileSuit.Sou, 6), new Tile(TileSuit.Sou, 7),
				new Tile(TileSuit.Man, 8), new Tile(TileSuit.Man, 8), new Tile(TileSuit.Man, 8),
				new Tile(TileSuit.Pin, 2),
			]),
			[Seat.South] = new Hand(CreateThirteenFillerTiles()),
			[Seat.West] = new Hand(CreateThirteenFillerTiles()),
			[Seat.North] = new Hand(CreateThirteenFillerTiles()),
		};
		var engine = new MahjongEngine(
			Wall.CreateShuffled(new Random(1)), hands, Seat.North, (discardedTile, Seat.North));

		engine.CallRon(Seat.East);

		Assert.Equal(2000, engine.WinningPoints[Seat.East]);
	}

	/// <summary>
	/// パス条件: 親（東家）がロン和了した場合、和了者（東）の持ち点が2000点増え、捨て牌者（北）の
	/// 持ち点が同額減ること（子のロン（1300点）と異なる倍率であることの確認）。
	/// </summary>
	[Fact]
	public void CallRon_Dealer_UpdatesScores()
	{
		var discardedTile = new Tile(TileSuit.Pin, 2);
		var hands = new Dictionary<Seat, Hand>
		{
			[Seat.East] = new Hand(
			[
				new Tile(TileSuit.Man, 2), new Tile(TileSuit.Man, 3), new Tile(TileSuit.Man, 4),
				new Tile(TileSuit.Pin, 3), new Tile(TileSuit.Pin, 4), new Tile(TileSuit.Pin, 5),
				new Tile(TileSuit.Sou, 5), new Tile(TileSuit.Sou, 6), new Tile(TileSuit.Sou, 7),
				new Tile(TileSuit.Man, 8), new Tile(TileSuit.Man, 8), new Tile(TileSuit.Man, 8),
				new Tile(TileSuit.Pin, 2),
			]),
			[Seat.South] = new Hand(CreateThirteenFillerTiles()),
			[Seat.West] = new Hand(CreateThirteenFillerTiles()),
			[Seat.North] = new Hand(CreateThirteenFillerTiles()),
		};
		var engine = new MahjongEngine(
			Wall.CreateShuffled(new Random(1)), hands, Seat.North, (discardedTile, Seat.North));

		engine.CallRon(Seat.East);

		Assert.Equal(27000, engine.Scores[Seat.East]);
		Assert.Equal(23000, engine.Scores[Seat.North]);
	}

	/// <summary>
	/// パス条件: ダブロン成立時、捨て牌者（西）の持ち点が両方の和了者（東2000点・南1300点）への
	/// 支払い合計（3300点）分減ること。
	/// </summary>
	[Fact]
	public void CallRon_TwoCallers_DiscarderPaysSumOfBothWinners()
	{
		var discardedTile = new Tile(TileSuit.Pin, 2);
		List<Tile> tanyaoTiles =
		[
			new Tile(TileSuit.Man, 2), new Tile(TileSuit.Man, 3), new Tile(TileSuit.Man, 4),
			new Tile(TileSuit.Pin, 3), new Tile(TileSuit.Pin, 4), new Tile(TileSuit.Pin, 5),
			new Tile(TileSuit.Sou, 5), new Tile(TileSuit.Sou, 6), new Tile(TileSuit.Sou, 7),
			new Tile(TileSuit.Man, 8), new Tile(TileSuit.Man, 8), new Tile(TileSuit.Man, 8),
			new Tile(TileSuit.Pin, 2),
		];
		var hands = new Dictionary<Seat, Hand>
		{
			[Seat.East] = new Hand(tanyaoTiles),
			[Seat.South] = new Hand(tanyaoTiles),
			[Seat.West] = new Hand(CreateThirteenFillerTiles()),
			[Seat.North] = new Hand(CreateThirteenFillerTiles()),
		};
		var engine = new MahjongEngine(
			Wall.CreateShuffled(new Random(1)), hands, Seat.West, (discardedTile, Seat.West));

		engine.CallRon([Seat.East, Seat.South]);

		Assert.Equal(27000, engine.Scores[Seat.East]);
		Assert.Equal(26300, engine.Scores[Seat.South]);
		Assert.Equal(21700, engine.Scores[Seat.West]);
		Assert.Equal(25000, engine.Scores[Seat.North]);
	}

	/// <summary>パス条件: 役満（国士無双）でロン和了した場合、子の役満点(8000*4=32000)が WinningPoints に設定されること。</summary>
	[Fact]
	public void CallRon_Kokushi_SetsWinningPoints()
	{
		var discardedTile = new Tile(TileSuit.Honor, 7);
		var hands = new Dictionary<Seat, Hand>
		{
			[Seat.East] = new Hand(CreateThirteenFillerTiles()),
			[Seat.South] = new Hand(
			[
				new Tile(TileSuit.Man, 1), new Tile(TileSuit.Man, 9),
				new Tile(TileSuit.Pin, 1), new Tile(TileSuit.Pin, 9),
				new Tile(TileSuit.Sou, 1), new Tile(TileSuit.Sou, 9),
				new Tile(TileSuit.Honor, 1), new Tile(TileSuit.Honor, 2), new Tile(TileSuit.Honor, 3),
				new Tile(TileSuit.Honor, 4), new Tile(TileSuit.Honor, 5), new Tile(TileSuit.Honor, 6),
				new Tile(TileSuit.Honor, 7),
			]),
			[Seat.West] = new Hand(CreateThirteenFillerTiles()),
			[Seat.North] = new Hand(CreateThirteenFillerTiles()),
		};
		var engine = new MahjongEngine(
			Wall.CreateShuffled(new Random(1)), hands, Seat.South, (discardedTile, Seat.East));

		engine.CallRon(Seat.South);

		Assert.Equal([Yaku.Kokushi], engine.WinningYaku[Seat.South]);
		Assert.Equal(32000, engine.WinningPoints[Seat.South]);
	}

	/// <summary>パス条件: ダブロン成立時、和了者ごとに異なる翻数が正しく WinningHan に設定されること。</summary>
	[Fact]
	public void CallRon_TwoCallers_SetsDifferentWinningHanPerCaller()
	{
		var discardedTile = new Tile(TileSuit.Pin, 5);
		var hands = new Dictionary<Seat, Hand>
		{
			[Seat.East] = new Hand(
			[
				new Tile(TileSuit.Man, 2), new Tile(TileSuit.Man, 3), new Tile(TileSuit.Man, 4),
				new Tile(TileSuit.Man, 6), new Tile(TileSuit.Man, 7), new Tile(TileSuit.Man, 8),
				new Tile(TileSuit.Sou, 3), new Tile(TileSuit.Sou, 4), new Tile(TileSuit.Sou, 5),
				new Tile(TileSuit.Sou, 6), new Tile(TileSuit.Sou, 7), new Tile(TileSuit.Sou, 8),
				new Tile(TileSuit.Pin, 5),
			]),
			[Seat.South] = new Hand(
			[
				new Tile(TileSuit.Man, 3), new Tile(TileSuit.Man, 3), new Tile(TileSuit.Man, 3),
				new Tile(TileSuit.Sou, 6), new Tile(TileSuit.Sou, 6), new Tile(TileSuit.Sou, 6),
				new Tile(TileSuit.Man, 7), new Tile(TileSuit.Man, 7), new Tile(TileSuit.Man, 7),
				new Tile(TileSuit.Pin, 5), new Tile(TileSuit.Pin, 5),
				new Tile(TileSuit.Sou, 4), new Tile(TileSuit.Sou, 4),
			]),
			[Seat.West] = new Hand(CreateThirteenFillerTiles()),
			[Seat.North] = new Hand(CreateThirteenFillerTiles()),
		};
		var engine = new MahjongEngine(
			Wall.CreateShuffled(new Random(1)), hands, Seat.West, (discardedTile, Seat.North));

		engine.CallRon([Seat.East, Seat.South]);

		Assert.Equal([Yaku.Tanyao], engine.WinningYaku[Seat.East]);
		Assert.Equal(1, engine.WinningHan[Seat.East]);
		Assert.Equal(5, engine.WinningHan[Seat.South]);
	}

	/// <summary>
	/// パス条件: ダブロン成立時、和了者ごとに異なる符が正しく WinningFu に設定されること
	/// （東家は和了牌Pin5がPin3,4待ちの両面完成のため待ちの符0符。南家は和了牌Pin5がPin5,5の対子から
	/// 刻子を完成させる（シャンポン待ち）ため待ちの符0符だが、暗刻3つ分の符で東家より高くなる）。
	/// </summary>
	[Fact]
	public void CallRon_TwoCallers_SetsDifferentWinningFuPerCaller()
	{
		var discardedTile = new Tile(TileSuit.Pin, 5);
		var hands = new Dictionary<Seat, Hand>
		{
			[Seat.East] = new Hand(
			[
				new Tile(TileSuit.Man, 2), new Tile(TileSuit.Man, 3), new Tile(TileSuit.Man, 4),
				new Tile(TileSuit.Man, 6), new Tile(TileSuit.Man, 7), new Tile(TileSuit.Man, 8),
				new Tile(TileSuit.Sou, 3), new Tile(TileSuit.Sou, 4), new Tile(TileSuit.Sou, 5),
				new Tile(TileSuit.Pin, 3), new Tile(TileSuit.Pin, 4),
				new Tile(TileSuit.Sou, 6), new Tile(TileSuit.Sou, 6),
			]),
			[Seat.South] = new Hand(
			[
				new Tile(TileSuit.Man, 3), new Tile(TileSuit.Man, 3), new Tile(TileSuit.Man, 3),
				new Tile(TileSuit.Sou, 6), new Tile(TileSuit.Sou, 6), new Tile(TileSuit.Sou, 6),
				new Tile(TileSuit.Man, 7), new Tile(TileSuit.Man, 7), new Tile(TileSuit.Man, 7),
				new Tile(TileSuit.Pin, 5), new Tile(TileSuit.Pin, 5),
				new Tile(TileSuit.Sou, 4), new Tile(TileSuit.Sou, 4),
			]),
			[Seat.West] = new Hand(CreateThirteenFillerTiles()),
			[Seat.North] = new Hand(CreateThirteenFillerTiles()),
		};
		var engine = new MahjongEngine(
			Wall.CreateShuffled(new Random(1)), hands, Seat.West, (discardedTile, Seat.North));

		engine.CallRon([Seat.East, Seat.South]);

		Assert.Equal(30, engine.WinningFu[Seat.East]);
		Assert.Equal(50, engine.WinningFu[Seat.South]);
	}

	/// <summary>パス条件: 役満（国士無双）でロン和了した場合、WinningHan にその座席のエントリが無いこと。</summary>
	[Fact]
	public void CallRon_Kokushi_WinningHanHasNoEntry()
	{
		var discardedTile = new Tile(TileSuit.Honor, 7);
		var hands = new Dictionary<Seat, Hand>
		{
			[Seat.East] = new Hand(CreateThirteenFillerTiles()),
			[Seat.South] = new Hand(
			[
				new Tile(TileSuit.Man, 1), new Tile(TileSuit.Man, 9),
				new Tile(TileSuit.Pin, 1), new Tile(TileSuit.Pin, 9),
				new Tile(TileSuit.Sou, 1), new Tile(TileSuit.Sou, 9),
				new Tile(TileSuit.Honor, 1), new Tile(TileSuit.Honor, 2), new Tile(TileSuit.Honor, 3),
				new Tile(TileSuit.Honor, 4), new Tile(TileSuit.Honor, 5), new Tile(TileSuit.Honor, 6),
				new Tile(TileSuit.Honor, 7),
			]),
			[Seat.West] = new Hand(CreateThirteenFillerTiles()),
			[Seat.North] = new Hand(CreateThirteenFillerTiles()),
		};
		var engine = new MahjongEngine(
			Wall.CreateShuffled(new Random(1)), hands, Seat.South, (discardedTile, Seat.East));

		engine.CallRon(Seat.South);

		Assert.Equal([Yaku.Kokushi], engine.WinningYaku[Seat.South]);
		Assert.False(engine.WinningHan.ContainsKey(Seat.South));
	}

	/// <summary>パス条件: 役満（国士無双）でロン和了した場合、WinningFu にその座席のエントリが無いこと。</summary>
	[Fact]
	public void CallRon_Kokushi_WinningFuHasNoEntry()
	{
		var discardedTile = new Tile(TileSuit.Honor, 7);
		var hands = new Dictionary<Seat, Hand>
		{
			[Seat.East] = new Hand(CreateThirteenFillerTiles()),
			[Seat.South] = new Hand(
			[
				new Tile(TileSuit.Man, 1), new Tile(TileSuit.Man, 9),
				new Tile(TileSuit.Pin, 1), new Tile(TileSuit.Pin, 9),
				new Tile(TileSuit.Sou, 1), new Tile(TileSuit.Sou, 9),
				new Tile(TileSuit.Honor, 1), new Tile(TileSuit.Honor, 2), new Tile(TileSuit.Honor, 3),
				new Tile(TileSuit.Honor, 4), new Tile(TileSuit.Honor, 5), new Tile(TileSuit.Honor, 6),
				new Tile(TileSuit.Honor, 7),
			]),
			[Seat.West] = new Hand(CreateThirteenFillerTiles()),
			[Seat.North] = new Hand(CreateThirteenFillerTiles()),
		};
		var engine = new MahjongEngine(
			Wall.CreateShuffled(new Random(1)), hands, Seat.South, (discardedTile, Seat.East));

		engine.CallRon(Seat.South);

		Assert.Equal([Yaku.Kokushi], engine.WinningYaku[Seat.South]);
		Assert.False(engine.WinningFu.ContainsKey(Seat.South));
	}

	/// <summary>パス条件: 自分の捨て牌に対して自分でロンしようとすると ArgumentException になること。</summary>
	[Fact]
	public void CallRon_BySameSeatAsDiscarder_Throws()
	{
		var discardedTile = new Tile(TileSuit.Man, 9);
		var hands = new Dictionary<Seat, Hand>
		{
			[Seat.East] = new Hand(
			[
				new Tile(TileSuit.Man, 1), new Tile(TileSuit.Man, 1), new Tile(TileSuit.Man, 1),
				new Tile(TileSuit.Pin, 2), new Tile(TileSuit.Pin, 2), new Tile(TileSuit.Pin, 2),
				new Tile(TileSuit.Sou, 3), new Tile(TileSuit.Sou, 3), new Tile(TileSuit.Sou, 3),
				new Tile(TileSuit.Honor, 1), new Tile(TileSuit.Honor, 1), new Tile(TileSuit.Honor, 1),
				new Tile(TileSuit.Man, 9),
			]),
			[Seat.South] = new Hand(CreateThirteenFillerTiles()),
			[Seat.West] = new Hand(CreateThirteenFillerTiles()),
			[Seat.North] = new Hand(CreateThirteenFillerTiles()),
		};
		var engine = new MahjongEngine(
			Wall.CreateShuffled(new Random(1)), hands, Seat.South, (discardedTile, Seat.East));

		Assert.Throws<ArgumentException>(() => engine.CallRon(Seat.East));
	}

	/// <summary>パス条件: 手牌がロン牌を加えても完成しない場合、CallRon() が ArgumentException になること。</summary>
	[Fact]
	public void CallRon_HandDoesNotComplete_Throws()
	{
		var discardedTile = new Tile(TileSuit.Sou, 9);
		var hands = new Dictionary<Seat, Hand>
		{
			[Seat.East] = new Hand(CreateThirteenFillerTiles()),
			[Seat.South] = new Hand(CreateThirteenFillerTiles()),
			[Seat.West] = new Hand(CreateThirteenFillerTiles()),
			[Seat.North] = new Hand(CreateThirteenFillerTiles()),
		};
		var engine = new MahjongEngine(
			Wall.CreateShuffled(new Random(1)), hands, Seat.South, (discardedTile, Seat.East));

		Assert.Throws<ArgumentException>(() => engine.CallRon(Seat.South));
	}

	/// <summary>パス条件: LastDiscardが無い状態でCallRon()を呼ぶと InvalidOperationException になること。</summary>
	[Fact]
	public void CallRon_WithoutLastDiscard_Throws()
	{
		var engine = MahjongEngine.Start(new Random(1));
		engine.DrawForCurrentPlayer();

		Assert.Throws<InvalidOperationException>(() => engine.CallRon(Seat.South));
	}

	/// <summary>パス条件: 現在の手番の手牌がツモ和了形の場合、CallTsumo() で Winner が現在の手番になること。</summary>
	[Fact]
	public void CallTsumo_WhenHandIsComplete_SetsWinner()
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
		eastHand.Draw(new Tile(TileSuit.Man, 9));
		var hands = new Dictionary<Seat, Hand>
		{
			[Seat.East] = eastHand,
			[Seat.South] = new Hand(CreateThirteenFillerTiles()),
			[Seat.West] = new Hand(CreateThirteenFillerTiles()),
			[Seat.North] = new Hand(CreateThirteenFillerTiles()),
		};
		var engine = new MahjongEngine(Wall.CreateShuffled(new Random(1)), hands, Seat.East, lastDiscard: null);

		engine.CallTsumo();

		Assert.Equal([Seat.East], engine.Winners);
	}

	/// <summary>パス条件: 現在の手番の手牌がツモ和了形の場合、CallTsumo() で WinningYaku に成立した役が設定されること。</summary>
	[Fact]
	public void CallTsumo_WhenHandIsComplete_SetsWinningYaku()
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
		eastHand.Draw(new Tile(TileSuit.Man, 9));
		var hands = new Dictionary<Seat, Hand>
		{
			[Seat.East] = eastHand,
			[Seat.South] = new Hand(CreateThirteenFillerTiles()),
			[Seat.West] = new Hand(CreateThirteenFillerTiles()),
			[Seat.North] = new Hand(CreateThirteenFillerTiles()),
		};
		var engine = new MahjongEngine(Wall.CreateShuffled(new Random(1)), hands, Seat.East, lastDiscard: null);

		engine.CallTsumo();

		Assert.Contains(Yaku.Toitoitsu, engine.WinningYaku[Seat.East]);
	}

	/// <summary>パス条件: 通常役（門前）でツモ和了した場合、WinningHan に正しい翻数が設定されること。</summary>
	[Fact]
	public void CallTsumo_MenzenTanyao_SetsWinningHan()
	{
		List<Tile> startingTiles =
		[
			new Tile(TileSuit.Man, 2), new Tile(TileSuit.Man, 3), new Tile(TileSuit.Man, 4),
			new Tile(TileSuit.Pin, 3), new Tile(TileSuit.Pin, 4), new Tile(TileSuit.Pin, 5),
			new Tile(TileSuit.Sou, 5), new Tile(TileSuit.Sou, 6), new Tile(TileSuit.Sou, 7),
			new Tile(TileSuit.Man, 8), new Tile(TileSuit.Man, 8), new Tile(TileSuit.Man, 8),
			new Tile(TileSuit.Pin, 2),
		];
		var eastHand = new Hand(startingTiles);
		eastHand.Draw(new Tile(TileSuit.Honor, 7));
		eastHand.Discard(new Tile(TileSuit.Honor, 7));
		eastHand.Draw(new Tile(TileSuit.Pin, 2));
		var hands = new Dictionary<Seat, Hand>
		{
			[Seat.East] = eastHand,
			[Seat.South] = new Hand(CreateThirteenFillerTiles()),
			[Seat.West] = new Hand(CreateThirteenFillerTiles()),
			[Seat.North] = new Hand(CreateThirteenFillerTiles()),
		};
		var engine = new MahjongEngine(Wall.CreateShuffled(new Random(1)), hands, Seat.East, lastDiscard: null);

		engine.CallTsumo();

		Assert.Equal([Yaku.Tanyao, Yaku.MenzenTsumo], engine.WinningYaku[Seat.East]);
		Assert.Equal(2, engine.WinningHan[Seat.East]);
	}

	/// <summary>
	/// パス条件: 門前でツモ和了した場合、WinningYaku に Yaku.MenzenTsumo が含まれ、
	/// WinningHan に門前清自摸和分の1翻が加算されること（Tanyao=1 + MenzenTsumo=1 = 2）。
	/// </summary>
	[Fact]
	public void CallTsumo_Menzen_WinningYakuAndWinningHanIncludeMenzenTsumo()
	{
		List<Tile> startingTiles =
		[
			new Tile(TileSuit.Man, 2), new Tile(TileSuit.Man, 3), new Tile(TileSuit.Man, 4),
			new Tile(TileSuit.Pin, 3), new Tile(TileSuit.Pin, 4), new Tile(TileSuit.Pin, 5),
			new Tile(TileSuit.Sou, 5), new Tile(TileSuit.Sou, 6), new Tile(TileSuit.Sou, 7),
			new Tile(TileSuit.Man, 8), new Tile(TileSuit.Man, 8), new Tile(TileSuit.Man, 8),
			new Tile(TileSuit.Pin, 2),
		];
		var eastHand = new Hand(startingTiles);
		eastHand.Draw(new Tile(TileSuit.Honor, 7));
		eastHand.Discard(new Tile(TileSuit.Honor, 7));
		eastHand.Draw(new Tile(TileSuit.Pin, 2));
		var hands = new Dictionary<Seat, Hand>
		{
			[Seat.East] = eastHand,
			[Seat.South] = new Hand(CreateThirteenFillerTiles()),
			[Seat.West] = new Hand(CreateThirteenFillerTiles()),
			[Seat.North] = new Hand(CreateThirteenFillerTiles()),
		};
		var engine = new MahjongEngine(Wall.CreateShuffled(new Random(1)), hands, Seat.East, lastDiscard: null);

		engine.CallTsumo();

		Assert.Contains(Yaku.MenzenTsumo, engine.WinningYaku[Seat.East]);
		Assert.Equal(2, engine.WinningHan[Seat.East]);
	}

	/// <summary>
	/// パス条件: 門前でも和了牌がロン牌の場合、WinningYaku に Yaku.MenzenTsumo が含まれないこと
	/// （ツモとの対比。Tanyaoのみで1翻）。
	/// </summary>
	[Fact]
	public void CallRon_Menzen_WinningYakuDoesNotIncludeMenzenTsumo()
	{
		var discardedTile = new Tile(TileSuit.Pin, 2);
		var hands = new Dictionary<Seat, Hand>
		{
			[Seat.East] = new Hand(CreateThirteenFillerTiles()),
			[Seat.South] = new Hand(
			[
				new Tile(TileSuit.Man, 2), new Tile(TileSuit.Man, 3), new Tile(TileSuit.Man, 4),
				new Tile(TileSuit.Pin, 3), new Tile(TileSuit.Pin, 4), new Tile(TileSuit.Pin, 5),
				new Tile(TileSuit.Sou, 5), new Tile(TileSuit.Sou, 6), new Tile(TileSuit.Sou, 7),
				new Tile(TileSuit.Man, 8), new Tile(TileSuit.Man, 8), new Tile(TileSuit.Man, 8),
				new Tile(TileSuit.Pin, 2),
			]),
			[Seat.West] = new Hand(CreateThirteenFillerTiles()),
			[Seat.North] = new Hand(CreateThirteenFillerTiles()),
		};
		var engine = new MahjongEngine(
			Wall.CreateShuffled(new Random(1)), hands, Seat.South, (discardedTile, Seat.East));

		engine.CallRon(Seat.South);

		Assert.DoesNotContain(Yaku.MenzenTsumo, engine.WinningYaku[Seat.South]);
		Assert.Equal(1, engine.WinningHan[Seat.South]);
	}

	/// <summary>
	/// パス条件: リーチ宣言後にツモ和了した場合、WinningYaku に Yaku.Riichi が含まれ、
	/// WinningHan にリーチ分の1翻が加算されること（Tanyao=1 + Riichi=1 = 2）。
	/// </summary>
	[Fact]
	public void CallTsumo_AfterRiichi_WinningYakuAndWinningHanIncludeRiichi()
	{
		List<Tile> startingTiles =
		[
			new Tile(TileSuit.Man, 2), new Tile(TileSuit.Man, 3), new Tile(TileSuit.Man, 4),
			new Tile(TileSuit.Pin, 3), new Tile(TileSuit.Pin, 4), new Tile(TileSuit.Pin, 5),
			new Tile(TileSuit.Sou, 5), new Tile(TileSuit.Sou, 6), new Tile(TileSuit.Sou, 7),
			new Tile(TileSuit.Man, 8), new Tile(TileSuit.Man, 8), new Tile(TileSuit.Man, 8),
			new Tile(TileSuit.Pin, 9),
		];
		var eastHand = new Hand(startingTiles);
		eastHand.Draw(new Tile(TileSuit.Pin, 2));
		eastHand.Riichi(new Tile(TileSuit.Pin, 9));
		eastHand.Draw(new Tile(TileSuit.Pin, 2));
		var hands = new Dictionary<Seat, Hand>
		{
			[Seat.East] = eastHand,
			[Seat.South] = new Hand(CreateThirteenFillerTiles()),
			[Seat.West] = new Hand(CreateThirteenFillerTiles()),
			[Seat.North] = new Hand(CreateThirteenFillerTiles()),
		};
		var wall = new Wall(
			liveWall: [new Tile(TileSuit.Sou, 9)],
			deadWall: [new Tile(TileSuit.Honor, 5), new Tile(TileSuit.Honor, 1)]);
		var engine = new MahjongEngine(wall, hands, Seat.East, lastDiscard: null);

		engine.CallTsumo();

		Assert.Contains(Yaku.Riichi, engine.WinningYaku[Seat.East]);
		Assert.Equal(3, engine.WinningHan[Seat.East]);
	}

	/// <summary>パス条件: 通常役（門前）でツモ和了した場合、WinningFu に正しい符が設定されること。</summary>
	[Fact]
	public void CallTsumo_MenzenTanyao_SetsWinningFu()
	{
		List<Tile> startingTiles =
		[
			new Tile(TileSuit.Man, 2), new Tile(TileSuit.Man, 3), new Tile(TileSuit.Man, 4),
			new Tile(TileSuit.Pin, 3), new Tile(TileSuit.Pin, 4), new Tile(TileSuit.Pin, 5),
			new Tile(TileSuit.Sou, 5), new Tile(TileSuit.Sou, 6), new Tile(TileSuit.Sou, 7),
			new Tile(TileSuit.Man, 8), new Tile(TileSuit.Man, 8), new Tile(TileSuit.Man, 8),
			new Tile(TileSuit.Pin, 2),
		];
		var eastHand = new Hand(startingTiles);
		eastHand.Draw(new Tile(TileSuit.Honor, 7));
		eastHand.Discard(new Tile(TileSuit.Honor, 7));
		eastHand.Draw(new Tile(TileSuit.Pin, 2));
		var hands = new Dictionary<Seat, Hand>
		{
			[Seat.East] = eastHand,
			[Seat.South] = new Hand(CreateThirteenFillerTiles()),
			[Seat.West] = new Hand(CreateThirteenFillerTiles()),
			[Seat.North] = new Hand(CreateThirteenFillerTiles()),
		};
		var engine = new MahjongEngine(Wall.CreateShuffled(new Random(1)), hands, Seat.East, lastDiscard: null);

		engine.CallTsumo();

		Assert.Equal(30, engine.WinningFu[Seat.East]);
	}

	/// <summary>
	/// パス条件: 親（東家）がツモ和了した場合、WinningPoints に子3人分の支払い合計が設定されること
	/// （2翻30符 → 基本点480、子1人あたり960→1000点切り上げ、3人分で3000点）。
	/// </summary>
	[Fact]
	public void CallTsumo_Dealer_SetsWinningPointsToSumOfThreeNonDealerPayments()
	{
		List<Tile> startingTiles =
		[
			new Tile(TileSuit.Man, 2), new Tile(TileSuit.Man, 3), new Tile(TileSuit.Man, 4),
			new Tile(TileSuit.Pin, 3), new Tile(TileSuit.Pin, 4), new Tile(TileSuit.Pin, 5),
			new Tile(TileSuit.Sou, 5), new Tile(TileSuit.Sou, 6), new Tile(TileSuit.Sou, 7),
			new Tile(TileSuit.Man, 8), new Tile(TileSuit.Man, 8), new Tile(TileSuit.Man, 8),
			new Tile(TileSuit.Pin, 2),
		];
		var eastHand = new Hand(startingTiles);
		eastHand.Draw(new Tile(TileSuit.Honor, 7));
		eastHand.Discard(new Tile(TileSuit.Honor, 7));
		eastHand.Draw(new Tile(TileSuit.Pin, 2));
		var hands = new Dictionary<Seat, Hand>
		{
			[Seat.East] = eastHand,
			[Seat.South] = new Hand(CreateThirteenFillerTiles()),
			[Seat.West] = new Hand(CreateThirteenFillerTiles()),
			[Seat.North] = new Hand(CreateThirteenFillerTiles()),
		};
		var engine = new MahjongEngine(Wall.CreateShuffled(new Random(1)), hands, Seat.East, lastDiscard: null);

		engine.CallTsumo();

		Assert.Equal(3000, engine.WinningPoints[Seat.East]);
	}

	/// <summary>
	/// パス条件: 親（東家）がツモ和了した場合、子3人それぞれの持ち点が支払額（1000点）分減り、
	/// 親の持ち点が合計（3000点）分増えること。
	/// </summary>
	[Fact]
	public void CallTsumo_Dealer_UpdatesScores()
	{
		List<Tile> startingTiles =
		[
			new Tile(TileSuit.Man, 2), new Tile(TileSuit.Man, 3), new Tile(TileSuit.Man, 4),
			new Tile(TileSuit.Pin, 3), new Tile(TileSuit.Pin, 4), new Tile(TileSuit.Pin, 5),
			new Tile(TileSuit.Sou, 5), new Tile(TileSuit.Sou, 6), new Tile(TileSuit.Sou, 7),
			new Tile(TileSuit.Man, 8), new Tile(TileSuit.Man, 8), new Tile(TileSuit.Man, 8),
			new Tile(TileSuit.Pin, 2),
		];
		var eastHand = new Hand(startingTiles);
		eastHand.Draw(new Tile(TileSuit.Honor, 7));
		eastHand.Discard(new Tile(TileSuit.Honor, 7));
		eastHand.Draw(new Tile(TileSuit.Pin, 2));
		var hands = new Dictionary<Seat, Hand>
		{
			[Seat.East] = eastHand,
			[Seat.South] = new Hand(CreateThirteenFillerTiles()),
			[Seat.West] = new Hand(CreateThirteenFillerTiles()),
			[Seat.North] = new Hand(CreateThirteenFillerTiles()),
		};
		var engine = new MahjongEngine(Wall.CreateShuffled(new Random(1)), hands, Seat.East, lastDiscard: null);

		engine.CallTsumo();

		Assert.Equal(28000, engine.Scores[Seat.East]);
		Assert.Equal(24000, engine.Scores[Seat.South]);
		Assert.Equal(24000, engine.Scores[Seat.West]);
		Assert.Equal(24000, engine.Scores[Seat.North]);
	}

	/// <summary>
	/// パス条件: 子がツモ和了した場合、WinningPoints に親・子からの支払いの合計が設定されること
	/// （2翻30符 → 基本点480、親から960→1000点、子から480→500点、合計 1000+500*2=2000点）。
	/// </summary>
	[Fact]
	public void CallTsumo_NonDealer_SetsWinningPointsToSumOfDealerAndNonDealerPayments()
	{
		List<Tile> startingTiles =
		[
			new Tile(TileSuit.Man, 2), new Tile(TileSuit.Man, 3), new Tile(TileSuit.Man, 4),
			new Tile(TileSuit.Pin, 3), new Tile(TileSuit.Pin, 4), new Tile(TileSuit.Pin, 5),
			new Tile(TileSuit.Sou, 5), new Tile(TileSuit.Sou, 6), new Tile(TileSuit.Sou, 7),
			new Tile(TileSuit.Man, 8), new Tile(TileSuit.Man, 8), new Tile(TileSuit.Man, 8),
			new Tile(TileSuit.Pin, 2),
		];
		var southHand = new Hand(startingTiles);
		southHand.Draw(new Tile(TileSuit.Honor, 7));
		southHand.Discard(new Tile(TileSuit.Honor, 7));
		southHand.Draw(new Tile(TileSuit.Pin, 2));
		var hands = new Dictionary<Seat, Hand>
		{
			[Seat.East] = new Hand(CreateThirteenFillerTiles()),
			[Seat.South] = southHand,
			[Seat.West] = new Hand(CreateThirteenFillerTiles()),
			[Seat.North] = new Hand(CreateThirteenFillerTiles()),
		};
		var engine = new MahjongEngine(Wall.CreateShuffled(new Random(1)), hands, Seat.South, lastDiscard: null);

		engine.CallTsumo();

		Assert.Equal(2000, engine.WinningPoints[Seat.South]);
	}

	/// <summary>
	/// パス条件: 子がツモ和了した場合、親の持ち点が1000点、他の子（西・北）の持ち点がそれぞれ500点減り、
	/// 和了者（南）の持ち点が合計（2000点）分増えること。
	/// </summary>
	[Fact]
	public void CallTsumo_NonDealer_UpdatesScores()
	{
		List<Tile> startingTiles =
		[
			new Tile(TileSuit.Man, 2), new Tile(TileSuit.Man, 3), new Tile(TileSuit.Man, 4),
			new Tile(TileSuit.Pin, 3), new Tile(TileSuit.Pin, 4), new Tile(TileSuit.Pin, 5),
			new Tile(TileSuit.Sou, 5), new Tile(TileSuit.Sou, 6), new Tile(TileSuit.Sou, 7),
			new Tile(TileSuit.Man, 8), new Tile(TileSuit.Man, 8), new Tile(TileSuit.Man, 8),
			new Tile(TileSuit.Pin, 2),
		];
		var southHand = new Hand(startingTiles);
		southHand.Draw(new Tile(TileSuit.Honor, 7));
		southHand.Discard(new Tile(TileSuit.Honor, 7));
		southHand.Draw(new Tile(TileSuit.Pin, 2));
		var hands = new Dictionary<Seat, Hand>
		{
			[Seat.East] = new Hand(CreateThirteenFillerTiles()),
			[Seat.South] = southHand,
			[Seat.West] = new Hand(CreateThirteenFillerTiles()),
			[Seat.North] = new Hand(CreateThirteenFillerTiles()),
		};
		var engine = new MahjongEngine(Wall.CreateShuffled(new Random(1)), hands, Seat.South, lastDiscard: null);

		engine.CallTsumo();

		Assert.Equal(24000, engine.Scores[Seat.East]);
		Assert.Equal(27000, engine.Scores[Seat.South]);
		Assert.Equal(24500, engine.Scores[Seat.West]);
		Assert.Equal(24500, engine.Scores[Seat.North]);
	}

	/// <summary>パス条件: 役満（国士無双）でツモ和了した場合、親の役満点(8000*2*3=48000)が WinningPoints に設定されること。</summary>
	[Fact]
	public void CallTsumo_Kokushi_SetsWinningPoints()
	{
		List<Tile> startingTiles =
		[
			new Tile(TileSuit.Man, 1), new Tile(TileSuit.Man, 9),
			new Tile(TileSuit.Pin, 1), new Tile(TileSuit.Pin, 9),
			new Tile(TileSuit.Sou, 1), new Tile(TileSuit.Sou, 9),
			new Tile(TileSuit.Honor, 1), new Tile(TileSuit.Honor, 2), new Tile(TileSuit.Honor, 3),
			new Tile(TileSuit.Honor, 4), new Tile(TileSuit.Honor, 5), new Tile(TileSuit.Honor, 6),
			new Tile(TileSuit.Honor, 7),
		];
		var eastHand = new Hand(startingTiles);
		eastHand.Draw(new Tile(TileSuit.Man, 5));
		eastHand.Discard(new Tile(TileSuit.Man, 5));
		eastHand.Draw(new Tile(TileSuit.Honor, 7));
		var hands = new Dictionary<Seat, Hand>
		{
			[Seat.East] = eastHand,
			[Seat.South] = new Hand(CreateThirteenFillerTiles()),
			[Seat.West] = new Hand(CreateThirteenFillerTiles()),
			[Seat.North] = new Hand(CreateThirteenFillerTiles()),
		};
		var engine = new MahjongEngine(Wall.CreateShuffled(new Random(1)), hands, Seat.East, lastDiscard: null);

		engine.CallTsumo();

		Assert.Equal([Yaku.Kokushi], engine.WinningYaku[Seat.East]);
		Assert.Equal(48000, engine.WinningPoints[Seat.East]);
	}

	/// <summary>
	/// パス条件: 役満（国士無双）でツモ和了した場合、親が48000点獲得し子3人がそれぞれ16000点失うこと。
	/// </summary>
	[Fact]
	public void CallTsumo_Kokushi_UpdatesScores()
	{
		List<Tile> startingTiles =
		[
			new Tile(TileSuit.Man, 1), new Tile(TileSuit.Man, 9),
			new Tile(TileSuit.Pin, 1), new Tile(TileSuit.Pin, 9),
			new Tile(TileSuit.Sou, 1), new Tile(TileSuit.Sou, 9),
			new Tile(TileSuit.Honor, 1), new Tile(TileSuit.Honor, 2), new Tile(TileSuit.Honor, 3),
			new Tile(TileSuit.Honor, 4), new Tile(TileSuit.Honor, 5), new Tile(TileSuit.Honor, 6),
			new Tile(TileSuit.Honor, 7),
		];
		var eastHand = new Hand(startingTiles);
		eastHand.Draw(new Tile(TileSuit.Man, 5));
		eastHand.Discard(new Tile(TileSuit.Man, 5));
		eastHand.Draw(new Tile(TileSuit.Honor, 7));
		var hands = new Dictionary<Seat, Hand>
		{
			[Seat.East] = eastHand,
			[Seat.South] = new Hand(CreateThirteenFillerTiles()),
			[Seat.West] = new Hand(CreateThirteenFillerTiles()),
			[Seat.North] = new Hand(CreateThirteenFillerTiles()),
		};
		var engine = new MahjongEngine(Wall.CreateShuffled(new Random(1)), hands, Seat.East, lastDiscard: null);

		engine.CallTsumo();

		Assert.Equal(73000, engine.Scores[Seat.East]);
		Assert.Equal(9000, engine.Scores[Seat.South]);
		Assert.Equal(9000, engine.Scores[Seat.West]);
		Assert.Equal(9000, engine.Scores[Seat.North]);
	}

	/// <summary>
	/// パス条件: 四暗刻と大三元が同時に成立する複合役満のツモ和了で、子の WinningPoints が
	/// 単一役満(32000点)の2倍(64000点)になること。
	/// </summary>
	[Fact]
	public void CallTsumo_SuuankouAndDaisangen_SetsDoubleYakumanWinningPoints()
	{
		List<Tile> startingTiles =
		[
			new Tile(TileSuit.Man, 1), new Tile(TileSuit.Man, 1), new Tile(TileSuit.Man, 1),
			new Tile(TileSuit.Honor, 5), new Tile(TileSuit.Honor, 5), new Tile(TileSuit.Honor, 5),
			new Tile(TileSuit.Honor, 6), new Tile(TileSuit.Honor, 6), new Tile(TileSuit.Honor, 6),
			new Tile(TileSuit.Honor, 7), new Tile(TileSuit.Honor, 7),
			new Tile(TileSuit.Pin, 9), new Tile(TileSuit.Pin, 9),
		];
		var southHand = new Hand(startingTiles);
		southHand.Draw(new Tile(TileSuit.Man, 5));
		southHand.Discard(new Tile(TileSuit.Man, 5));
		southHand.Draw(new Tile(TileSuit.Honor, 7));
		var hands = new Dictionary<Seat, Hand>
		{
			[Seat.East] = new Hand(CreateThirteenFillerTiles()),
			[Seat.South] = southHand,
			[Seat.West] = new Hand(CreateThirteenFillerTiles()),
			[Seat.North] = new Hand(CreateThirteenFillerTiles()),
		};
		var engine = new MahjongEngine(Wall.CreateShuffled(new Random(1)), hands, Seat.South, lastDiscard: null);

		engine.CallTsumo();

		Assert.Equal(64000, engine.WinningPoints[Seat.South]);
	}

	/// <summary>
	/// パス条件: 副露ありでツモ和了した場合、門前/副露で翻数が変わる役（混一色）が
	/// 副露の翻数（2翻）で計算されること。
	/// </summary>
	[Fact]
	public void CallTsumo_WithMeldHonitsu_SetsWinningHanUsingOpenValue()
	{
		List<Tile> startingTiles =
		[
			new Tile(TileSuit.Man, 1), new Tile(TileSuit.Man, 1),
			new Tile(TileSuit.Man, 2), new Tile(TileSuit.Man, 3), new Tile(TileSuit.Man, 4),
			new Tile(TileSuit.Man, 5), new Tile(TileSuit.Man, 6), new Tile(TileSuit.Man, 7),
			new Tile(TileSuit.Honor, 2), new Tile(TileSuit.Honor, 2), new Tile(TileSuit.Honor, 2),
			new Tile(TileSuit.Man, 9), new Tile(TileSuit.Pin, 1),
		];
		var eastHand = new Hand(startingTiles);
		eastHand.Pon(new Tile(TileSuit.Man, 1), new Tile(TileSuit.Man, 1), new Tile(TileSuit.Man, 1));
		eastHand.Discard(new Tile(TileSuit.Pin, 1));
		eastHand.Draw(new Tile(TileSuit.Man, 9));
		var hands = new Dictionary<Seat, Hand>
		{
			[Seat.East] = eastHand,
			[Seat.South] = new Hand(CreateThirteenFillerTiles()),
			[Seat.West] = new Hand(CreateThirteenFillerTiles()),
			[Seat.North] = new Hand(CreateThirteenFillerTiles()),
		};
		var engine = new MahjongEngine(Wall.CreateShuffled(new Random(1)), hands, Seat.East, lastDiscard: null);

		engine.CallTsumo();

		Assert.Equal([Yaku.Honitsu], engine.WinningYaku[Seat.East]);
		Assert.Equal(2, engine.WinningHan[Seat.East]);
	}

	/// <summary>パス条件: 副露ありでツモ和了した場合、副露を考慮した符が WinningFu に設定されること。</summary>
	[Fact]
	public void CallTsumo_WithMeldHonitsu_SetsWinningFu()
	{
		List<Tile> startingTiles =
		[
			new Tile(TileSuit.Man, 1), new Tile(TileSuit.Man, 1),
			new Tile(TileSuit.Man, 2), new Tile(TileSuit.Man, 3), new Tile(TileSuit.Man, 4),
			new Tile(TileSuit.Man, 5), new Tile(TileSuit.Man, 6), new Tile(TileSuit.Man, 7),
			new Tile(TileSuit.Honor, 2), new Tile(TileSuit.Honor, 2), new Tile(TileSuit.Honor, 2),
			new Tile(TileSuit.Man, 9), new Tile(TileSuit.Pin, 1),
		];
		var eastHand = new Hand(startingTiles);
		eastHand.Pon(new Tile(TileSuit.Man, 1), new Tile(TileSuit.Man, 1), new Tile(TileSuit.Man, 1));
		eastHand.Discard(new Tile(TileSuit.Pin, 1));
		eastHand.Draw(new Tile(TileSuit.Man, 9));
		var hands = new Dictionary<Seat, Hand>
		{
			[Seat.East] = eastHand,
			[Seat.South] = new Hand(CreateThirteenFillerTiles()),
			[Seat.West] = new Hand(CreateThirteenFillerTiles()),
			[Seat.North] = new Hand(CreateThirteenFillerTiles()),
		};
		var engine = new MahjongEngine(Wall.CreateShuffled(new Random(1)), hands, Seat.East, lastDiscard: null);

		engine.CallTsumo();

		Assert.Equal(40, engine.WinningFu[Seat.East]);
	}

	/// <summary>パス条件: 役満（国士無双）でツモ和了した場合、WinningHan にその座席のエントリが無いこと。</summary>
	[Fact]
	public void CallTsumo_Kokushi_WinningHanHasNoEntry()
	{
		List<Tile> startingTiles =
		[
			new Tile(TileSuit.Man, 1), new Tile(TileSuit.Man, 9),
			new Tile(TileSuit.Pin, 1), new Tile(TileSuit.Pin, 9),
			new Tile(TileSuit.Sou, 1), new Tile(TileSuit.Sou, 9),
			new Tile(TileSuit.Honor, 1), new Tile(TileSuit.Honor, 2), new Tile(TileSuit.Honor, 3),
			new Tile(TileSuit.Honor, 4), new Tile(TileSuit.Honor, 5), new Tile(TileSuit.Honor, 6),
			new Tile(TileSuit.Honor, 7),
		];
		var eastHand = new Hand(startingTiles);
		eastHand.Draw(new Tile(TileSuit.Man, 5));
		eastHand.Discard(new Tile(TileSuit.Man, 5));
		eastHand.Draw(new Tile(TileSuit.Honor, 7));
		var hands = new Dictionary<Seat, Hand>
		{
			[Seat.East] = eastHand,
			[Seat.South] = new Hand(CreateThirteenFillerTiles()),
			[Seat.West] = new Hand(CreateThirteenFillerTiles()),
			[Seat.North] = new Hand(CreateThirteenFillerTiles()),
		};
		var engine = new MahjongEngine(Wall.CreateShuffled(new Random(1)), hands, Seat.East, lastDiscard: null);

		engine.CallTsumo();

		Assert.Equal([Yaku.Kokushi], engine.WinningYaku[Seat.East]);
		Assert.False(engine.WinningHan.ContainsKey(Seat.East));
	}

	/// <summary>パス条件: 役満（国士無双）でツモ和了した場合、WinningFu にその座席のエントリが無いこと。</summary>
	[Fact]
	public void CallTsumo_Kokushi_WinningFuHasNoEntry()
	{
		List<Tile> startingTiles =
		[
			new Tile(TileSuit.Man, 1), new Tile(TileSuit.Man, 9),
			new Tile(TileSuit.Pin, 1), new Tile(TileSuit.Pin, 9),
			new Tile(TileSuit.Sou, 1), new Tile(TileSuit.Sou, 9),
			new Tile(TileSuit.Honor, 1), new Tile(TileSuit.Honor, 2), new Tile(TileSuit.Honor, 3),
			new Tile(TileSuit.Honor, 4), new Tile(TileSuit.Honor, 5), new Tile(TileSuit.Honor, 6),
			new Tile(TileSuit.Honor, 7),
		];
		var eastHand = new Hand(startingTiles);
		eastHand.Draw(new Tile(TileSuit.Man, 5));
		eastHand.Discard(new Tile(TileSuit.Man, 5));
		eastHand.Draw(new Tile(TileSuit.Honor, 7));
		var hands = new Dictionary<Seat, Hand>
		{
			[Seat.East] = eastHand,
			[Seat.South] = new Hand(CreateThirteenFillerTiles()),
			[Seat.West] = new Hand(CreateThirteenFillerTiles()),
			[Seat.North] = new Hand(CreateThirteenFillerTiles()),
		};
		var engine = new MahjongEngine(Wall.CreateShuffled(new Random(1)), hands, Seat.East, lastDiscard: null);

		engine.CallTsumo();

		Assert.Equal([Yaku.Kokushi], engine.WinningYaku[Seat.East]);
		Assert.False(engine.WinningFu.ContainsKey(Seat.East));
	}

	/// （東家が東1局にダブ東でツモった場合、Yaku.Jikaze と Yaku.Bakaze の両方が含まれる）。
	/// </summary>
	[Fact]
	public void CallTsumo_WithSeatWindTriplet_SetsWinningYakuIncludingJikazeAndBakaze()
	{
		List<Tile> startingTiles =
		[
			new Tile(TileSuit.Man, 1), new Tile(TileSuit.Man, 2), new Tile(TileSuit.Man, 3),
			new Tile(TileSuit.Pin, 4), new Tile(TileSuit.Pin, 5), new Tile(TileSuit.Pin, 6),
			new Tile(TileSuit.Sou, 7), new Tile(TileSuit.Sou, 8), new Tile(TileSuit.Sou, 9),
			new Tile(TileSuit.Honor, 1), new Tile(TileSuit.Honor, 1), new Tile(TileSuit.Honor, 1),
			new Tile(TileSuit.Pin, 9),
		];
		var eastHand = new Hand(startingTiles);
		eastHand.Draw(new Tile(TileSuit.Pin, 9));
		var hands = new Dictionary<Seat, Hand>
		{
			[Seat.East] = eastHand,
			[Seat.South] = new Hand(CreateThirteenFillerTiles()),
			[Seat.West] = new Hand(CreateThirteenFillerTiles()),
			[Seat.North] = new Hand(CreateThirteenFillerTiles()),
		};
		var engine = new MahjongEngine(
			Wall.CreateShuffled(new Random(1)), hands, Seat.East, lastDiscard: null, roundWind: Seat.East);

		engine.CallTsumo();

		Assert.Contains(Yaku.Jikaze, engine.WinningYaku[Seat.East]);
		Assert.Contains(Yaku.Bakaze, engine.WinningYaku[Seat.East]);
	}

	/// <summary>パス条件: Clone() すると、複製したエンジンにも RoundWind が保持されること。</summary>
	[Fact]
	public void Clone_PreservesRoundWind()
	{
		var hands = new Dictionary<Seat, Hand>
		{
			[Seat.East] = new Hand(CreateThirteenFillerTiles()),
			[Seat.South] = new Hand(CreateThirteenFillerTiles()),
			[Seat.West] = new Hand(CreateThirteenFillerTiles()),
			[Seat.North] = new Hand(CreateThirteenFillerTiles()),
		};
		var engine = new MahjongEngine(
			Wall.CreateShuffled(new Random(1)), hands, Seat.East, lastDiscard: null, roundWind: Seat.South);

		var clone = engine.Clone();

		Assert.Equal(Seat.South, clone.RoundWind);
	}

	/// <summary>パス条件: 現在の手番の手牌が和了形になっていない場合、CallTsumo() が ArgumentException になること。</summary>
	[Fact]
	public void CallTsumo_WhenHandIsIncomplete_Throws()
	{
		var eastHand = new Hand(CreateThirteenFillerTiles());
		eastHand.Draw(new Tile(TileSuit.Sou, 9));
		var hands = new Dictionary<Seat, Hand>
		{
			[Seat.East] = eastHand,
			[Seat.South] = new Hand(CreateThirteenFillerTiles()),
			[Seat.West] = new Hand(CreateThirteenFillerTiles()),
			[Seat.North] = new Hand(CreateThirteenFillerTiles()),
		};
		var engine = new MahjongEngine(Wall.CreateShuffled(new Random(1)), hands, Seat.East, lastDiscard: null);

		Assert.Throws<ArgumentException>(() => engine.CallTsumo());
	}

	/// <summary>
	/// パス条件: 打牌待ちでない状態（ツモ前）で CallTsumo() を呼ぶと InvalidOperationException になること
	/// （Hand.IsComplete() からの伝播確認）。
	/// </summary>
	[Fact]
	public void CallTsumo_WhenNotPending_Throws()
	{
		var engine = MahjongEngine.Start(new Random(1));

		Assert.Throws<InvalidOperationException>(() => engine.CallTsumo());
	}

	/// <summary>パス条件: 生牌山が0枚かつ誰も和了していない場合、IsExhaustiveDraw が true になること。</summary>
	[Fact]
	public void IsExhaustiveDraw_NoLiveTilesAndNoWinner_ReturnsTrue()
	{
		var wall = new Wall([], Wall.CreateStandardTileSet().Take(14).ToList());
		var hands = new Dictionary<Seat, Hand>
		{
			[Seat.East] = new Hand(CreateThirteenFillerTiles()),
			[Seat.South] = new Hand(CreateThirteenFillerTiles()),
			[Seat.West] = new Hand(CreateThirteenFillerTiles()),
			[Seat.North] = new Hand(CreateThirteenFillerTiles()),
		};
		var engine = new MahjongEngine(wall, hands, Seat.East, lastDiscard: null);

		Assert.True(engine.IsExhaustiveDraw);
	}

	/// <summary>パス条件: 生牌山が0枚でも誰かが和了している場合、IsExhaustiveDraw が false になること（Winnerが優先される）。</summary>
	[Fact]
	public void IsExhaustiveDraw_NoLiveTilesButHasWinner_ReturnsFalse()
	{
		var wall = new Wall([], Wall.CreateStandardTileSet().Take(14).ToList());
		var hands = new Dictionary<Seat, Hand>
		{
			[Seat.East] = new Hand(CreateThirteenFillerTiles()),
			[Seat.South] = new Hand(CreateThirteenFillerTiles()),
			[Seat.West] = new Hand(CreateThirteenFillerTiles()),
			[Seat.North] = new Hand(CreateThirteenFillerTiles()),
		};
		var engine = new MahjongEngine(wall, hands, Seat.East, lastDiscard: null, winners: [Seat.East]);

		Assert.False(engine.IsExhaustiveDraw);
	}

	/// <summary>パス条件: 生牌山が残っている場合、IsExhaustiveDraw が false になること。</summary>
	[Fact]
	public void IsExhaustiveDraw_LiveTilesRemain_ReturnsFalse()
	{
		var engine = MahjongEngine.Start(new Random(1));

		Assert.False(engine.IsExhaustiveDraw);
	}

	/// <summary>
	/// パス条件: トリプルロン（三家和）成立時は、生牌山が0枚でも IsExhaustiveDraw が false になること
	/// （三家和と荒牌流局を排他にすることの確認）。
	/// </summary>
	[Fact]
	public void IsExhaustiveDraw_NoLiveTilesButIsTripleRonDraw_ReturnsFalse()
	{
		var discardedTile = new Tile(TileSuit.Man, 9);
		var wall = new Wall([], Wall.CreateStandardTileSet().Take(14).ToList());
		var hands = new Dictionary<Seat, Hand>
		{
			[Seat.East] = new Hand(
			[
				new Tile(TileSuit.Man, 1), new Tile(TileSuit.Man, 1), new Tile(TileSuit.Man, 1),
				new Tile(TileSuit.Pin, 2), new Tile(TileSuit.Pin, 2), new Tile(TileSuit.Pin, 2),
				new Tile(TileSuit.Sou, 3), new Tile(TileSuit.Sou, 3), new Tile(TileSuit.Sou, 3),
				new Tile(TileSuit.Honor, 1), new Tile(TileSuit.Honor, 1), new Tile(TileSuit.Honor, 1),
				new Tile(TileSuit.Man, 9),
			]),
			[Seat.South] = new Hand(
			[
				new Tile(TileSuit.Man, 4), new Tile(TileSuit.Man, 4), new Tile(TileSuit.Man, 4),
				new Tile(TileSuit.Pin, 5), new Tile(TileSuit.Pin, 5), new Tile(TileSuit.Pin, 5),
				new Tile(TileSuit.Sou, 6), new Tile(TileSuit.Sou, 6), new Tile(TileSuit.Sou, 6),
				new Tile(TileSuit.Honor, 2), new Tile(TileSuit.Honor, 2), new Tile(TileSuit.Honor, 2),
				new Tile(TileSuit.Man, 9),
			]),
			[Seat.West] = new Hand(
			[
				new Tile(TileSuit.Pin, 1), new Tile(TileSuit.Pin, 1), new Tile(TileSuit.Pin, 1),
				new Tile(TileSuit.Pin, 4), new Tile(TileSuit.Pin, 4), new Tile(TileSuit.Pin, 4),
				new Tile(TileSuit.Sou, 1), new Tile(TileSuit.Sou, 1), new Tile(TileSuit.Sou, 1),
				new Tile(TileSuit.Honor, 3), new Tile(TileSuit.Honor, 3), new Tile(TileSuit.Honor, 3),
				new Tile(TileSuit.Man, 9),
			]),
			[Seat.North] = new Hand(CreateThirteenFillerTiles()),
		};
		var engine = new MahjongEngine(wall, hands, Seat.North, (discardedTile, Seat.North));

		engine.CallRon([Seat.East, Seat.South, Seat.West]);

		Assert.False(engine.IsExhaustiveDraw);
	}

	/// <summary>
	/// パス条件: 他家の捨て牌に対して大明槓を宣言すると、Hand.Meldsに追加され、
	/// CurrentTurnがカンした家に移り、嶺上牌をツモった状態（打牌待ち）になること。
	/// </summary>
	[Fact]
	public void CallOpenKan_ByOtherSeat_AddsMeldMovesTurnAndDrawsReplacement()
	{
		var discardedTile = new Tile(TileSuit.Pin, 9);
		var hands = new Dictionary<Seat, Hand>
		{
			[Seat.East] = new Hand(CreateThirteenFillerTiles()),
			[Seat.South] = new Hand(
			[
				discardedTile, discardedTile, discardedTile,
				new Tile(TileSuit.Man, 1), new Tile(TileSuit.Man, 2), new Tile(TileSuit.Man, 3),
				new Tile(TileSuit.Man, 4), new Tile(TileSuit.Man, 5), new Tile(TileSuit.Man, 6),
				new Tile(TileSuit.Man, 7), new Tile(TileSuit.Man, 8), new Tile(TileSuit.Man, 9),
				new Tile(TileSuit.Pin, 1),
			]),
			[Seat.West] = new Hand(CreateThirteenFillerTiles()),
			[Seat.North] = new Hand(CreateThirteenFillerTiles()),
		};
		var engine = new MahjongEngine(
			Wall.CreateShuffled(new Random(1)), hands, Seat.South, (discardedTile, Seat.East));
		var liveWallCountBefore = engine.LiveWallCount;

		engine.CallOpenKan(Seat.South, discardedTile, discardedTile, discardedTile);

		var meld = Assert.Single(engine.Hands[Seat.South].Melds);
		Assert.Equal(MeldType.OpenKan, meld.Type);
		Assert.Equal(Seat.South, engine.CurrentTurn);
		Assert.Null(engine.LastDiscard);
		Assert.Equal(11, engine.Hands[Seat.South].ConcealedTiles.Count);
		Assert.Equal(liveWallCountBefore - 1, engine.LiveWallCount);
		Assert.Throws<InvalidOperationException>(() => engine.Hands[Seat.South].Draw(new Tile(TileSuit.Sou, 9)));
	}

	/// <summary>パス条件: 自分の捨て牌に対して自分でカンしようとすると ArgumentException になること。</summary>
	[Fact]
	public void CallOpenKan_BySameSeatAsDiscarder_Throws()
	{
		var discardedTile = new Tile(TileSuit.Pin, 9);
		var hands = new Dictionary<Seat, Hand>
		{
			[Seat.East] = new Hand(
			[
				discardedTile, discardedTile, discardedTile,
				new Tile(TileSuit.Man, 1), new Tile(TileSuit.Man, 2), new Tile(TileSuit.Man, 3),
				new Tile(TileSuit.Man, 4), new Tile(TileSuit.Man, 5), new Tile(TileSuit.Man, 6),
				new Tile(TileSuit.Man, 7), new Tile(TileSuit.Man, 8), new Tile(TileSuit.Man, 9),
				new Tile(TileSuit.Pin, 1),
			]),
			[Seat.South] = new Hand(CreateThirteenFillerTiles()),
			[Seat.West] = new Hand(CreateThirteenFillerTiles()),
			[Seat.North] = new Hand(CreateThirteenFillerTiles()),
		};
		var engine = new MahjongEngine(
			Wall.CreateShuffled(new Random(1)), hands, Seat.South, (discardedTile, Seat.East));

		Assert.Throws<ArgumentException>(
			() => engine.CallOpenKan(Seat.East, discardedTile, discardedTile, discardedTile));
	}

	/// <summary>パス条件: LastDiscardが無い状態でCallOpenKan()を呼ぶと InvalidOperationException になること。</summary>
	[Fact]
	public void CallOpenKan_WithoutLastDiscard_Throws()
	{
		var engine = MahjongEngine.Start(new Random(1));
		engine.DrawForCurrentPlayer();
		var pinNine = new Tile(TileSuit.Pin, 9);

		Assert.Throws<InvalidOperationException>(() => engine.CallOpenKan(Seat.South, pinNine, pinNine, pinNine));
	}

	/// <summary>
	/// パス条件: 現在の手番の手牌4枚で暗槓が成立すると、Hand.Meldsに追加され、
	/// 嶺上牌をツモった状態（打牌待ち）になること。
	/// </summary>
	[Fact]
	public void CallClosedKan_ByCurrentTurn_AddsMeldAndDrawsReplacement()
	{
		var pinOne = new Tile(TileSuit.Pin, 1);
		var eastHand = new Hand(
		[
			pinOne, pinOne, pinOne,
			new Tile(TileSuit.Man, 1), new Tile(TileSuit.Man, 2), new Tile(TileSuit.Man, 3),
			new Tile(TileSuit.Man, 4), new Tile(TileSuit.Man, 5), new Tile(TileSuit.Man, 6),
			new Tile(TileSuit.Man, 7), new Tile(TileSuit.Man, 8), new Tile(TileSuit.Man, 9),
			new Tile(TileSuit.Sou, 9),
		]);
		eastHand.Draw(pinOne);
		var hands = new Dictionary<Seat, Hand>
		{
			[Seat.East] = eastHand,
			[Seat.South] = new Hand(CreateThirteenFillerTiles()),
			[Seat.West] = new Hand(CreateThirteenFillerTiles()),
			[Seat.North] = new Hand(CreateThirteenFillerTiles()),
		};
		var engine = new MahjongEngine(Wall.CreateShuffled(new Random(1)), hands, Seat.East, lastDiscard: null);
		var liveWallCountBefore = engine.LiveWallCount;

		engine.CallClosedKan(pinOne, pinOne, pinOne, pinOne);

		var meld = Assert.Single(engine.Hands[Seat.East].Melds);
		Assert.Equal(MeldType.ClosedKan, meld.Type);
		Assert.Equal(11, engine.Hands[Seat.East].ConcealedTiles.Count);
		Assert.Equal(liveWallCountBefore - 1, engine.LiveWallCount);
		Assert.Throws<InvalidOperationException>(() => engine.Hands[Seat.East].Draw(new Tile(TileSuit.Sou, 8)));
	}

	/// <summary>
	/// パス条件: 打牌待ちでない状態（ツモ前）で CallClosedKan() を呼ぶと InvalidOperationException になること
	/// （Hand.ClosedKan() からの伝播確認）。
	/// </summary>
	[Fact]
	public void CallClosedKan_WhenNotPending_Throws()
	{
		var engine = MahjongEngine.Start(new Random(1));
		var pinOne = new Tile(TileSuit.Pin, 1);

		Assert.Throws<InvalidOperationException>(() => engine.CallClosedKan(pinOne, pinOne, pinOne, pinOne));
	}

	/// <summary>
	/// パス条件: 現在の手番の既存ポンに対して加槓が成立すると、Hand.MeldsのPonがAddedKanに置き換わり、
	/// LastDiscardに加槓牌とCurrentTurnが設定され（槍槓の割り込み窓）、嶺上牌はまだツモられない
	/// （打牌待ちにならない）こと。
	/// </summary>
	[Fact]
	public void CallAddedKan_ByCurrentTurn_ReplacesPonMeldAndOpensChankanWindow()
	{
		var pinOne = new Tile(TileSuit.Pin, 1);
		var eastHand = new Hand(
		[
			pinOne, pinOne,
			new Tile(TileSuit.Man, 1), new Tile(TileSuit.Man, 2), new Tile(TileSuit.Man, 3),
			new Tile(TileSuit.Man, 4), new Tile(TileSuit.Man, 5), new Tile(TileSuit.Man, 6),
			new Tile(TileSuit.Man, 7), new Tile(TileSuit.Man, 8), new Tile(TileSuit.Man, 9),
			new Tile(TileSuit.Pin, 9), new Tile(TileSuit.Sou, 9),
		]);
		eastHand.Pon(pinOne, pinOne, pinOne);
		eastHand.Discard(new Tile(TileSuit.Pin, 9));
		eastHand.Draw(pinOne);
		var hands = new Dictionary<Seat, Hand>
		{
			[Seat.East] = eastHand,
			[Seat.South] = new Hand(CreateThirteenFillerTiles()),
			[Seat.West] = new Hand(CreateThirteenFillerTiles()),
			[Seat.North] = new Hand(CreateThirteenFillerTiles()),
		};
		var engine = new MahjongEngine(Wall.CreateShuffled(new Random(1)), hands, Seat.East, lastDiscard: null);
		var liveWallCountBefore = engine.LiveWallCount;

		engine.CallAddedKan(pinOne);

		var meld = Assert.Single(engine.Hands[Seat.East].Melds);
		Assert.Equal(MeldType.AddedKan, meld.Type);
		Assert.Equal(10, engine.Hands[Seat.East].ConcealedTiles.Count);
		Assert.Equal(liveWallCountBefore, engine.LiveWallCount);
		Assert.Equal((pinOne, Seat.East), engine.LastDiscard);
	}

	/// <summary>
	/// パス条件: 加槓成立後（誰も槍槓しなかった場合）に ResolveAddedKan() を呼ぶと、
	/// 嶺上牌を1枚ツモった状態（打牌待ち）になり、LastDiscard がクリアされること。
	/// </summary>
	[Fact]
	public void ResolveAddedKan_AfterCallAddedKan_DrawsReplacementAndClearsLastDiscard()
	{
		var pinOne = new Tile(TileSuit.Pin, 1);
		var eastHand = new Hand(
		[
			pinOne, pinOne,
			new Tile(TileSuit.Man, 1), new Tile(TileSuit.Man, 2), new Tile(TileSuit.Man, 3),
			new Tile(TileSuit.Man, 4), new Tile(TileSuit.Man, 5), new Tile(TileSuit.Man, 6),
			new Tile(TileSuit.Man, 7), new Tile(TileSuit.Man, 8), new Tile(TileSuit.Man, 9),
			new Tile(TileSuit.Pin, 9), new Tile(TileSuit.Sou, 9),
		]);
		eastHand.Pon(pinOne, pinOne, pinOne);
		eastHand.Discard(new Tile(TileSuit.Pin, 9));
		eastHand.Draw(pinOne);
		var hands = new Dictionary<Seat, Hand>
		{
			[Seat.East] = eastHand,
			[Seat.South] = new Hand(CreateThirteenFillerTiles()),
			[Seat.West] = new Hand(CreateThirteenFillerTiles()),
			[Seat.North] = new Hand(CreateThirteenFillerTiles()),
		};
		var engine = new MahjongEngine(Wall.CreateShuffled(new Random(1)), hands, Seat.East, lastDiscard: null);
		var liveWallCountBefore = engine.LiveWallCount;
		engine.CallAddedKan(pinOne);

		engine.ResolveAddedKan();

		Assert.Equal(11, engine.Hands[Seat.East].ConcealedTiles.Count);
		Assert.Equal(liveWallCountBefore - 1, engine.LiveWallCount);
		Assert.Null(engine.LastDiscard);
		Assert.Throws<InvalidOperationException>(() => engine.Hands[Seat.East].Draw(new Tile(TileSuit.Sou, 8)));
	}

	/// <summary>パス条件: 加槓が成立していない状態で ResolveAddedKan() を呼ぶと InvalidOperationException になること。</summary>
	[Fact]
	public void ResolveAddedKan_WithoutCallAddedKan_Throws()
	{
		var engine = MahjongEngine.Start(new Random(1));

		Assert.Throws<InvalidOperationException>(() => engine.ResolveAddedKan());
	}

	/// <summary>パス条件: 加槓の牌に対して他家がロン（槍槓）した場合、WinningYaku に Yaku.Chankan が含まれること。</summary>
	[Fact]
	public void CallRon_OnAddedKanTile_WinningYakuContainsChankan()
	{
		var pinOne = new Tile(TileSuit.Pin, 1);
		var eastHand = new Hand(
		[
			pinOne, pinOne,
			new Tile(TileSuit.Man, 1), new Tile(TileSuit.Man, 2), new Tile(TileSuit.Man, 3),
			new Tile(TileSuit.Man, 4), new Tile(TileSuit.Man, 5), new Tile(TileSuit.Man, 6),
			new Tile(TileSuit.Man, 7), new Tile(TileSuit.Man, 8), new Tile(TileSuit.Man, 9),
			new Tile(TileSuit.Pin, 9), new Tile(TileSuit.Sou, 9),
		]);
		eastHand.Pon(pinOne, pinOne, pinOne);
		eastHand.Discard(new Tile(TileSuit.Pin, 9));
		eastHand.Draw(pinOne);
		var southHand = new Hand(
		[
			new Tile(TileSuit.Man, 2), new Tile(TileSuit.Man, 3), new Tile(TileSuit.Man, 4),
			new Tile(TileSuit.Sou, 5), new Tile(TileSuit.Sou, 6), new Tile(TileSuit.Sou, 7),
			new Tile(TileSuit.Man, 8), new Tile(TileSuit.Man, 8), new Tile(TileSuit.Man, 8),
			new Tile(TileSuit.Pin, 9), new Tile(TileSuit.Pin, 9),
			new Tile(TileSuit.Pin, 2), new Tile(TileSuit.Pin, 3),
		]);
		var hands = new Dictionary<Seat, Hand>
		{
			[Seat.East] = eastHand,
			[Seat.South] = southHand,
			[Seat.West] = new Hand(CreateThirteenFillerTiles()),
			[Seat.North] = new Hand(CreateThirteenFillerTiles()),
		};
		var engine = new MahjongEngine(Wall.CreateShuffled(new Random(1)), hands, Seat.East, lastDiscard: null);
		engine.CallAddedKan(pinOne);

		engine.CallRon(Seat.South);

		Assert.Contains(Yaku.Chankan, engine.WinningYaku[Seat.South]);
	}

	/// <summary>パス条件: 槍槓成立待ち（加槓成立後、ResolveAddedKan前）に CallPon() を呼ぶと InvalidOperationException になること。</summary>
	[Fact]
	public void CallPon_DuringChankanWindow_Throws()
	{
		var pinOne = new Tile(TileSuit.Pin, 1);
		var eastHand = new Hand(
		[
			pinOne, pinOne,
			new Tile(TileSuit.Man, 1), new Tile(TileSuit.Man, 2), new Tile(TileSuit.Man, 3),
			new Tile(TileSuit.Man, 4), new Tile(TileSuit.Man, 5), new Tile(TileSuit.Man, 6),
			new Tile(TileSuit.Man, 7), new Tile(TileSuit.Man, 8), new Tile(TileSuit.Man, 9),
			new Tile(TileSuit.Pin, 9), new Tile(TileSuit.Sou, 9),
		]);
		eastHand.Pon(pinOne, pinOne, pinOne);
		eastHand.Discard(new Tile(TileSuit.Pin, 9));
		eastHand.Draw(pinOne);
		var hands = new Dictionary<Seat, Hand>
		{
			[Seat.East] = eastHand,
			[Seat.South] = new Hand(CreateThirteenFillerTiles()),
			[Seat.West] = new Hand(CreateThirteenFillerTiles()),
			[Seat.North] = new Hand(CreateThirteenFillerTiles()),
		};
		var engine = new MahjongEngine(Wall.CreateShuffled(new Random(1)), hands, Seat.East, lastDiscard: null);
		engine.CallAddedKan(pinOne);

		Assert.Throws<InvalidOperationException>(
			() => engine.CallPon(Seat.South, new Tile(TileSuit.Man, 1), new Tile(TileSuit.Man, 1)));
	}

	/// <summary>パス条件: 槍槓成立待ち（加槓成立後、ResolveAddedKan前）に CallChi() を呼ぶと InvalidOperationException になること。</summary>
	[Fact]
	public void CallChi_DuringChankanWindow_Throws()
	{
		var pinOne = new Tile(TileSuit.Pin, 1);
		var eastHand = new Hand(
		[
			pinOne, pinOne,
			new Tile(TileSuit.Man, 1), new Tile(TileSuit.Man, 2), new Tile(TileSuit.Man, 3),
			new Tile(TileSuit.Man, 4), new Tile(TileSuit.Man, 5), new Tile(TileSuit.Man, 6),
			new Tile(TileSuit.Man, 7), new Tile(TileSuit.Man, 8), new Tile(TileSuit.Man, 9),
			new Tile(TileSuit.Pin, 9), new Tile(TileSuit.Sou, 9),
		]);
		eastHand.Pon(pinOne, pinOne, pinOne);
		eastHand.Discard(new Tile(TileSuit.Pin, 9));
		eastHand.Draw(pinOne);
		var hands = new Dictionary<Seat, Hand>
		{
			[Seat.East] = eastHand,
			[Seat.South] = new Hand(CreateThirteenFillerTiles()),
			[Seat.West] = new Hand(CreateThirteenFillerTiles()),
			[Seat.North] = new Hand(CreateThirteenFillerTiles()),
		};
		var engine = new MahjongEngine(Wall.CreateShuffled(new Random(1)), hands, Seat.East, lastDiscard: null);
		engine.CallAddedKan(pinOne);

		Assert.Throws<InvalidOperationException>(
			() => engine.CallChi(Seat.South, new Tile(TileSuit.Pin, 2), new Tile(TileSuit.Pin, 3)));
	}

	/// <summary>
	/// パス条件: 槍槓成立待ち（加槓成立後、ResolveAddedKan前）に CallOpenKan() を呼ぶと InvalidOperationException になること。
	/// </summary>
	[Fact]
	public void CallOpenKan_DuringChankanWindow_Throws()
	{
		var pinOne = new Tile(TileSuit.Pin, 1);
		var eastHand = new Hand(
		[
			pinOne, pinOne,
			new Tile(TileSuit.Man, 1), new Tile(TileSuit.Man, 2), new Tile(TileSuit.Man, 3),
			new Tile(TileSuit.Man, 4), new Tile(TileSuit.Man, 5), new Tile(TileSuit.Man, 6),
			new Tile(TileSuit.Man, 7), new Tile(TileSuit.Man, 8), new Tile(TileSuit.Man, 9),
			new Tile(TileSuit.Pin, 9), new Tile(TileSuit.Sou, 9),
		]);
		eastHand.Pon(pinOne, pinOne, pinOne);
		eastHand.Discard(new Tile(TileSuit.Pin, 9));
		eastHand.Draw(pinOne);
		var hands = new Dictionary<Seat, Hand>
		{
			[Seat.East] = eastHand,
			[Seat.South] = new Hand(CreateThirteenFillerTiles()),
			[Seat.West] = new Hand(CreateThirteenFillerTiles()),
			[Seat.North] = new Hand(CreateThirteenFillerTiles()),
		};
		var engine = new MahjongEngine(Wall.CreateShuffled(new Random(1)), hands, Seat.East, lastDiscard: null);
		engine.CallAddedKan(pinOne);

		Assert.Throws<InvalidOperationException>(() => engine.CallOpenKan(
			Seat.South, new Tile(TileSuit.Man, 1), new Tile(TileSuit.Man, 1), new Tile(TileSuit.Man, 1)));
	}

	/// <summary>
	/// パス条件: ポン直後、成立に使った牌（現物）と同じ牌を打牌しようとすると ArgumentException になること
	/// （喰い替え禁止）。
	/// </summary>
	[Fact]
	public void Discard_SameKindAsJustPonnedTile_Throws()
	{
		var pinNine = new Tile(TileSuit.Pin, 9);
		var hands = new Dictionary<Seat, Hand>
		{
			[Seat.East] = new Hand(CreateThirteenFillerTiles()),
			[Seat.South] = new Hand(
			[
				pinNine, pinNine, pinNine,
				new Tile(TileSuit.Man, 1), new Tile(TileSuit.Man, 2), new Tile(TileSuit.Man, 3),
				new Tile(TileSuit.Man, 4), new Tile(TileSuit.Man, 5), new Tile(TileSuit.Man, 6),
				new Tile(TileSuit.Man, 7), new Tile(TileSuit.Man, 8), new Tile(TileSuit.Man, 9),
				new Tile(TileSuit.Pin, 1),
			]),
			[Seat.West] = new Hand(CreateThirteenFillerTiles()),
			[Seat.North] = new Hand(CreateThirteenFillerTiles()),
		};
		var engine = new MahjongEngine(
			Wall.CreateShuffled(new Random(1)), hands, Seat.South, (pinNine, Seat.East));
		engine.CallPon(Seat.South, pinNine, pinNine);

		Assert.Throws<ArgumentException>(() => engine.Discard(pinNine));
	}

	/// <summary>
	/// パス条件: チー直後、成立に使った牌（現物）と同じ牌を打牌しようとすると ArgumentException になること
	/// （喰い替え禁止）。
	/// </summary>
	[Fact]
	public void Discard_SameKindAsJustChiedTile_Throws()
	{
		var souOne = new Tile(TileSuit.Sou, 1);
		var hands = new Dictionary<Seat, Hand>
		{
			[Seat.East] = new Hand(CreateThirteenFillerTiles()),
			[Seat.South] = new Hand(
			[
				souOne, new Tile(TileSuit.Sou, 2), new Tile(TileSuit.Sou, 3),
				new Tile(TileSuit.Man, 1), new Tile(TileSuit.Man, 2), new Tile(TileSuit.Man, 3),
				new Tile(TileSuit.Man, 4), new Tile(TileSuit.Man, 5), new Tile(TileSuit.Man, 6),
				new Tile(TileSuit.Man, 7), new Tile(TileSuit.Man, 8), new Tile(TileSuit.Man, 9),
				new Tile(TileSuit.Pin, 1),
			]),
			[Seat.West] = new Hand(CreateThirteenFillerTiles()),
			[Seat.North] = new Hand(CreateThirteenFillerTiles()),
		};
		var engine = new MahjongEngine(
			Wall.CreateShuffled(new Random(1)), hands, Seat.South, (souOne, Seat.East));
		engine.CallChi(Seat.South, new Tile(TileSuit.Sou, 2), new Tile(TileSuit.Sou, 3));

		Assert.Throws<ArgumentException>(() => engine.Discard(souOne));
	}

	/// <summary>
	/// パス条件: ポン直後の1回の打牌（喰い替えでない牌）を過ぎれば、以降は成立に使った牌と同じ牌でも
	/// 打牌できること（喰い替え制限は直後の1回のみ）。
	/// </summary>
	[Fact]
	public void Discard_SameKindAsJustPonnedTile_AfterOneUnrelatedDiscard_Succeeds()
	{
		var pinNine = new Tile(TileSuit.Pin, 9);
		var hands = new Dictionary<Seat, Hand>
		{
			[Seat.East] = new Hand(CreateThirteenFillerTiles()),
			[Seat.South] = new Hand(
			[
				pinNine, pinNine, pinNine,
				new Tile(TileSuit.Man, 1), new Tile(TileSuit.Man, 2), new Tile(TileSuit.Man, 3),
				new Tile(TileSuit.Man, 4), new Tile(TileSuit.Man, 5), new Tile(TileSuit.Man, 6),
				new Tile(TileSuit.Man, 7), new Tile(TileSuit.Man, 8), new Tile(TileSuit.Man, 9),
				new Tile(TileSuit.Pin, 1),
			]),
			[Seat.West] = new Hand(CreateThirteenFillerTiles()),
			[Seat.North] = new Hand(CreateThirteenFillerTiles()),
		};
		var engine = new MahjongEngine(
			Wall.CreateShuffled(new Random(1)), hands, Seat.South, (pinNine, Seat.East));
		engine.CallPon(Seat.South, pinNine, pinNine);
		engine.Discard(new Tile(TileSuit.Pin, 1));

		foreach (var seat in new[] { Seat.West, Seat.North, Seat.East })
		{
			engine.DrawForCurrentPlayer();
			engine.Discard(engine.Hands[seat].ConcealedTiles[^1]);
		}

		engine.DrawForCurrentPlayer();

		engine.Discard(pinNine);

		Assert.Contains(pinNine, engine.Hands[Seat.South].Discards);
	}

	/// <summary>パス条件: ポン直後、成立に使った牌と同じ種類はIsKuikaeForbiddenがtrueを返すこと。</summary>
	[Fact]
	public void IsKuikaeForbidden_SameKindAsJustPonnedTile_ReturnsTrue()
	{
		var pinNine = new Tile(TileSuit.Pin, 9);
		var hands = new Dictionary<Seat, Hand>
		{
			[Seat.East] = new Hand(CreateThirteenFillerTiles()),
			[Seat.South] = new Hand(
			[
				pinNine, pinNine, pinNine,
				new Tile(TileSuit.Man, 1), new Tile(TileSuit.Man, 2), new Tile(TileSuit.Man, 3),
				new Tile(TileSuit.Man, 4), new Tile(TileSuit.Man, 5), new Tile(TileSuit.Man, 6),
				new Tile(TileSuit.Man, 7), new Tile(TileSuit.Man, 8), new Tile(TileSuit.Man, 9),
				new Tile(TileSuit.Pin, 1),
			]),
			[Seat.West] = new Hand(CreateThirteenFillerTiles()),
			[Seat.North] = new Hand(CreateThirteenFillerTiles()),
		};
		var engine = new MahjongEngine(
			Wall.CreateShuffled(new Random(1)), hands, Seat.South, (pinNine, Seat.East));
		engine.CallPon(Seat.South, pinNine, pinNine);

		Assert.True(engine.IsKuikaeForbidden(pinNine));
	}

	/// <summary>パス条件: ポン直後でも、成立に使った牌と異なる種類はIsKuikaeForbiddenがfalseを返すこと。</summary>
	[Fact]
	public void IsKuikaeForbidden_DifferentKind_ReturnsFalse()
	{
		var pinNine = new Tile(TileSuit.Pin, 9);
		var hands = new Dictionary<Seat, Hand>
		{
			[Seat.East] = new Hand(CreateThirteenFillerTiles()),
			[Seat.South] = new Hand(
			[
				pinNine, pinNine, pinNine,
				new Tile(TileSuit.Man, 1), new Tile(TileSuit.Man, 2), new Tile(TileSuit.Man, 3),
				new Tile(TileSuit.Man, 4), new Tile(TileSuit.Man, 5), new Tile(TileSuit.Man, 6),
				new Tile(TileSuit.Man, 7), new Tile(TileSuit.Man, 8), new Tile(TileSuit.Man, 9),
				new Tile(TileSuit.Pin, 1),
			]),
			[Seat.West] = new Hand(CreateThirteenFillerTiles()),
			[Seat.North] = new Hand(CreateThirteenFillerTiles()),
		};
		var engine = new MahjongEngine(
			Wall.CreateShuffled(new Random(1)), hands, Seat.South, (pinNine, Seat.East));
		engine.CallPon(Seat.South, pinNine, pinNine);

		Assert.False(engine.IsKuikaeForbidden(new Tile(TileSuit.Pin, 1)));
	}

	/// <summary>パス条件: 直前にポン・チーが無い場合、IsKuikaeForbiddenは常にfalseを返すこと。</summary>
	[Fact]
	public void IsKuikaeForbidden_NoRecentCall_ReturnsFalse()
	{
		var hands = new Dictionary<Seat, Hand>
		{
			[Seat.East] = new Hand(CreateThirteenFillerTiles()),
			[Seat.South] = new Hand(CreateThirteenFillerTiles()),
			[Seat.West] = new Hand(CreateThirteenFillerTiles()),
			[Seat.North] = new Hand(CreateThirteenFillerTiles()),
		};
		var engine = new MahjongEngine(Wall.CreateShuffled(new Random(1)), hands, Seat.East, lastDiscard: null);

		Assert.False(engine.IsKuikaeForbidden(new Tile(TileSuit.Pin, 9)));
	}

	/// <summary>
	/// パス条件: 対応するポンが存在しない場合、CallAddedKan() が ArgumentException になること
	/// （Hand.AddedKan() からの伝播確認）。
	/// </summary>
	[Fact]
	public void CallAddedKan_WithoutMatchingPon_Throws()
	{
		var eastHand = new Hand(CreateThirteenFillerTiles());
		eastHand.Draw(new Tile(TileSuit.Pin, 1));
		var hands = new Dictionary<Seat, Hand>
		{
			[Seat.East] = eastHand,
			[Seat.South] = new Hand(CreateThirteenFillerTiles()),
			[Seat.West] = new Hand(CreateThirteenFillerTiles()),
			[Seat.North] = new Hand(CreateThirteenFillerTiles()),
		};
		var engine = new MahjongEngine(Wall.CreateShuffled(new Random(1)), hands, Seat.East, lastDiscard: null);

		Assert.Throws<ArgumentException>(() => engine.CallAddedKan(new Tile(TileSuit.Pin, 1)));
	}

	/// <summary>
	/// パス条件: 暗槓成立後に嶺上牌でツモ和了した場合、WinningYaku に Yaku.RinshanKaihou が含まれること。
	/// 嶺上牌のツモで生牌山も0枚になるが、Yaku.Haitei は含まれない（嶺上開花が優先される排他確認）。
	/// </summary>
	[Fact]
	public void CallTsumo_AfterClosedKanRinshanDraw_WinningYakuContainsRinshanKaihouNotHaitei()
	{
		var manOne = new Tile(TileSuit.Man, 1);
		List<Tile> startingTiles =
		[
			manOne, manOne, manOne,
			new Tile(TileSuit.Pin, 4), new Tile(TileSuit.Pin, 5), new Tile(TileSuit.Pin, 6),
			new Tile(TileSuit.Sou, 5), new Tile(TileSuit.Sou, 6), new Tile(TileSuit.Sou, 7),
			new Tile(TileSuit.Man, 8), new Tile(TileSuit.Man, 8),
			new Tile(TileSuit.Pin, 1), new Tile(TileSuit.Pin, 2),
		];
		var eastHand = new Hand(startingTiles);
		eastHand.Draw(manOne);
		var hands = new Dictionary<Seat, Hand>
		{
			[Seat.East] = eastHand,
			[Seat.South] = new Hand(CreateThirteenFillerTiles()),
			[Seat.West] = new Hand(CreateThirteenFillerTiles()),
			[Seat.North] = new Hand(CreateThirteenFillerTiles()),
		};
		var rinshanTile = new Tile(TileSuit.Pin, 3);
		var wall = new Wall(
			liveWall: [new Tile(TileSuit.Honor, 1)],
			deadWall:
			[
				new Tile(TileSuit.Honor, 2), new Tile(TileSuit.Honor, 4),
				new Tile(TileSuit.Honor, 4), new Tile(TileSuit.Honor, 4),
				rinshanTile,
			]);
		var engine = new MahjongEngine(wall, hands, Seat.East, lastDiscard: null);

		engine.CallClosedKan(manOne, manOne, manOne, manOne);
		engine.CallTsumo();

		Assert.Equal(0, engine.LiveWallCount);
		Assert.Contains(Yaku.RinshanKaihou, engine.WinningYaku[Seat.East]);
		Assert.DoesNotContain(Yaku.Haitei, engine.WinningYaku[Seat.East]);
	}

	/// <summary>
	/// パス条件: 生牌山が0枚の状態で（嶺上牌ではない）通常のツモ和了をした場合、
	/// WinningYaku に Yaku.Haitei が含まれること。
	/// </summary>
	[Fact]
	public void CallTsumo_WithEmptyLiveWall_WinningYakuContainsHaitei()
	{
		List<Tile> startingTiles =
		[
			new Tile(TileSuit.Man, 2), new Tile(TileSuit.Man, 3), new Tile(TileSuit.Man, 4),
			new Tile(TileSuit.Pin, 3), new Tile(TileSuit.Pin, 4), new Tile(TileSuit.Pin, 5),
			new Tile(TileSuit.Sou, 5), new Tile(TileSuit.Sou, 6), new Tile(TileSuit.Sou, 7),
			new Tile(TileSuit.Man, 8), new Tile(TileSuit.Man, 8), new Tile(TileSuit.Man, 8),
			new Tile(TileSuit.Pin, 2),
		];
		var eastHand = new Hand(startingTiles);
		eastHand.Draw(new Tile(TileSuit.Pin, 2));
		var hands = new Dictionary<Seat, Hand>
		{
			[Seat.East] = eastHand,
			[Seat.South] = new Hand(CreateThirteenFillerTiles()),
			[Seat.West] = new Hand(CreateThirteenFillerTiles()),
			[Seat.North] = new Hand(CreateThirteenFillerTiles()),
		};
		var wall = new Wall(liveWall: [], deadWall: [new Tile(TileSuit.Honor, 1)]);
		var engine = new MahjongEngine(wall, hands, Seat.East, lastDiscard: null);

		engine.CallTsumo();

		Assert.Contains(Yaku.Haitei, engine.WinningYaku[Seat.East]);
	}

	/// <summary>パス条件: 生牌山が0枚の状態でロン和了した場合、WinningYaku に Yaku.Houtei が含まれること。</summary>
	[Fact]
	public void CallRon_WithEmptyLiveWall_WinningYakuContainsHoutei()
	{
		var discardedTile = new Tile(TileSuit.Pin, 2);
		var hands = new Dictionary<Seat, Hand>
		{
			[Seat.East] = new Hand(CreateThirteenFillerTiles()),
			[Seat.South] = new Hand(
			[
				new Tile(TileSuit.Man, 2), new Tile(TileSuit.Man, 3), new Tile(TileSuit.Man, 4),
				new Tile(TileSuit.Pin, 3), new Tile(TileSuit.Pin, 4), new Tile(TileSuit.Pin, 5),
				new Tile(TileSuit.Sou, 5), new Tile(TileSuit.Sou, 6), new Tile(TileSuit.Sou, 7),
				new Tile(TileSuit.Man, 8), new Tile(TileSuit.Man, 8), new Tile(TileSuit.Man, 8),
				new Tile(TileSuit.Pin, 2),
			]),
			[Seat.West] = new Hand(CreateThirteenFillerTiles()),
			[Seat.North] = new Hand(CreateThirteenFillerTiles()),
		};
		var wall = new Wall(liveWall: [], deadWall: [new Tile(TileSuit.Honor, 1)]);
		var engine = new MahjongEngine(wall, hands, Seat.South, (discardedTile, Seat.East));

		engine.CallRon(Seat.South);

		Assert.Contains(Yaku.Houtei, engine.WinningYaku[Seat.South]);
	}

	/// <summary>パス条件: 親が配牌後の最初のツモで和了形になっている場合、WinningYaku に Yaku.Tenhou が含まれること。</summary>
	[Fact]
	public void CallTsumo_DealerFirstDraw_WinningYakuContainsTenhou()
	{
		List<Tile> startingTiles =
		[
			new Tile(TileSuit.Man, 2), new Tile(TileSuit.Man, 3), new Tile(TileSuit.Man, 4),
			new Tile(TileSuit.Pin, 3), new Tile(TileSuit.Pin, 4), new Tile(TileSuit.Pin, 5),
			new Tile(TileSuit.Sou, 5), new Tile(TileSuit.Sou, 6), new Tile(TileSuit.Sou, 7),
			new Tile(TileSuit.Man, 8), new Tile(TileSuit.Man, 8), new Tile(TileSuit.Man, 8),
			new Tile(TileSuit.Pin, 2),
		];
		var eastHand = new Hand(startingTiles);
		eastHand.Draw(new Tile(TileSuit.Pin, 2));
		var hands = new Dictionary<Seat, Hand>
		{
			[Seat.East] = eastHand,
			[Seat.South] = new Hand(CreateThirteenFillerTiles()),
			[Seat.West] = new Hand(CreateThirteenFillerTiles()),
			[Seat.North] = new Hand(CreateThirteenFillerTiles()),
		};
		var engine = new MahjongEngine(Wall.CreateShuffled(new Random(1)), hands, Seat.East, lastDiscard: null);

		engine.CallTsumo();

		Assert.Contains(Yaku.Tenhou, engine.WinningYaku[Seat.East]);
		Assert.DoesNotContain(Yaku.Chiihou, engine.WinningYaku[Seat.East]);
	}

	/// <summary>
	/// パス条件: 親が一度打牌した後（＝最初のツモではない）にツモ和了した場合、Yaku.Tenhou は含まれないこと。
	/// </summary>
	[Fact]
	public void CallTsumo_DealerNotFirstDraw_WinningYakuDoesNotContainTenhou()
	{
		List<Tile> startingTiles =
		[
			new Tile(TileSuit.Man, 2), new Tile(TileSuit.Man, 3), new Tile(TileSuit.Man, 4),
			new Tile(TileSuit.Pin, 3), new Tile(TileSuit.Pin, 4), new Tile(TileSuit.Pin, 5),
			new Tile(TileSuit.Sou, 5), new Tile(TileSuit.Sou, 6), new Tile(TileSuit.Sou, 7),
			new Tile(TileSuit.Man, 8), new Tile(TileSuit.Man, 8), new Tile(TileSuit.Man, 8),
			new Tile(TileSuit.Pin, 2),
		];
		var eastHand = new Hand(startingTiles);
		eastHand.Draw(new Tile(TileSuit.Honor, 7));
		eastHand.Discard(new Tile(TileSuit.Honor, 7));
		eastHand.Draw(new Tile(TileSuit.Pin, 2));
		var hands = new Dictionary<Seat, Hand>
		{
			[Seat.East] = eastHand,
			[Seat.South] = new Hand(CreateThirteenFillerTiles()),
			[Seat.West] = new Hand(CreateThirteenFillerTiles()),
			[Seat.North] = new Hand(CreateThirteenFillerTiles()),
		};
		var engine = new MahjongEngine(Wall.CreateShuffled(new Random(1)), hands, Seat.East, lastDiscard: null);

		engine.CallTsumo();

		Assert.DoesNotContain(Yaku.Tenhou, engine.WinningYaku[Seat.East]);
	}

	/// <summary>
	/// パス条件: 子が最初のツモで、それまで誰も鳴いていない状態で和了形になっている場合、
	/// WinningYaku に Yaku.Chiihou が含まれること。
	/// </summary>
	[Fact]
	public void CallTsumo_NonDealerFirstDrawNoCalls_WinningYakuContainsChiihou()
	{
		List<Tile> startingTiles =
		[
			new Tile(TileSuit.Man, 2), new Tile(TileSuit.Man, 3), new Tile(TileSuit.Man, 4),
			new Tile(TileSuit.Pin, 3), new Tile(TileSuit.Pin, 4), new Tile(TileSuit.Pin, 5),
			new Tile(TileSuit.Sou, 5), new Tile(TileSuit.Sou, 6), new Tile(TileSuit.Sou, 7),
			new Tile(TileSuit.Man, 8), new Tile(TileSuit.Man, 8), new Tile(TileSuit.Man, 8),
			new Tile(TileSuit.Pin, 2),
		];
		var southHand = new Hand(startingTiles);
		southHand.Draw(new Tile(TileSuit.Pin, 2));
		var hands = new Dictionary<Seat, Hand>
		{
			[Seat.East] = new Hand(CreateThirteenFillerTiles()),
			[Seat.South] = southHand,
			[Seat.West] = new Hand(CreateThirteenFillerTiles()),
			[Seat.North] = new Hand(CreateThirteenFillerTiles()),
		};
		var engine = new MahjongEngine(Wall.CreateShuffled(new Random(1)), hands, Seat.South, lastDiscard: null);

		engine.CallTsumo();

		Assert.Contains(Yaku.Chiihou, engine.WinningYaku[Seat.South]);
	}

	/// <summary>
	/// パス条件: 子の最初のツモの前に他家の鳴き（ポン）が発生していた場合、Yaku.Chiihou は含まれないこと。
	/// </summary>
	[Fact]
	public void CallTsumo_NonDealerFirstDrawAfterEarlierCall_WinningYakuDoesNotContainChiihou()
	{
		var eastHand = new Hand(CreateThirteenFillerTiles());
		List<Tile> northTiles =
		[
			new Tile(TileSuit.Pin, 5), new Tile(TileSuit.Pin, 5),
			new Tile(TileSuit.Man, 1), new Tile(TileSuit.Man, 2), new Tile(TileSuit.Man, 3),
			new Tile(TileSuit.Man, 4), new Tile(TileSuit.Man, 5), new Tile(TileSuit.Man, 6),
			new Tile(TileSuit.Man, 7), new Tile(TileSuit.Man, 8), new Tile(TileSuit.Man, 9),
			new Tile(TileSuit.Pin, 1), new Tile(TileSuit.Pin, 2),
		];
		var northHand = new Hand(northTiles);
		List<Tile> southTiles =
		[
			new Tile(TileSuit.Man, 2), new Tile(TileSuit.Man, 3), new Tile(TileSuit.Man, 4),
			new Tile(TileSuit.Pin, 3), new Tile(TileSuit.Pin, 4), new Tile(TileSuit.Pin, 5),
			new Tile(TileSuit.Sou, 5), new Tile(TileSuit.Sou, 6), new Tile(TileSuit.Sou, 7),
			new Tile(TileSuit.Man, 8), new Tile(TileSuit.Man, 8), new Tile(TileSuit.Man, 8),
			new Tile(TileSuit.Pin, 2),
		];
		var southHand = new Hand(southTiles);
		var hands = new Dictionary<Seat, Hand>
		{
			[Seat.East] = eastHand,
			[Seat.South] = southHand,
			[Seat.West] = new Hand(CreateThirteenFillerTiles()),
			[Seat.North] = northHand,
		};
		var wall = new Wall(
			liveWall: [new Tile(TileSuit.Pin, 2), new Tile(TileSuit.Pin, 6), new Tile(TileSuit.Pin, 5)],
			deadWall: [new Tile(TileSuit.Honor, 1)]);
		var engine = new MahjongEngine(wall, hands, Seat.East, lastDiscard: null);

		engine.DrawForCurrentPlayer();
		engine.Discard(new Tile(TileSuit.Pin, 5));
		engine.CallPon(Seat.North, new Tile(TileSuit.Pin, 5), new Tile(TileSuit.Pin, 5));
		engine.Discard(new Tile(TileSuit.Man, 1));
		engine.DrawForCurrentPlayer();
		engine.Discard(new Tile(TileSuit.Pin, 6));
		engine.DrawForCurrentPlayer();

		engine.CallTsumo();

		Assert.DoesNotContain(Yaku.Chiihou, engine.WinningYaku[Seat.South]);
	}

	/// <summary>
	/// パス条件: 最初の打牌でリーチ宣言し、それまで誰も鳴いていない状態で和了した場合、
	/// WinningYaku に Yaku.DaburuRiichi が含まれ、Yaku.Riichi は含まれないこと。
	/// </summary>
	[Fact]
	public void CallTsumo_RiichiOnFirstDiscardNoCalls_WinningYakuContainsDaburuRiichi()
	{
		List<Tile> eastStartingTiles =
		[
			new Tile(TileSuit.Man, 2), new Tile(TileSuit.Man, 3), new Tile(TileSuit.Man, 4),
			new Tile(TileSuit.Pin, 3), new Tile(TileSuit.Pin, 4), new Tile(TileSuit.Pin, 5),
			new Tile(TileSuit.Sou, 5), new Tile(TileSuit.Sou, 6), new Tile(TileSuit.Sou, 7),
			new Tile(TileSuit.Man, 8), new Tile(TileSuit.Man, 8), new Tile(TileSuit.Man, 8),
			new Tile(TileSuit.Pin, 9),
		];
		var eastHand = new Hand(eastStartingTiles);
		var hands = new Dictionary<Seat, Hand>
		{
			[Seat.East] = eastHand,
			[Seat.South] = new Hand(CreateThirteenFillerTiles()),
			[Seat.West] = new Hand(CreateThirteenFillerTiles()),
			[Seat.North] = new Hand(CreateThirteenFillerTiles()),
		};
		var wall = new Wall(
			liveWall:
			[
				new Tile(TileSuit.Pin, 9),
				new Tile(TileSuit.Sou, 3), new Tile(TileSuit.Sou, 2), new Tile(TileSuit.Sou, 1),
				new Tile(TileSuit.Honor, 7),
			],
			deadWall: [new Tile(TileSuit.Honor, 1), new Tile(TileSuit.Honor, 1)]);
		var engine = new MahjongEngine(wall, hands, Seat.East, lastDiscard: null);

		engine.DrawForCurrentPlayer();
		engine.Riichi(new Tile(TileSuit.Honor, 7));
		engine.DrawForCurrentPlayer();
		engine.Discard(new Tile(TileSuit.Sou, 1));
		engine.DrawForCurrentPlayer();
		engine.Discard(new Tile(TileSuit.Sou, 2));
		engine.DrawForCurrentPlayer();
		engine.Discard(new Tile(TileSuit.Sou, 3));
		engine.DrawForCurrentPlayer();

		engine.CallTsumo();

		Assert.Contains(Yaku.DaburuRiichi, engine.WinningYaku[Seat.East]);
		Assert.DoesNotContain(Yaku.Riichi, engine.WinningYaku[Seat.East]);
	}

	/// <summary>
	/// パス条件: 2巡目以降の打牌でリーチ宣言した場合は通常の Yaku.Riichi のみが含まれ、
	/// Yaku.DaburuRiichi は含まれないこと。
	/// </summary>
	[Fact]
	public void CallTsumo_RiichiOnSecondDiscard_WinningYakuContainsRiichiNotDaburuRiichi()
	{
		List<Tile> eastStartingTiles =
		[
			new Tile(TileSuit.Man, 2), new Tile(TileSuit.Man, 3), new Tile(TileSuit.Man, 4),
			new Tile(TileSuit.Pin, 3), new Tile(TileSuit.Pin, 4), new Tile(TileSuit.Pin, 5),
			new Tile(TileSuit.Sou, 5), new Tile(TileSuit.Sou, 6), new Tile(TileSuit.Sou, 7),
			new Tile(TileSuit.Man, 8), new Tile(TileSuit.Man, 8), new Tile(TileSuit.Man, 8),
			new Tile(TileSuit.Pin, 9),
		];
		var eastHand = new Hand(eastStartingTiles);
		var hands = new Dictionary<Seat, Hand>
		{
			[Seat.East] = eastHand,
			[Seat.South] = new Hand(CreateThirteenFillerTiles()),
			[Seat.West] = new Hand(CreateThirteenFillerTiles()),
			[Seat.North] = new Hand(CreateThirteenFillerTiles()),
		};
		var wall = new Wall(
			liveWall:
			[
				new Tile(TileSuit.Pin, 9),
				new Tile(TileSuit.Sou, 3), new Tile(TileSuit.Sou, 2), new Tile(TileSuit.Sou, 1),
				new Tile(TileSuit.Honor, 6),
				new Tile(TileSuit.Sou, 3), new Tile(TileSuit.Sou, 2), new Tile(TileSuit.Sou, 1),
				new Tile(TileSuit.Honor, 7),
			],
			deadWall: [new Tile(TileSuit.Honor, 1), new Tile(TileSuit.Honor, 1)]);
		var engine = new MahjongEngine(wall, hands, Seat.East, lastDiscard: null);

		engine.DrawForCurrentPlayer();
		engine.Discard(new Tile(TileSuit.Honor, 7));
		engine.DrawForCurrentPlayer();
		engine.Discard(new Tile(TileSuit.Sou, 1));
		engine.DrawForCurrentPlayer();
		engine.Discard(new Tile(TileSuit.Sou, 2));
		engine.DrawForCurrentPlayer();
		engine.Discard(new Tile(TileSuit.Sou, 3));
		engine.DrawForCurrentPlayer();
		engine.Riichi(new Tile(TileSuit.Honor, 6));
		engine.DrawForCurrentPlayer();
		engine.Discard(new Tile(TileSuit.Sou, 1));
		engine.DrawForCurrentPlayer();
		engine.Discard(new Tile(TileSuit.Sou, 2));
		engine.DrawForCurrentPlayer();
		engine.Discard(new Tile(TileSuit.Sou, 3));
		engine.DrawForCurrentPlayer();

		engine.CallTsumo();

		Assert.Contains(Yaku.Riichi, engine.WinningYaku[Seat.East]);
		Assert.DoesNotContain(Yaku.DaburuRiichi, engine.WinningYaku[Seat.East]);
	}

	/// <summary>
	/// パス条件: 最初の打牌でリーチ宣言したが、それより前に他家の鳴きが発生していた場合は
	/// 通常の Yaku.Riichi のみが含まれ、Yaku.DaburuRiichi は含まれないこと。
	/// </summary>
	[Fact]
	public void CallTsumo_RiichiOnFirstDiscardAfterEarlierCall_WinningYakuContainsRiichiNotDaburuRiichi()
	{
		var eastHand = new Hand(CreateThirteenFillerTiles());
		List<Tile> northTiles =
		[
			new Tile(TileSuit.Pin, 5), new Tile(TileSuit.Pin, 5),
			new Tile(TileSuit.Man, 1), new Tile(TileSuit.Man, 2), new Tile(TileSuit.Man, 3),
			new Tile(TileSuit.Man, 4), new Tile(TileSuit.Man, 5), new Tile(TileSuit.Man, 6),
			new Tile(TileSuit.Man, 7), new Tile(TileSuit.Man, 8), new Tile(TileSuit.Man, 9),
			new Tile(TileSuit.Pin, 1), new Tile(TileSuit.Pin, 2),
		];
		var northHand = new Hand(northTiles);
		List<Tile> southStartingTiles =
		[
			new Tile(TileSuit.Man, 2), new Tile(TileSuit.Man, 3), new Tile(TileSuit.Man, 4),
			new Tile(TileSuit.Pin, 3), new Tile(TileSuit.Pin, 4), new Tile(TileSuit.Pin, 5),
			new Tile(TileSuit.Sou, 5), new Tile(TileSuit.Sou, 6), new Tile(TileSuit.Sou, 7),
			new Tile(TileSuit.Man, 8), new Tile(TileSuit.Man, 8), new Tile(TileSuit.Man, 8),
			new Tile(TileSuit.Pin, 9),
		];
		var southHand = new Hand(southStartingTiles);
		var hands = new Dictionary<Seat, Hand>
		{
			[Seat.East] = eastHand,
			[Seat.South] = southHand,
			[Seat.West] = new Hand(CreateThirteenFillerTiles()),
			[Seat.North] = northHand,
		};
		var wall = new Wall(
			liveWall:
			[
				new Tile(TileSuit.Pin, 9),
				new Tile(TileSuit.Sou, 3), new Tile(TileSuit.Sou, 2), new Tile(TileSuit.Sou, 1),
				new Tile(TileSuit.Honor, 7),
				new Tile(TileSuit.Pin, 6),
				new Tile(TileSuit.Pin, 5),
			],
			deadWall: [new Tile(TileSuit.Honor, 1), new Tile(TileSuit.Honor, 1)]);
		var engine = new MahjongEngine(wall, hands, Seat.East, lastDiscard: null);

		engine.DrawForCurrentPlayer();
		engine.Discard(new Tile(TileSuit.Pin, 5));
		engine.CallPon(Seat.North, new Tile(TileSuit.Pin, 5), new Tile(TileSuit.Pin, 5));
		engine.Discard(new Tile(TileSuit.Man, 1));
		engine.DrawForCurrentPlayer();
		engine.Discard(new Tile(TileSuit.Pin, 6));
		engine.DrawForCurrentPlayer();
		engine.Riichi(new Tile(TileSuit.Honor, 7));
		engine.DrawForCurrentPlayer();
		engine.Discard(new Tile(TileSuit.Sou, 1));
		engine.DrawForCurrentPlayer();
		engine.Discard(new Tile(TileSuit.Sou, 2));
		engine.DrawForCurrentPlayer();
		engine.Discard(new Tile(TileSuit.Sou, 3));
		engine.DrawForCurrentPlayer();

		engine.CallTsumo();

		Assert.Contains(Yaku.Riichi, engine.WinningYaku[Seat.South]);
		Assert.DoesNotContain(Yaku.DaburuRiichi, engine.WinningYaku[Seat.South]);
	}

	/// <summary>
	/// パス条件: リーチ宣言後、次の自分の打牌が来る前に他家の捨て牌にロンした場合、
	/// WinningYaku に Yaku.Ippatsu が含まれること。
	/// </summary>
	[Fact]
	public void CallRon_AfterRiichiBeforeNextOwnDraw_WinningYakuContainsIppatsu()
	{
		List<Tile> eastStartingTiles =
		[
			new Tile(TileSuit.Man, 2), new Tile(TileSuit.Man, 3), new Tile(TileSuit.Man, 4),
			new Tile(TileSuit.Pin, 3), new Tile(TileSuit.Pin, 4), new Tile(TileSuit.Pin, 5),
			new Tile(TileSuit.Sou, 5), new Tile(TileSuit.Sou, 6), new Tile(TileSuit.Sou, 7),
			new Tile(TileSuit.Man, 8), new Tile(TileSuit.Man, 8), new Tile(TileSuit.Man, 8),
			new Tile(TileSuit.Pin, 9),
		];
		var eastHand = new Hand(eastStartingTiles);
		var hands = new Dictionary<Seat, Hand>
		{
			[Seat.East] = eastHand,
			[Seat.South] = new Hand(CreateThirteenFillerTiles()),
			[Seat.West] = new Hand(CreateThirteenFillerTiles()),
			[Seat.North] = new Hand(CreateThirteenFillerTiles()),
		};
		var wall = new Wall(
			liveWall: [new Tile(TileSuit.Pin, 9), new Tile(TileSuit.Honor, 7)],
			deadWall: [new Tile(TileSuit.Honor, 1), new Tile(TileSuit.Honor, 1)]);
		var engine = new MahjongEngine(wall, hands, Seat.East, lastDiscard: null);

		engine.DrawForCurrentPlayer();
		engine.Riichi(new Tile(TileSuit.Honor, 7));
		engine.DrawForCurrentPlayer();
		engine.Discard(new Tile(TileSuit.Pin, 9));
		engine.CallRon(Seat.East);

		Assert.Contains(Yaku.Ippatsu, engine.WinningYaku[Seat.East]);
	}

	/// <summary>
	/// パス条件: リーチ宣言後、次の自分のツモで和了（一発ツモ）した場合、WinningYaku に Yaku.Ippatsu が含まれること。
	/// </summary>
	[Fact]
	public void CallTsumo_OnNextDrawAfterRiichiNoCalls_WinningYakuContainsIppatsu()
	{
		List<Tile> eastStartingTiles =
		[
			new Tile(TileSuit.Man, 2), new Tile(TileSuit.Man, 3), new Tile(TileSuit.Man, 4),
			new Tile(TileSuit.Pin, 3), new Tile(TileSuit.Pin, 4), new Tile(TileSuit.Pin, 5),
			new Tile(TileSuit.Sou, 5), new Tile(TileSuit.Sou, 6), new Tile(TileSuit.Sou, 7),
			new Tile(TileSuit.Man, 8), new Tile(TileSuit.Man, 8), new Tile(TileSuit.Man, 8),
			new Tile(TileSuit.Pin, 9),
		];
		var eastHand = new Hand(eastStartingTiles);
		var hands = new Dictionary<Seat, Hand>
		{
			[Seat.East] = eastHand,
			[Seat.South] = new Hand(CreateThirteenFillerTiles()),
			[Seat.West] = new Hand(CreateThirteenFillerTiles()),
			[Seat.North] = new Hand(CreateThirteenFillerTiles()),
		};
		var wall = new Wall(
			liveWall:
			[
				new Tile(TileSuit.Pin, 9),
				new Tile(TileSuit.Sou, 3), new Tile(TileSuit.Sou, 2), new Tile(TileSuit.Sou, 1),
				new Tile(TileSuit.Honor, 7),
			],
			deadWall: [new Tile(TileSuit.Honor, 1), new Tile(TileSuit.Honor, 1)]);
		var engine = new MahjongEngine(wall, hands, Seat.East, lastDiscard: null);

		engine.DrawForCurrentPlayer();
		engine.Riichi(new Tile(TileSuit.Honor, 7));
		engine.DrawForCurrentPlayer();
		engine.Discard(new Tile(TileSuit.Sou, 1));
		engine.DrawForCurrentPlayer();
		engine.Discard(new Tile(TileSuit.Sou, 2));
		engine.DrawForCurrentPlayer();
		engine.Discard(new Tile(TileSuit.Sou, 3));
		engine.DrawForCurrentPlayer();

		engine.CallTsumo();

		Assert.Contains(Yaku.Ippatsu, engine.WinningYaku[Seat.East]);
	}

	/// <summary>
	/// パス条件: リーチ宣言後、次の自分の打牌より前に誰かが鳴いた場合、その後の和了に Yaku.Ippatsu は含まれないこと。
	/// </summary>
	[Fact]
	public void CallTsumo_AfterCallInterruptsIppatsuWindow_WinningYakuDoesNotContainIppatsu()
	{
		List<Tile> eastStartingTiles =
		[
			new Tile(TileSuit.Man, 2), new Tile(TileSuit.Man, 3), new Tile(TileSuit.Man, 4),
			new Tile(TileSuit.Pin, 3), new Tile(TileSuit.Pin, 4), new Tile(TileSuit.Pin, 5),
			new Tile(TileSuit.Sou, 5), new Tile(TileSuit.Sou, 6), new Tile(TileSuit.Sou, 7),
			new Tile(TileSuit.Man, 8), new Tile(TileSuit.Man, 8), new Tile(TileSuit.Man, 8),
			new Tile(TileSuit.Pin, 9),
		];
		var eastHand = new Hand(eastStartingTiles);
		List<Tile> westTiles =
		[
			new Tile(TileSuit.Honor, 6), new Tile(TileSuit.Honor, 6),
			new Tile(TileSuit.Man, 1), new Tile(TileSuit.Man, 2), new Tile(TileSuit.Man, 3),
			new Tile(TileSuit.Man, 4), new Tile(TileSuit.Man, 5), new Tile(TileSuit.Man, 6),
			new Tile(TileSuit.Man, 7), new Tile(TileSuit.Man, 8), new Tile(TileSuit.Man, 9),
			new Tile(TileSuit.Pin, 1), new Tile(TileSuit.Pin, 2),
		];
		var westHand = new Hand(westTiles);
		var hands = new Dictionary<Seat, Hand>
		{
			[Seat.East] = eastHand,
			[Seat.South] = new Hand(CreateThirteenFillerTiles()),
			[Seat.West] = westHand,
			[Seat.North] = new Hand(CreateThirteenFillerTiles()),
		};
		var wall = new Wall(
			liveWall: [new Tile(TileSuit.Pin, 9), new Tile(TileSuit.Sou, 1), new Tile(TileSuit.Honor, 6)],
			deadWall: [new Tile(TileSuit.Honor, 1), new Tile(TileSuit.Honor, 1)]);
		var engine = new MahjongEngine(wall, hands, Seat.East, lastDiscard: null);

		engine.DrawForCurrentPlayer();
		engine.Riichi(new Tile(TileSuit.Honor, 6));
		engine.CallPon(Seat.West, new Tile(TileSuit.Honor, 6), new Tile(TileSuit.Honor, 6));
		engine.Discard(new Tile(TileSuit.Man, 1));
		engine.DrawForCurrentPlayer();
		engine.Discard(new Tile(TileSuit.Sou, 1));
		engine.DrawForCurrentPlayer();

		engine.CallTsumo();

		Assert.DoesNotContain(Yaku.Ippatsu, engine.WinningYaku[Seat.East]);
	}

	/// <summary>
	/// パス条件: リーチ宣言後、自分が一度ツモって和了せずに打牌した後（＝一発ウィンドウを過ぎた後）に
	/// 和了した場合、Yaku.Ippatsu は含まれないこと。
	/// </summary>
	[Fact]
	public void CallTsumo_AfterOwnDiscardPassesIppatsuWindow_WinningYakuDoesNotContainIppatsu()
	{
		List<Tile> eastStartingTiles =
		[
			new Tile(TileSuit.Man, 2), new Tile(TileSuit.Man, 3), new Tile(TileSuit.Man, 4),
			new Tile(TileSuit.Pin, 3), new Tile(TileSuit.Pin, 4), new Tile(TileSuit.Pin, 5),
			new Tile(TileSuit.Sou, 5), new Tile(TileSuit.Sou, 6), new Tile(TileSuit.Sou, 7),
			new Tile(TileSuit.Man, 8), new Tile(TileSuit.Man, 8), new Tile(TileSuit.Man, 8),
			new Tile(TileSuit.Pin, 9),
		];
		var eastHand = new Hand(eastStartingTiles);
		var hands = new Dictionary<Seat, Hand>
		{
			[Seat.East] = eastHand,
			[Seat.South] = new Hand(CreateThirteenFillerTiles()),
			[Seat.West] = new Hand(CreateThirteenFillerTiles()),
			[Seat.North] = new Hand(CreateThirteenFillerTiles()),
		};
		var wall = new Wall(
			liveWall:
			[
				new Tile(TileSuit.Pin, 9),
				new Tile(TileSuit.Sou, 3), new Tile(TileSuit.Sou, 2), new Tile(TileSuit.Sou, 1),
				new Tile(TileSuit.Honor, 6),
				new Tile(TileSuit.Sou, 3), new Tile(TileSuit.Sou, 2), new Tile(TileSuit.Sou, 1),
				new Tile(TileSuit.Honor, 7),
			],
			deadWall: [new Tile(TileSuit.Honor, 1), new Tile(TileSuit.Honor, 1)]);
		var engine = new MahjongEngine(wall, hands, Seat.East, lastDiscard: null);

		engine.DrawForCurrentPlayer();
		engine.Riichi(new Tile(TileSuit.Honor, 7));
		engine.DrawForCurrentPlayer();
		engine.Discard(new Tile(TileSuit.Sou, 1));
		engine.DrawForCurrentPlayer();
		engine.Discard(new Tile(TileSuit.Sou, 2));
		engine.DrawForCurrentPlayer();
		engine.Discard(new Tile(TileSuit.Sou, 3));
		engine.DrawForCurrentPlayer();
		engine.Discard(new Tile(TileSuit.Honor, 6));
		engine.DrawForCurrentPlayer();
		engine.Discard(new Tile(TileSuit.Sou, 1));
		engine.DrawForCurrentPlayer();
		engine.Discard(new Tile(TileSuit.Sou, 2));
		engine.DrawForCurrentPlayer();
		engine.Discard(new Tile(TileSuit.Sou, 3));
		engine.DrawForCurrentPlayer();

		engine.CallTsumo();

		Assert.DoesNotContain(Yaku.Ippatsu, engine.WinningYaku[Seat.East]);
	}

	/// <summary>
	/// パス条件: ツモ和了で表ドラ1枚（Man1表示→Man2）を含む手は、WinningHanにドラ分の翻が加算されること
	/// （Tanyao=1 + MenzenTsumo=1 + ドラ1 = 3）。
	/// </summary>
	[Fact]
	public void CallTsumo_WithDora_AddsDoraToWinningHan()
	{
		List<Tile> startingTiles =
		[
			new Tile(TileSuit.Man, 2), new Tile(TileSuit.Man, 3), new Tile(TileSuit.Man, 4),
			new Tile(TileSuit.Pin, 3), new Tile(TileSuit.Pin, 4), new Tile(TileSuit.Pin, 5),
			new Tile(TileSuit.Sou, 5), new Tile(TileSuit.Sou, 6), new Tile(TileSuit.Sou, 7),
			new Tile(TileSuit.Man, 8), new Tile(TileSuit.Man, 8), new Tile(TileSuit.Man, 8),
			new Tile(TileSuit.Pin, 2),
		];
		var eastHand = new Hand(startingTiles);
		eastHand.Draw(new Tile(TileSuit.Honor, 7));
		eastHand.Discard(new Tile(TileSuit.Honor, 7));
		eastHand.Draw(new Tile(TileSuit.Pin, 2));
		var hands = new Dictionary<Seat, Hand>
		{
			[Seat.East] = eastHand,
			[Seat.South] = new Hand(CreateThirteenFillerTiles()),
			[Seat.West] = new Hand(CreateThirteenFillerTiles()),
			[Seat.North] = new Hand(CreateThirteenFillerTiles()),
		};
		var wall = new Wall(
			liveWall: [new Tile(TileSuit.Sou, 9)],
			deadWall: [new Tile(TileSuit.Man, 1), new Tile(TileSuit.Honor, 1)]);
		var engine = new MahjongEngine(wall, hands, Seat.East, lastDiscard: null);

		engine.CallTsumo();

		Assert.Equal(3, engine.WinningHan[Seat.East]);
	}

	/// <summary>
	/// パス条件: リーチしていない和了では、裏ドラ表示牌（Man1表示→Man2）が手牌に一致していても
	/// 裏ドラは加算されないこと（MenzenTsumo=1のみ）。
	/// </summary>
	[Fact]
	public void CallTsumo_WithoutRiichi_DoesNotAddUraDora()
	{
		List<Tile> eastStartingTiles =
		[
			new Tile(TileSuit.Man, 2), new Tile(TileSuit.Man, 3), new Tile(TileSuit.Man, 4),
			new Tile(TileSuit.Pin, 3), new Tile(TileSuit.Pin, 4), new Tile(TileSuit.Pin, 5),
			new Tile(TileSuit.Sou, 5), new Tile(TileSuit.Sou, 6), new Tile(TileSuit.Sou, 7),
			new Tile(TileSuit.Man, 8), new Tile(TileSuit.Man, 8), new Tile(TileSuit.Man, 8),
			new Tile(TileSuit.Pin, 9),
		];
		var eastHand = new Hand(eastStartingTiles);
		eastHand.Draw(new Tile(TileSuit.Honor, 7));
		eastHand.Discard(new Tile(TileSuit.Honor, 7));
		eastHand.Draw(new Tile(TileSuit.Pin, 9));
		var hands = new Dictionary<Seat, Hand>
		{
			[Seat.East] = eastHand,
			[Seat.South] = new Hand(CreateThirteenFillerTiles()),
			[Seat.West] = new Hand(CreateThirteenFillerTiles()),
			[Seat.North] = new Hand(CreateThirteenFillerTiles()),
		};
		var wall = new Wall(
			liveWall: [new Tile(TileSuit.Sou, 9)],
			deadWall: [new Tile(TileSuit.Honor, 5), new Tile(TileSuit.Man, 1)]);
		var engine = new MahjongEngine(wall, hands, Seat.East, lastDiscard: null);

		engine.CallTsumo();

		Assert.Equal(1, engine.WinningHan[Seat.East]);
	}

	/// <summary>
	/// パス条件: リーチしている和了では、裏ドラ表示牌（Man1表示→Man2）が手牌に一致していれば
	/// 裏ドラも加算されること（Riichi=1 + MenzenTsumo=1 + 裏ドラ1 = 3）。
	/// </summary>
	[Fact]
	public void CallTsumo_WithRiichi_AddsUraDora()
	{
		List<Tile> eastStartingTiles =
		[
			new Tile(TileSuit.Man, 2), new Tile(TileSuit.Man, 3), new Tile(TileSuit.Man, 4),
			new Tile(TileSuit.Pin, 3), new Tile(TileSuit.Pin, 4), new Tile(TileSuit.Pin, 5),
			new Tile(TileSuit.Sou, 5), new Tile(TileSuit.Sou, 6), new Tile(TileSuit.Sou, 7),
			new Tile(TileSuit.Man, 8), new Tile(TileSuit.Man, 8), new Tile(TileSuit.Man, 8),
			new Tile(TileSuit.Pin, 9),
		];
		var eastHand = new Hand(eastStartingTiles);
		eastHand.Draw(new Tile(TileSuit.Honor, 7));
		eastHand.Riichi(new Tile(TileSuit.Honor, 7));
		eastHand.Draw(new Tile(TileSuit.Pin, 9));
		var hands = new Dictionary<Seat, Hand>
		{
			[Seat.East] = eastHand,
			[Seat.South] = new Hand(CreateThirteenFillerTiles()),
			[Seat.West] = new Hand(CreateThirteenFillerTiles()),
			[Seat.North] = new Hand(CreateThirteenFillerTiles()),
		};
		var wall = new Wall(
			liveWall: [new Tile(TileSuit.Sou, 9)],
			deadWall: [new Tile(TileSuit.Honor, 5), new Tile(TileSuit.Man, 1)]);
		var engine = new MahjongEngine(wall, hands, Seat.East, lastDiscard: null);

		engine.CallTsumo();

		Assert.Equal(3, engine.WinningHan[Seat.East]);
	}

	/// <summary>
	/// パス条件: 誰か（本テストでは牌山レベルで直接シミュレート）のカンで公開されたカンドラ表示牌
	/// （Man3表示→Man4）が、カンをしていない南家の和了にも加算されること（Tanyao=1 + MenzenTsumo=1 +
	/// カンドラ1 = 3。カンドラが特定プレイヤーのMeldではなく卓全体で共有されることの確認）。
	/// </summary>
	[Fact]
	public void CallTsumo_WithKanDoraRevealedAtTable_AddsKanDoraToWinningHan()
	{
		List<Tile> southStartingTiles =
		[
			new Tile(TileSuit.Man, 2), new Tile(TileSuit.Man, 3),
			new Tile(TileSuit.Pin, 3), new Tile(TileSuit.Pin, 4), new Tile(TileSuit.Pin, 5),
			new Tile(TileSuit.Sou, 5), new Tile(TileSuit.Sou, 6), new Tile(TileSuit.Sou, 7),
			new Tile(TileSuit.Man, 8), new Tile(TileSuit.Man, 8), new Tile(TileSuit.Man, 8),
			new Tile(TileSuit.Pin, 2), new Tile(TileSuit.Pin, 2),
		];
		var southHand = new Hand(southStartingTiles);
		southHand.Draw(new Tile(TileSuit.Man, 4));
		var hands = new Dictionary<Seat, Hand>
		{
			[Seat.East] = new Hand(CreateThirteenFillerTiles()),
			[Seat.South] = southHand,
			[Seat.West] = new Hand(CreateThirteenFillerTiles()),
			[Seat.North] = new Hand(CreateThirteenFillerTiles()),
		};
		List<Tile> deadWall =
		[
			new Tile(TileSuit.Honor, 4), new Tile(TileSuit.Honor, 4),
			new Tile(TileSuit.Man, 3), new Tile(TileSuit.Honor, 4),
			new Tile(TileSuit.Honor, 4), new Tile(TileSuit.Honor, 4), new Tile(TileSuit.Honor, 4),
			new Tile(TileSuit.Honor, 4), new Tile(TileSuit.Honor, 4), new Tile(TileSuit.Honor, 4),
			new Tile(TileSuit.Honor, 4), new Tile(TileSuit.Honor, 4), new Tile(TileSuit.Honor, 4),
			new Tile(TileSuit.Sou, 1),
		];
		var wall = new Wall(liveWall: [new Tile(TileSuit.Sou, 2), new Tile(TileSuit.Sou, 1)], deadWall);
		wall.DrawReplacement();
		var engine = new MahjongEngine(wall, hands, Seat.South, lastDiscard: null, hasAnyCallOccurred: true);

		engine.CallTsumo();

		Assert.Equal(3, engine.WinningHan[Seat.South]);
	}

	/// <summary>
	/// パス条件: リーチしている和了では、カン裏ドラ表示牌（Man3表示→Man4）が手牌に一致していれば
	/// カン裏ドラも加算されること（Riichi=1 + MenzenTsumo=1 + Tanyao=1 + カン裏ドラ1 = 4）。
	/// </summary>
	[Fact]
	public void CallTsumo_WithRiichiAndKanUraDoraRevealed_AddsKanUraDoraToWinningHan()
	{
		List<Tile> southStartingTiles =
		[
			new Tile(TileSuit.Man, 2), new Tile(TileSuit.Man, 3),
			new Tile(TileSuit.Pin, 3), new Tile(TileSuit.Pin, 4), new Tile(TileSuit.Pin, 5),
			new Tile(TileSuit.Sou, 5), new Tile(TileSuit.Sou, 6), new Tile(TileSuit.Sou, 7),
			new Tile(TileSuit.Man, 8), new Tile(TileSuit.Man, 8), new Tile(TileSuit.Man, 8),
			new Tile(TileSuit.Pin, 2), new Tile(TileSuit.Pin, 2),
		];
		var southHand = new Hand(southStartingTiles);
		southHand.Draw(new Tile(TileSuit.Honor, 7));
		southHand.Riichi(new Tile(TileSuit.Honor, 7));
		southHand.Draw(new Tile(TileSuit.Man, 4));
		var hands = new Dictionary<Seat, Hand>
		{
			[Seat.East] = new Hand(CreateThirteenFillerTiles()),
			[Seat.South] = southHand,
			[Seat.West] = new Hand(CreateThirteenFillerTiles()),
			[Seat.North] = new Hand(CreateThirteenFillerTiles()),
		};
		List<Tile> deadWall =
		[
			new Tile(TileSuit.Honor, 4), new Tile(TileSuit.Honor, 4),
			new Tile(TileSuit.Honor, 4), new Tile(TileSuit.Man, 3),
			new Tile(TileSuit.Honor, 4), new Tile(TileSuit.Honor, 4), new Tile(TileSuit.Honor, 4),
			new Tile(TileSuit.Honor, 4), new Tile(TileSuit.Honor, 4), new Tile(TileSuit.Honor, 4),
			new Tile(TileSuit.Honor, 4), new Tile(TileSuit.Honor, 4), new Tile(TileSuit.Honor, 4),
			new Tile(TileSuit.Sou, 1),
		];
		var wall = new Wall(liveWall: [new Tile(TileSuit.Sou, 2), new Tile(TileSuit.Sou, 1)], deadWall);
		wall.DrawReplacement();
		var engine = new MahjongEngine(wall, hands, Seat.South, lastDiscard: null);

		engine.CallTsumo();

		Assert.Equal(4, engine.WinningHan[Seat.South]);
	}

	/// <summary>パス条件: リーチ宣言で持ち点が1000点減り、RiichiStickPotが1000点増えること。</summary>
	[Fact]
	public void Riichi_DeductsThousandPointsAndAddsToRiichiStickPot()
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

		engine.Riichi(new Tile(TileSuit.Sou, 9));

		Assert.Equal(24000, engine.Scores[Seat.East]);
		Assert.Equal(1000, engine.RiichiStickPot);
	}

	/// <summary>パス条件: ツモ和了で供託を全て獲得し、RiichiStickPotが0に戻ること。</summary>
	[Fact]
	public void CallTsumo_WithRiichiStickPot_AwardsPotToWinnerAndResetsToZero()
	{
		List<Tile> startingTiles =
		[
			new Tile(TileSuit.Man, 2), new Tile(TileSuit.Man, 3), new Tile(TileSuit.Man, 4),
			new Tile(TileSuit.Pin, 3), new Tile(TileSuit.Pin, 4), new Tile(TileSuit.Pin, 5),
			new Tile(TileSuit.Sou, 5), new Tile(TileSuit.Sou, 6), new Tile(TileSuit.Sou, 7),
			new Tile(TileSuit.Man, 8), new Tile(TileSuit.Man, 8), new Tile(TileSuit.Man, 8),
			new Tile(TileSuit.Pin, 2),
		];
		var eastHand = new Hand(startingTiles);
		eastHand.Draw(new Tile(TileSuit.Honor, 7));
		eastHand.Discard(new Tile(TileSuit.Honor, 7));
		eastHand.Draw(new Tile(TileSuit.Pin, 2));
		var hands = new Dictionary<Seat, Hand>
		{
			[Seat.East] = eastHand,
			[Seat.South] = new Hand(CreateThirteenFillerTiles()),
			[Seat.West] = new Hand(CreateThirteenFillerTiles()),
			[Seat.North] = new Hand(CreateThirteenFillerTiles()),
		};
		var wall = new Wall(
			liveWall: [new Tile(TileSuit.Sou, 9)],
			deadWall: [new Tile(TileSuit.Honor, 5), new Tile(TileSuit.Honor, 1)]);
		var engine = new MahjongEngine(wall, hands, Seat.East, lastDiscard: null, riichiStickPot: 1000);

		engine.CallTsumo();

		Assert.Equal(29000, engine.Scores[Seat.East]);
		Assert.Equal(0, engine.RiichiStickPot);
	}

	/// <summary>パス条件: ダブロン時は放銃者に最も近い和了者が供託を総取りすること。</summary>
	[Fact]
	public void CallRon_TwoCallersWithRiichiStickPot_AwardsPotToCallerClosestToDiscarder()
	{
		var discardedTile = new Tile(TileSuit.Man, 9);
		var hands = new Dictionary<Seat, Hand>
		{
			[Seat.East] = new Hand(
			[
				new Tile(TileSuit.Man, 2), new Tile(TileSuit.Man, 3), new Tile(TileSuit.Man, 4),
				new Tile(TileSuit.Pin, 2), new Tile(TileSuit.Pin, 3), new Tile(TileSuit.Pin, 4),
				new Tile(TileSuit.Sou, 2), new Tile(TileSuit.Sou, 3), new Tile(TileSuit.Sou, 4),
				new Tile(TileSuit.Man, 7), new Tile(TileSuit.Man, 8),
				new Tile(TileSuit.Pin, 8), new Tile(TileSuit.Pin, 8),
			]),
			[Seat.South] = new Hand(
			[
				new Tile(TileSuit.Man, 5), new Tile(TileSuit.Man, 6), new Tile(TileSuit.Man, 7),
				new Tile(TileSuit.Pin, 5), new Tile(TileSuit.Pin, 6), new Tile(TileSuit.Pin, 7),
				new Tile(TileSuit.Sou, 5), new Tile(TileSuit.Sou, 6), new Tile(TileSuit.Sou, 7),
				new Tile(TileSuit.Man, 7), new Tile(TileSuit.Man, 8),
				new Tile(TileSuit.Honor, 5), new Tile(TileSuit.Honor, 5),
			]),
			[Seat.West] = new Hand(CreateThirteenFillerTiles()),
			[Seat.North] = new Hand(CreateThirteenFillerTiles()),
		};
		var wall = new Wall(
			liveWall: [new Tile(TileSuit.Sou, 9)],
			deadWall: [new Tile(TileSuit.Honor, 6), new Tile(TileSuit.Honor, 1)]);
		var engine = new MahjongEngine(wall, hands, Seat.West, (discardedTile, Seat.North), riichiStickPot: 1000);
		var scoresBefore = new Dictionary<Seat, int>(engine.Scores);

		engine.CallRon([Seat.East, Seat.South]);

		var eastGain = engine.Scores[Seat.East] - scoresBefore[Seat.East];
		var southGain = engine.Scores[Seat.South] - scoresBefore[Seat.South];
		Assert.Equal(engine.WinningPoints[Seat.East] + 1000, eastGain);
		Assert.Equal(engine.WinningPoints[Seat.South], southGain);
		Assert.Equal(0, engine.RiichiStickPot);
	}

	/// <summary>
	/// パス条件: 積み棒1本ありのロン和了で、WinningPointsに本場分の300点が上乗せされること
	/// （Tanyao=1翻40符→1300点 + 本場300点 = 1600点）。
	/// </summary>
	[Fact]
	public void CallRon_WithOneHonba_AddsHonbaBonusToWinningPoints()
	{
		var discardedTile = new Tile(TileSuit.Pin, 2);
		var hands = new Dictionary<Seat, Hand>
		{
			[Seat.East] = new Hand(CreateThirteenFillerTiles()),
			[Seat.South] = new Hand(
			[
				new Tile(TileSuit.Man, 2), new Tile(TileSuit.Man, 3), new Tile(TileSuit.Man, 4),
				new Tile(TileSuit.Pin, 3), new Tile(TileSuit.Pin, 4), new Tile(TileSuit.Pin, 5),
				new Tile(TileSuit.Sou, 5), new Tile(TileSuit.Sou, 6), new Tile(TileSuit.Sou, 7),
				new Tile(TileSuit.Man, 8), new Tile(TileSuit.Man, 8), new Tile(TileSuit.Man, 8),
				new Tile(TileSuit.Pin, 2),
			]),
			[Seat.West] = new Hand(CreateThirteenFillerTiles()),
			[Seat.North] = new Hand(CreateThirteenFillerTiles()),
		};
		var wall = new Wall(
			liveWall: [new Tile(TileSuit.Sou, 9)],
			deadWall: [new Tile(TileSuit.Honor, 5), new Tile(TileSuit.Honor, 1)]);
		var engine = new MahjongEngine(wall, hands, Seat.South, (discardedTile, Seat.East), honbaCount: 1);

		engine.CallRon(Seat.South);

		Assert.Equal(1, engine.WinningHan[Seat.South]);
		Assert.Equal(40, engine.WinningFu[Seat.South]);
		Assert.Equal(1600, engine.WinningPoints[Seat.South]);
	}

	/// <summary>
	/// パス条件: 暗槓のみ（門前を崩さない）の状態でロン和了した場合、一気通貫が門前の翻数（2翻）で
	/// 計算されること（暗槓は門前を崩さないため）。
	/// </summary>
	[Fact]
	public void CallRon_AfterClosedKanOnly_AppliesMenzenHanToIttsuu()
	{
		List<Tile> eastStartingTiles =
		[
			new Tile(TileSuit.Sou, 2), new Tile(TileSuit.Sou, 2), new Tile(TileSuit.Sou, 2), new Tile(TileSuit.Sou, 2),
			new Tile(TileSuit.Man, 1), new Tile(TileSuit.Man, 2), new Tile(TileSuit.Man, 3),
			new Tile(TileSuit.Man, 4), new Tile(TileSuit.Man, 5), new Tile(TileSuit.Man, 6),
			new Tile(TileSuit.Man, 7), new Tile(TileSuit.Man, 8),
			new Tile(TileSuit.Pin, 9),
		];
		var eastHand = new Hand(eastStartingTiles);
		eastHand.Draw(new Tile(TileSuit.Pin, 9));
		eastHand.ClosedKan(
			new Tile(TileSuit.Sou, 2), new Tile(TileSuit.Sou, 2), new Tile(TileSuit.Sou, 2), new Tile(TileSuit.Sou, 2));
		var hands = new Dictionary<Seat, Hand>
		{
			[Seat.East] = eastHand,
			[Seat.South] = new Hand(CreateThirteenFillerTiles()),
			[Seat.West] = new Hand(CreateThirteenFillerTiles()),
			[Seat.North] = new Hand(CreateThirteenFillerTiles()),
		};
		var wall = new Wall(
			liveWall: [new Tile(TileSuit.Honor, 2)], deadWall: [new Tile(TileSuit.Honor, 1)]);
		var ronTile = new Tile(TileSuit.Man, 9);
		var engine = new MahjongEngine(
			wall, hands, Seat.South, (ronTile, Seat.South), hasAnyCallOccurred: true);

		engine.CallRon(Seat.East);

		Assert.Equal([Yaku.Ittsuu], engine.WinningYaku[Seat.East]);
		Assert.Equal(2, engine.WinningHan[Seat.East]);
	}

	/// <summary>
	/// パス条件: 暗槓のみ（門前を崩さない）の状態でツモ和了した場合、門前清自摸和が付き、
	/// 一気通貫も門前の翻数（2翻）で計算されること（暗槓は門前を崩さないため）。
	/// </summary>
	[Fact]
	public void CallTsumo_AfterClosedKanOnly_AppliesMenzenHanToIttsuu()
	{
		List<Tile> eastStartingTiles =
		[
			new Tile(TileSuit.Sou, 2), new Tile(TileSuit.Sou, 2), new Tile(TileSuit.Sou, 2), new Tile(TileSuit.Sou, 2),
			new Tile(TileSuit.Man, 1), new Tile(TileSuit.Man, 2), new Tile(TileSuit.Man, 3),
			new Tile(TileSuit.Man, 4), new Tile(TileSuit.Man, 5), new Tile(TileSuit.Man, 6),
			new Tile(TileSuit.Man, 7), new Tile(TileSuit.Man, 8),
			new Tile(TileSuit.Pin, 9),
		];
		var eastHand = new Hand(eastStartingTiles);
		eastHand.Draw(new Tile(TileSuit.Pin, 9));
		eastHand.ClosedKan(
			new Tile(TileSuit.Sou, 2), new Tile(TileSuit.Sou, 2), new Tile(TileSuit.Sou, 2), new Tile(TileSuit.Sou, 2));
		var hands = new Dictionary<Seat, Hand>
		{
			[Seat.East] = eastHand,
			[Seat.South] = new Hand(CreateThirteenFillerTiles()),
			[Seat.West] = new Hand(CreateThirteenFillerTiles()),
			[Seat.North] = new Hand(CreateThirteenFillerTiles()),
		};
		var wall = new Wall(
			liveWall: [new Tile(TileSuit.Honor, 2), new Tile(TileSuit.Man, 9)],
			deadWall: [new Tile(TileSuit.Honor, 1)]);
		var engine = new MahjongEngine(wall, hands, Seat.East, lastDiscard: null, hasAnyCallOccurred: true);
		engine.DrawForCurrentPlayer();

		engine.CallTsumo();

		Assert.Contains(Yaku.MenzenTsumo, engine.WinningYaku[Seat.East]);
		Assert.Contains(Yaku.Ittsuu, engine.WinningYaku[Seat.East]);
		Assert.Equal(3, engine.WinningHan[Seat.East]);
	}

	/// <summary>
	/// パス条件: 聴牌1人・ノーテン3人の荒牌流局でSettleExhaustiveDraw()を呼ぶと、
	/// 聴牌者が3000点、ノーテン者が1000点ずつ減ること。
	/// </summary>
	[Fact]
	public void SettleExhaustiveDraw_OneTenpai_AdjustsScoresByThreeThousandAndOneThousand()
	{
		List<Tile> tenpaiTiles =
		[
			new Tile(TileSuit.Man, 2), new Tile(TileSuit.Man, 3), new Tile(TileSuit.Man, 4),
			new Tile(TileSuit.Pin, 3), new Tile(TileSuit.Pin, 4), new Tile(TileSuit.Pin, 5),
			new Tile(TileSuit.Sou, 5), new Tile(TileSuit.Sou, 6), new Tile(TileSuit.Sou, 7),
			new Tile(TileSuit.Man, 8), new Tile(TileSuit.Man, 8), new Tile(TileSuit.Man, 8),
			new Tile(TileSuit.Pin, 2),
		];
		var hands = new Dictionary<Seat, Hand>
		{
			[Seat.East] = new Hand(tenpaiTiles),
			[Seat.South] = new Hand(CreateNotenFillerTiles()),
			[Seat.West] = new Hand(CreateNotenFillerTiles()),
			[Seat.North] = new Hand(CreateNotenFillerTiles()),
		};
		var wall = new Wall(liveWall: [], deadWall: [new Tile(TileSuit.Honor, 1), new Tile(TileSuit.Honor, 1)]);
		var engine = new MahjongEngine(wall, hands, Seat.East, lastDiscard: null);

		engine.SettleExhaustiveDraw();

		Assert.Equal(28000, engine.Scores[Seat.East]);
		Assert.Equal(24000, engine.Scores[Seat.South]);
		Assert.Equal(24000, engine.Scores[Seat.West]);
		Assert.Equal(24000, engine.Scores[Seat.North]);
		Assert.Equal([Seat.East], engine.TenpaiSeats);
	}

	/// <summary>パス条件: 聴牌2人・ノーテン2人の荒牌流局で、それぞれ1500点ずつ授受されること。</summary>
	[Fact]
	public void SettleExhaustiveDraw_TwoTenpai_AdjustsScoresByFifteenHundredEach()
	{
		List<Tile> tenpaiTiles =
		[
			new Tile(TileSuit.Man, 2), new Tile(TileSuit.Man, 3), new Tile(TileSuit.Man, 4),
			new Tile(TileSuit.Pin, 3), new Tile(TileSuit.Pin, 4), new Tile(TileSuit.Pin, 5),
			new Tile(TileSuit.Sou, 5), new Tile(TileSuit.Sou, 6), new Tile(TileSuit.Sou, 7),
			new Tile(TileSuit.Man, 8), new Tile(TileSuit.Man, 8), new Tile(TileSuit.Man, 8),
			new Tile(TileSuit.Pin, 2),
		];
		var hands = new Dictionary<Seat, Hand>
		{
			[Seat.East] = new Hand(tenpaiTiles),
			[Seat.South] = new Hand(tenpaiTiles),
			[Seat.West] = new Hand(CreateNotenFillerTiles()),
			[Seat.North] = new Hand(CreateNotenFillerTiles()),
		};
		var wall = new Wall(liveWall: [], deadWall: [new Tile(TileSuit.Honor, 1), new Tile(TileSuit.Honor, 1)]);
		var engine = new MahjongEngine(wall, hands, Seat.East, lastDiscard: null);

		engine.SettleExhaustiveDraw();

		Assert.Equal(26500, engine.Scores[Seat.East]);
		Assert.Equal(26500, engine.Scores[Seat.South]);
		Assert.Equal(23500, engine.Scores[Seat.West]);
		Assert.Equal(23500, engine.Scores[Seat.North]);
	}

	/// <summary>パス条件: 全員ノーテンの荒牌流局では、SettleExhaustiveDraw()で点数移動が無いこと。</summary>
	[Fact]
	public void SettleExhaustiveDraw_AllNoten_DoesNotChangeScores()
	{
		var hands = new Dictionary<Seat, Hand>
		{
			[Seat.East] = new Hand(CreateNotenFillerTiles()),
			[Seat.South] = new Hand(CreateNotenFillerTiles()),
			[Seat.West] = new Hand(CreateNotenFillerTiles()),
			[Seat.North] = new Hand(CreateNotenFillerTiles()),
		};
		var wall = new Wall(liveWall: [], deadWall: [new Tile(TileSuit.Honor, 1), new Tile(TileSuit.Honor, 1)]);
		var engine = new MahjongEngine(wall, hands, Seat.East, lastDiscard: null);

		engine.SettleExhaustiveDraw();

		Assert.Equal(25000, engine.Scores[Seat.East]);
		Assert.Equal(25000, engine.Scores[Seat.South]);
		Assert.Equal(25000, engine.Scores[Seat.West]);
		Assert.Equal(25000, engine.Scores[Seat.North]);
		Assert.Empty(engine.TenpaiSeats);
	}

	/// <summary>パス条件: 荒牌流局でない状態でSettleExhaustiveDraw()を呼ぶと InvalidOperationException になること。</summary>
	[Fact]
	public void SettleExhaustiveDraw_WhenNotExhaustiveDraw_Throws()
	{
		var engine = MahjongEngine.Start(new Random(1));

		Assert.Throws<InvalidOperationException>(() => engine.SettleExhaustiveDraw());
	}

	/// <summary>パス条件: 荒牌流局（誰も和了しない）の場合、供託がそのまま残ること。</summary>
	[Fact]
	public void SettleExhaustiveDraw_WithRiichiStickPot_DoesNotChangePot()
	{
		var hands = new Dictionary<Seat, Hand>
		{
			[Seat.East] = new Hand(CreateNotenFillerTiles()),
			[Seat.South] = new Hand(CreateNotenFillerTiles()),
			[Seat.West] = new Hand(CreateNotenFillerTiles()),
			[Seat.North] = new Hand(CreateNotenFillerTiles()),
		};
		var wall = new Wall(liveWall: [], deadWall: [new Tile(TileSuit.Honor, 1), new Tile(TileSuit.Honor, 1)]);
		var engine = new MahjongEngine(wall, hands, Seat.East, lastDiscard: null, riichiStickPot: 1000);

		engine.SettleExhaustiveDraw();

		Assert.Equal(1000, engine.RiichiStickPot);
	}

	/// <summary>パス条件: SettleExhaustiveDraw() を呼ぶ前は IsExhaustiveDrawSettled が false、呼んだ後は true になること。</summary>
	[Fact]
	public void IsExhaustiveDrawSettled_BeforeAndAfterSettle_ReflectsState()
	{
		var hands = new Dictionary<Seat, Hand>
		{
			[Seat.East] = new Hand(CreateNotenFillerTiles()),
			[Seat.South] = new Hand(CreateNotenFillerTiles()),
			[Seat.West] = new Hand(CreateNotenFillerTiles()),
			[Seat.North] = new Hand(CreateNotenFillerTiles()),
		};
		var wall = new Wall(liveWall: [], deadWall: [new Tile(TileSuit.Honor, 1), new Tile(TileSuit.Honor, 1)]);
		var engine = new MahjongEngine(wall, hands, Seat.East, lastDiscard: null);

		Assert.False(engine.IsExhaustiveDrawSettled);

		engine.SettleExhaustiveDraw();

		Assert.True(engine.IsExhaustiveDrawSettled);
	}

	/// <summary>パス条件: SettleExhaustiveDraw() を2回呼ぶと InvalidOperationException になること。</summary>
	[Fact]
	public void SettleExhaustiveDraw_CalledTwice_Throws()
	{
		var hands = new Dictionary<Seat, Hand>
		{
			[Seat.East] = new Hand(CreateNotenFillerTiles()),
			[Seat.South] = new Hand(CreateNotenFillerTiles()),
			[Seat.West] = new Hand(CreateNotenFillerTiles()),
			[Seat.North] = new Hand(CreateNotenFillerTiles()),
		};
		var wall = new Wall(liveWall: [], deadWall: [new Tile(TileSuit.Honor, 1), new Tile(TileSuit.Honor, 1)]);
		var engine = new MahjongEngine(wall, hands, Seat.East, lastDiscard: null);
		engine.SettleExhaustiveDraw();

		Assert.Throws<InvalidOperationException>(() => engine.SettleExhaustiveDraw());
	}

	/// <summary>
	/// パス条件: 親が老頭牌・字牌のみを打牌し、鳴かれずに荒牌流局した場合、NagashiManganSeatsに親が含まれ、
	/// 親のツモ満貫相当（親+12000、子各-4000）の点数が授受されること。
	/// </summary>
	[Fact]
	public void SettleExhaustiveDraw_DealerNagashiMangan_AdjustsScoresAsDealerTsumoMangan()
	{
		var eastHand = new Hand(CreateThirteenFillerTiles());
		eastHand.Draw(new Tile(TileSuit.Man, 9));
		eastHand.Discard(new Tile(TileSuit.Man, 9));
		eastHand.Draw(new Tile(TileSuit.Honor, 1));
		eastHand.Discard(new Tile(TileSuit.Honor, 1));
		var hands = new Dictionary<Seat, Hand>
		{
			[Seat.East] = eastHand,
			[Seat.South] = new Hand(CreateNotenFillerTiles()),
			[Seat.West] = new Hand(CreateNotenFillerTiles()),
			[Seat.North] = new Hand(CreateNotenFillerTiles()),
		};
		var wall = new Wall(liveWall: [], deadWall: [new Tile(TileSuit.Honor, 1), new Tile(TileSuit.Honor, 1)]);
		var engine = new MahjongEngine(wall, hands, Seat.East, lastDiscard: null);

		engine.SettleExhaustiveDraw();

		Assert.Equal([Seat.East], engine.NagashiManganSeats);
		Assert.Equal(37000, engine.Scores[Seat.East]);
		Assert.Equal(21000, engine.Scores[Seat.South]);
		Assert.Equal(21000, engine.Scores[Seat.West]);
		Assert.Equal(21000, engine.Scores[Seat.North]);
	}

	/// <summary>
	/// パス条件: 親以外が老頭牌・字牌のみを打牌し、鳴かれずに荒牌流局した場合、NagashiManganSeatsにその座席が
	/// 含まれ、子のツモ満貫相当（達成者+8000、親-4000、他の子-2000ずつ）の点数が授受されること。
	/// </summary>
	[Fact]
	public void SettleExhaustiveDraw_NonDealerNagashiMangan_AdjustsScoresAsNonDealerTsumoMangan()
	{
		var southHand = new Hand(CreateThirteenFillerTiles());
		southHand.Draw(new Tile(TileSuit.Man, 9));
		southHand.Discard(new Tile(TileSuit.Man, 9));
		southHand.Draw(new Tile(TileSuit.Honor, 1));
		southHand.Discard(new Tile(TileSuit.Honor, 1));
		var hands = new Dictionary<Seat, Hand>
		{
			[Seat.East] = new Hand(CreateNotenFillerTiles()),
			[Seat.South] = southHand,
			[Seat.West] = new Hand(CreateNotenFillerTiles()),
			[Seat.North] = new Hand(CreateNotenFillerTiles()),
		};
		var wall = new Wall(liveWall: [], deadWall: [new Tile(TileSuit.Honor, 1), new Tile(TileSuit.Honor, 1)]);
		var engine = new MahjongEngine(wall, hands, Seat.East, lastDiscard: null);

		engine.SettleExhaustiveDraw();

		Assert.Equal([Seat.South], engine.NagashiManganSeats);
		Assert.Equal(33000, engine.Scores[Seat.South]);
		Assert.Equal(21000, engine.Scores[Seat.East]);
		Assert.Equal(23000, engine.Scores[Seat.West]);
		Assert.Equal(23000, engine.Scores[Seat.North]);
	}

	/// <summary>パス条件: 打牌に老頭牌・字牌以外が含まれる場合、流し満貫にならないこと（通常の聴牌払いになる）。</summary>
	[Fact]
	public void SettleExhaustiveDraw_DiscardsContainSimpleTile_DoesNotSetNagashiMangan()
	{
		var eastHand = new Hand(CreateThirteenFillerTiles());
		eastHand.Draw(new Tile(TileSuit.Man, 9));
		eastHand.Discard(new Tile(TileSuit.Man, 9));
		eastHand.Draw(new Tile(TileSuit.Man, 5));
		eastHand.Discard(new Tile(TileSuit.Man, 5));
		var hands = new Dictionary<Seat, Hand>
		{
			[Seat.East] = eastHand,
			[Seat.South] = new Hand(CreateNotenFillerTiles()),
			[Seat.West] = new Hand(CreateNotenFillerTiles()),
			[Seat.North] = new Hand(CreateNotenFillerTiles()),
		};
		var wall = new Wall(liveWall: [], deadWall: [new Tile(TileSuit.Honor, 1), new Tile(TileSuit.Honor, 1)]);
		var engine = new MahjongEngine(wall, hands, Seat.East, lastDiscard: null);

		engine.SettleExhaustiveDraw();

		Assert.Empty(engine.NagashiManganSeats);
	}

	/// <summary>パス条件: 老頭牌・字牌のみの打牌でも、いずれかが鳴かれていた場合は流し満貫にならないこと。</summary>
	[Fact]
	public void SettleExhaustiveDraw_DiscardWasCalled_DoesNotSetNagashiMangan()
	{
		var eastHand = new Hand(CreateThirteenFillerTiles());
		eastHand.Draw(new Tile(TileSuit.Man, 9));
		eastHand.Discard(new Tile(TileSuit.Man, 9));
		eastHand.Draw(new Tile(TileSuit.Honor, 1));
		eastHand.Discard(new Tile(TileSuit.Honor, 1));
		var hands = new Dictionary<Seat, Hand>
		{
			[Seat.East] = eastHand,
			[Seat.South] = new Hand(CreateNotenFillerTiles()),
			[Seat.West] = new Hand(CreateNotenFillerTiles()),
			[Seat.North] = new Hand(CreateNotenFillerTiles()),
		};
		var wall = new Wall(liveWall: [], deadWall: [new Tile(TileSuit.Honor, 1), new Tile(TileSuit.Honor, 1)]);
		var engine = new MahjongEngine(
			wall, hands, Seat.East, lastDiscard: null, seatsWithCalledDiscard: [Seat.East]);

		engine.SettleExhaustiveDraw();

		Assert.Empty(engine.NagashiManganSeats);
	}

	/// <summary>パス条件: 鳴きなしで全員の第一打が同じ風牌の場合、IsSuufonRendaDraw が true になること。</summary>
	[Fact]
	public void Discard_AllFourSeatsDiscardSameWindWithNoCalls_SetsSuufonRendaDraw()
	{
		var eastWind = new Tile(TileSuit.Honor, 1);
		var hands = new Dictionary<Seat, Hand>
		{
			[Seat.East] = CreateHandReadyToDiscardTile(eastWind),
			[Seat.South] = CreateHandReadyToDiscardTile(eastWind),
			[Seat.West] = CreateHandReadyToDiscardTile(eastWind),
			[Seat.North] = CreateHandReadyToDiscardTile(eastWind),
		};
		var engine = new MahjongEngine(Wall.CreateShuffled(new Random(1)), hands, Seat.East, lastDiscard: null);

		engine.Discard(eastWind);
		engine.Discard(eastWind);
		engine.Discard(eastWind);
		engine.Discard(eastWind);

		Assert.True(engine.IsSuufonRendaDraw);
	}

	/// <summary>パス条件: 第一打の風牌が1人でも異なる場合、IsSuufonRendaDraw が false のままであること。</summary>
	[Fact]
	public void Discard_OneSeatDiscardsDifferentWind_DoesNotSetSuufonRendaDraw()
	{
		var eastWind = new Tile(TileSuit.Honor, 1);
		var southWind = new Tile(TileSuit.Honor, 2);
		var hands = new Dictionary<Seat, Hand>
		{
			[Seat.East] = CreateHandReadyToDiscardTile(eastWind),
			[Seat.South] = CreateHandReadyToDiscardTile(eastWind),
			[Seat.West] = CreateHandReadyToDiscardTile(eastWind),
			[Seat.North] = CreateHandReadyToDiscardTile(southWind),
		};
		var engine = new MahjongEngine(Wall.CreateShuffled(new Random(1)), hands, Seat.East, lastDiscard: null);

		engine.Discard(eastWind);
		engine.Discard(eastWind);
		engine.Discard(eastWind);
		engine.Discard(southWind);

		Assert.False(engine.IsSuufonRendaDraw);
	}

	/// <summary>パス条件: 鳴きが発生済みの場合、第一打が同じ風牌でも IsSuufonRendaDraw が false のままであること。</summary>
	[Fact]
	public void Discard_AllFourSeatsDiscardSameWindAfterCallOccurred_DoesNotSetSuufonRendaDraw()
	{
		var eastWind = new Tile(TileSuit.Honor, 1);
		var hands = new Dictionary<Seat, Hand>
		{
			[Seat.East] = CreateHandReadyToDiscardTile(eastWind),
			[Seat.South] = CreateHandReadyToDiscardTile(eastWind),
			[Seat.West] = CreateHandReadyToDiscardTile(eastWind),
			[Seat.North] = CreateHandReadyToDiscardTile(eastWind),
		};
		var engine = new MahjongEngine(
			Wall.CreateShuffled(new Random(1)), hands, Seat.East, lastDiscard: null, hasAnyCallOccurred: true);

		engine.Discard(eastWind);
		engine.Discard(eastWind);
		engine.Discard(eastWind);
		engine.Discard(eastWind);

		Assert.False(engine.IsSuufonRendaDraw);
	}

	/// <summary>パス条件: 4人全員がリーチした場合、IsSuuchaRiichiDraw が true になること。</summary>
	[Fact]
	public void Riichi_AllFourSeatsDeclareRiichi_SetsSuuchaRiichiDraw()
	{
		var hands = new Dictionary<Seat, Hand>
		{
			[Seat.East] = CreateTenpaiHandReadyToRiichi(),
			[Seat.South] = CreateTenpaiHandReadyToRiichi(),
			[Seat.West] = CreateTenpaiHandReadyToRiichi(),
			[Seat.North] = CreateTenpaiHandReadyToRiichi(),
		};
		var engine = new MahjongEngine(Wall.CreateShuffled(new Random(1)), hands, Seat.East, lastDiscard: null);
		var riichiTile = new Tile(TileSuit.Honor, 7);

		engine.Riichi(riichiTile);
		engine.Riichi(riichiTile);
		engine.Riichi(riichiTile);
		engine.Riichi(riichiTile);

		Assert.True(engine.IsSuuchaRiichiDraw);
	}

	/// <summary>パス条件: 3人のみリーチの場合、IsSuuchaRiichiDraw が false のままであること。</summary>
	[Fact]
	public void Riichi_OnlyThreeSeatsDeclareRiichi_DoesNotSetSuuchaRiichiDraw()
	{
		var hands = new Dictionary<Seat, Hand>
		{
			[Seat.East] = CreateTenpaiHandReadyToRiichi(),
			[Seat.South] = CreateTenpaiHandReadyToRiichi(),
			[Seat.West] = CreateTenpaiHandReadyToRiichi(),
			[Seat.North] = new Hand(CreateNotenFillerTiles()),
		};
		var engine = new MahjongEngine(Wall.CreateShuffled(new Random(1)), hands, Seat.East, lastDiscard: null);
		var riichiTile = new Tile(TileSuit.Honor, 7);

		engine.Riichi(riichiTile);
		engine.Riichi(riichiTile);
		engine.Riichi(riichiTile);

		Assert.False(engine.IsSuuchaRiichiDraw);
	}

	/// <summary>
	/// パス条件: 第一巡・鳴きなしで老頭牌・字牌が9種類以上の手牌で CallKyuushuKyuuhai() を呼ぶと
	/// IsKyuushuKyuuhaiDraw が true になること。
	/// </summary>
	[Fact]
	public void CallKyuushuKyuuhai_NineOrMoreYaochuuKinds_SetsKyuushuKyuuhaiDraw()
	{
		List<Tile> tiles =
		[
			new Tile(TileSuit.Man, 1), new Tile(TileSuit.Man, 9),
			new Tile(TileSuit.Pin, 1), new Tile(TileSuit.Pin, 9),
			new Tile(TileSuit.Sou, 1), new Tile(TileSuit.Sou, 9),
			new Tile(TileSuit.Honor, 1), new Tile(TileSuit.Honor, 2), new Tile(TileSuit.Honor, 3),
			new Tile(TileSuit.Honor, 4), new Tile(TileSuit.Honor, 5), new Tile(TileSuit.Honor, 6),
			new Tile(TileSuit.Honor, 7),
		];
		var eastHand = new Hand(tiles);
		eastHand.Draw(new Tile(TileSuit.Man, 5));
		var hands = new Dictionary<Seat, Hand>
		{
			[Seat.East] = eastHand,
			[Seat.South] = new Hand(CreateThirteenFillerTiles()),
			[Seat.West] = new Hand(CreateThirteenFillerTiles()),
			[Seat.North] = new Hand(CreateThirteenFillerTiles()),
		};
		var engine = new MahjongEngine(Wall.CreateShuffled(new Random(1)), hands, Seat.East, lastDiscard: null);

		engine.CallKyuushuKyuuhai();

		Assert.True(engine.IsKyuushuKyuuhaiDraw);
	}

	/// <summary>パス条件: 老頭牌・字牌が9種類未満の場合、CallKyuushuKyuuhai() は InvalidOperationException になること。</summary>
	[Fact]
	public void CallKyuushuKyuuhai_FewerThanNineYaochuuKinds_Throws()
	{
		var eastHand = new Hand(CreateThirteenFillerTiles());
		eastHand.Draw(new Tile(TileSuit.Man, 5));
		var hands = new Dictionary<Seat, Hand>
		{
			[Seat.East] = eastHand,
			[Seat.South] = new Hand(CreateThirteenFillerTiles()),
			[Seat.West] = new Hand(CreateThirteenFillerTiles()),
			[Seat.North] = new Hand(CreateThirteenFillerTiles()),
		};
		var engine = new MahjongEngine(Wall.CreateShuffled(new Random(1)), hands, Seat.East, lastDiscard: null);

		Assert.Throws<InvalidOperationException>(() => engine.CallKyuushuKyuuhai());
	}

	/// <summary>
	/// パス条件: 鳴きが発生済みの場合、老頭牌・字牌が9種類以上でも CallKyuushuKyuuhai() は
	/// InvalidOperationException になること。
	/// </summary>
	[Fact]
	public void CallKyuushuKyuuhai_AfterCallOccurred_Throws()
	{
		List<Tile> tiles =
		[
			new Tile(TileSuit.Man, 1), new Tile(TileSuit.Man, 9),
			new Tile(TileSuit.Pin, 1), new Tile(TileSuit.Pin, 9),
			new Tile(TileSuit.Sou, 1), new Tile(TileSuit.Sou, 9),
			new Tile(TileSuit.Honor, 1), new Tile(TileSuit.Honor, 2), new Tile(TileSuit.Honor, 3),
			new Tile(TileSuit.Honor, 4), new Tile(TileSuit.Honor, 5), new Tile(TileSuit.Honor, 6),
			new Tile(TileSuit.Honor, 7),
		];
		var eastHand = new Hand(tiles);
		eastHand.Draw(new Tile(TileSuit.Man, 5));
		var hands = new Dictionary<Seat, Hand>
		{
			[Seat.East] = eastHand,
			[Seat.South] = new Hand(CreateThirteenFillerTiles()),
			[Seat.West] = new Hand(CreateThirteenFillerTiles()),
			[Seat.North] = new Hand(CreateThirteenFillerTiles()),
		};
		var engine = new MahjongEngine(
			Wall.CreateShuffled(new Random(1)), hands, Seat.East, lastDiscard: null, hasAnyCallOccurred: true);

		Assert.Throws<InvalidOperationException>(() => engine.CallKyuushuKyuuhai());
	}

	/// <summary>パス条件: 4本のカンが2人以上にまたがって成立した場合、IsSuukaikanDraw が true になること。</summary>
	[Fact]
	public void CallClosedKan_FourKansAcrossMultipleSeats_SetsSuukaikanDraw()
	{
		var hands = new Dictionary<Seat, Hand>
		{
			[Seat.East] = CreateHandReadyToAnkan(new Tile(TileSuit.Sou, 1)),
			[Seat.South] = CreateHandReadyToAnkan(new Tile(TileSuit.Sou, 2)),
			[Seat.West] = CreateHandReadyToAnkan(new Tile(TileSuit.Sou, 3)),
			[Seat.North] = CreateHandReadyToAnkan(new Tile(TileSuit.Sou, 4)),
		};
		var engine = new MahjongEngine(Wall.CreateShuffled(new Random(1)), hands, Seat.East, lastDiscard: null);

		engine.CallClosedKan(
			new Tile(TileSuit.Sou, 1), new Tile(TileSuit.Sou, 1), new Tile(TileSuit.Sou, 1), new Tile(TileSuit.Sou, 1));
		engine.Discard(engine.Hands[Seat.East].ConcealedTiles[^1]);
		engine.CallClosedKan(
			new Tile(TileSuit.Sou, 2), new Tile(TileSuit.Sou, 2), new Tile(TileSuit.Sou, 2), new Tile(TileSuit.Sou, 2));
		engine.Discard(engine.Hands[Seat.South].ConcealedTiles[^1]);
		engine.CallClosedKan(
			new Tile(TileSuit.Sou, 3), new Tile(TileSuit.Sou, 3), new Tile(TileSuit.Sou, 3), new Tile(TileSuit.Sou, 3));
		engine.Discard(engine.Hands[Seat.West].ConcealedTiles[^1]);
		engine.CallClosedKan(
			new Tile(TileSuit.Sou, 4), new Tile(TileSuit.Sou, 4), new Tile(TileSuit.Sou, 4), new Tile(TileSuit.Sou, 4));

		Assert.True(engine.IsSuukaikanDraw);
	}

	/// <summary>パス条件: 4本のカンが1人による場合、IsSuukaikanDraw が false のままであること（続行）。</summary>
	[Fact]
	public void CallClosedKan_FourKansBySingleSeat_DoesNotSetSuukaikanDraw()
	{
		List<Tile> startingTiles =
		[
			new Tile(TileSuit.Sou, 1), new Tile(TileSuit.Sou, 1), new Tile(TileSuit.Sou, 1),
			new Tile(TileSuit.Sou, 2), new Tile(TileSuit.Sou, 2), new Tile(TileSuit.Sou, 2),
			new Tile(TileSuit.Sou, 3), new Tile(TileSuit.Sou, 3), new Tile(TileSuit.Sou, 3),
			new Tile(TileSuit.Pin, 1), new Tile(TileSuit.Pin, 1), new Tile(TileSuit.Pin, 1),
			new Tile(TileSuit.Man, 9),
		];
		var eastHand = new Hand(startingTiles);
		eastHand.Draw(new Tile(TileSuit.Sou, 1));
		var hands = new Dictionary<Seat, Hand>
		{
			[Seat.East] = eastHand,
			[Seat.South] = new Hand(CreateThirteenFillerTiles()),
			[Seat.West] = new Hand(CreateThirteenFillerTiles()),
			[Seat.North] = new Hand(CreateThirteenFillerTiles()),
		};
		var wall = new Wall(
			liveWall:
			[
				new Tile(TileSuit.Sou, 8), new Tile(TileSuit.Sou, 9),
				new Tile(TileSuit.Pin, 1), new Tile(TileSuit.Sou, 3),
			],
			deadWall: [new Tile(TileSuit.Man, 8), new Tile(TileSuit.Sou, 2)]);
		var engine = new MahjongEngine(wall, hands, Seat.East, lastDiscard: null);

		engine.CallClosedKan(
			new Tile(TileSuit.Sou, 1), new Tile(TileSuit.Sou, 1), new Tile(TileSuit.Sou, 1), new Tile(TileSuit.Sou, 1));
		engine.CallClosedKan(
			new Tile(TileSuit.Sou, 2), new Tile(TileSuit.Sou, 2), new Tile(TileSuit.Sou, 2), new Tile(TileSuit.Sou, 2));
		engine.CallClosedKan(
			new Tile(TileSuit.Sou, 3), new Tile(TileSuit.Sou, 3), new Tile(TileSuit.Sou, 3), new Tile(TileSuit.Sou, 3));
		engine.CallClosedKan(
			new Tile(TileSuit.Pin, 1), new Tile(TileSuit.Pin, 1), new Tile(TileSuit.Pin, 1), new Tile(TileSuit.Pin, 1));

		Assert.False(engine.IsSuukaikanDraw);
	}

	/// <summary>パス条件: 四風連打・四家立直・九種九牌・四槓散了のいずれかが成立した場合、IsMidHandDraw が true になること。</summary>
	[Fact]
	public void IsMidHandDraw_WhenSuufonRendaDrawIsSet_ReturnsTrue()
	{
		var eastWind = new Tile(TileSuit.Honor, 1);
		var hands = new Dictionary<Seat, Hand>
		{
			[Seat.East] = CreateHandReadyToDiscardTile(eastWind),
			[Seat.South] = CreateHandReadyToDiscardTile(eastWind),
			[Seat.West] = CreateHandReadyToDiscardTile(eastWind),
			[Seat.North] = CreateHandReadyToDiscardTile(eastWind),
		};
		var engine = new MahjongEngine(Wall.CreateShuffled(new Random(1)), hands, Seat.East, lastDiscard: null);

		engine.Discard(eastWind);
		engine.Discard(eastWind);
		engine.Discard(eastWind);
		engine.Discard(eastWind);

		Assert.True(engine.IsMidHandDraw);
	}

	/// <summary>パス条件: 打牌すると聴牌を維持する牌がある場合、CanRiichi() が true を返すこと。</summary>
	[Fact]
	public void CanRiichi_DiscardLeavesTenpai_ReturnsTrue()
	{
		var eastHand = CreateTenpaiHandReadyToRiichi();
		var hands = new Dictionary<Seat, Hand>
		{
			[Seat.East] = eastHand,
			[Seat.South] = new Hand(CreateThirteenFillerTiles()),
			[Seat.West] = new Hand(CreateThirteenFillerTiles()),
			[Seat.North] = new Hand(CreateThirteenFillerTiles()),
		};
		var engine = new MahjongEngine(Wall.CreateShuffled(new Random(1)), hands, Seat.East, lastDiscard: null);

		Assert.True(engine.CanRiichi());
	}

	/// <summary>パス条件: 現在の手番の手牌が和了形の場合、CanTsumo() が true を返すこと。</summary>
	[Fact]
	public void CanTsumo_HandIsComplete_ReturnsTrue()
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
		eastHand.Draw(new Tile(TileSuit.Man, 9));
		var hands = new Dictionary<Seat, Hand>
		{
			[Seat.East] = eastHand,
			[Seat.South] = new Hand(CreateThirteenFillerTiles()),
			[Seat.West] = new Hand(CreateThirteenFillerTiles()),
			[Seat.North] = new Hand(CreateThirteenFillerTiles()),
		};
		var engine = new MahjongEngine(Wall.CreateShuffled(new Random(1)), hands, Seat.East, lastDiscard: null);

		Assert.True(engine.CanTsumo());
	}

	/// <summary>パス条件: 現在の手番の手牌が和了形でない場合、CanTsumo() が false を返すこと。</summary>
	[Fact]
	public void CanTsumo_HandIsNotComplete_ReturnsFalse()
	{
		var eastHand = new Hand(CreateThirteenFillerTiles());
		eastHand.Draw(new Tile(TileSuit.Sou, 9));
		var hands = new Dictionary<Seat, Hand>
		{
			[Seat.East] = eastHand,
			[Seat.South] = new Hand(CreateThirteenFillerTiles()),
			[Seat.West] = new Hand(CreateThirteenFillerTiles()),
			[Seat.North] = new Hand(CreateThirteenFillerTiles()),
		};
		var engine = new MahjongEngine(Wall.CreateShuffled(new Random(1)), hands, Seat.East, lastDiscard: null);

		Assert.False(engine.CanTsumo());
	}

	/// <summary>パス条件: 現在の手番が暗槓可能な牌を持つ場合、CanClosedKan() が true を返すこと。</summary>
	[Fact]
	public void CanClosedKan_HasFourOfKind_ReturnsTrue()
	{
		var ankanTile = new Tile(TileSuit.Sou, 1);
		var hands = new Dictionary<Seat, Hand>
		{
			[Seat.East] = CreateHandReadyToAnkan(ankanTile),
			[Seat.South] = new Hand(CreateThirteenFillerTiles()),
			[Seat.West] = new Hand(CreateThirteenFillerTiles()),
			[Seat.North] = new Hand(CreateThirteenFillerTiles()),
		};
		var engine = new MahjongEngine(Wall.CreateShuffled(new Random(1)), hands, Seat.East, lastDiscard: null);

		Assert.True(engine.CanClosedKan());
	}

	/// <summary>パス条件: 現在の手番が加槓可能な牌を持つ場合、CanAddedKan() が true を返すこと。</summary>
	[Fact]
	public void CanAddedKan_HasMatchingPonTile_ReturnsTrue()
	{
		var ponTile = new Tile(TileSuit.Pin, 1);
		List<Tile> startingTiles =
		[
			ponTile, ponTile,
			new Tile(TileSuit.Man, 1), new Tile(TileSuit.Man, 2), new Tile(TileSuit.Man, 3),
			new Tile(TileSuit.Man, 4), new Tile(TileSuit.Man, 5), new Tile(TileSuit.Man, 6),
			new Tile(TileSuit.Man, 7), new Tile(TileSuit.Man, 8), new Tile(TileSuit.Man, 9),
			new Tile(TileSuit.Pin, 3), new Tile(TileSuit.Pin, 4),
		];
		var eastHand = new Hand(startingTiles);
		eastHand.Pon(ponTile, ponTile, ponTile);
		eastHand.Discard(new Tile(TileSuit.Pin, 4));
		eastHand.Draw(ponTile);
		var hands = new Dictionary<Seat, Hand>
		{
			[Seat.East] = eastHand,
			[Seat.South] = new Hand(CreateThirteenFillerTiles()),
			[Seat.West] = new Hand(CreateThirteenFillerTiles()),
			[Seat.North] = new Hand(CreateThirteenFillerTiles()),
		};
		var engine = new MahjongEngine(Wall.CreateShuffled(new Random(1)), hands, Seat.East, lastDiscard: null);

		Assert.True(engine.CanAddedKan());
	}

	/// <summary>パス条件: 第一巡・鳴きなしで幺九牌が9種類以上の場合、CanKyuushuKyuuhai() が true を返すこと。</summary>
	[Fact]
	public void CanKyuushuKyuuhai_NineOrMoreYaochuuKinds_ReturnsTrue()
	{
		List<Tile> tiles =
		[
			new Tile(TileSuit.Man, 1), new Tile(TileSuit.Man, 9),
			new Tile(TileSuit.Pin, 1), new Tile(TileSuit.Pin, 9),
			new Tile(TileSuit.Sou, 1), new Tile(TileSuit.Sou, 9),
			new Tile(TileSuit.Honor, 1), new Tile(TileSuit.Honor, 2), new Tile(TileSuit.Honor, 3),
			new Tile(TileSuit.Honor, 4), new Tile(TileSuit.Honor, 5), new Tile(TileSuit.Honor, 6),
			new Tile(TileSuit.Honor, 7),
		];
		var eastHand = new Hand(tiles);
		eastHand.Draw(new Tile(TileSuit.Man, 5));
		var hands = new Dictionary<Seat, Hand>
		{
			[Seat.East] = eastHand,
			[Seat.South] = new Hand(CreateThirteenFillerTiles()),
			[Seat.West] = new Hand(CreateThirteenFillerTiles()),
			[Seat.North] = new Hand(CreateThirteenFillerTiles()),
		};
		var engine = new MahjongEngine(Wall.CreateShuffled(new Random(1)), hands, Seat.East, lastDiscard: null);

		Assert.True(engine.CanKyuushuKyuuhai());
	}

	/// <summary>パス条件: 幺九牌が9種類未満の場合、CanKyuushuKyuuhai() が false を返すこと。</summary>
	[Fact]
	public void CanKyuushuKyuuhai_FewerThanNineYaochuuKinds_ReturnsFalse()
	{
		var eastHand = new Hand(CreateThirteenFillerTiles());
		eastHand.Draw(new Tile(TileSuit.Man, 5));
		var hands = new Dictionary<Seat, Hand>
		{
			[Seat.East] = eastHand,
			[Seat.South] = new Hand(CreateThirteenFillerTiles()),
			[Seat.West] = new Hand(CreateThirteenFillerTiles()),
			[Seat.North] = new Hand(CreateThirteenFillerTiles()),
		};
		var engine = new MahjongEngine(Wall.CreateShuffled(new Random(1)), hands, Seat.East, lastDiscard: null);

		Assert.False(engine.CanKyuushuKyuuhai());
	}

	/// <summary>パス条件: callerが直前の捨て牌と同じ種類を2枚持つ場合、CanPon(caller) が true を返すこと。</summary>
	[Fact]
	public void CanPon_CallerHasTwoMatchingTiles_ReturnsTrue()
	{
		var discardedTile = new Tile(TileSuit.Pin, 9);
		var hands = new Dictionary<Seat, Hand>
		{
			[Seat.East] = new Hand(CreateThirteenFillerTiles()),
			[Seat.South] = new Hand(
			[
				discardedTile, discardedTile,
				new Tile(TileSuit.Man, 1), new Tile(TileSuit.Man, 2), new Tile(TileSuit.Man, 3),
				new Tile(TileSuit.Man, 4), new Tile(TileSuit.Man, 5), new Tile(TileSuit.Man, 6),
				new Tile(TileSuit.Man, 7), new Tile(TileSuit.Man, 8), new Tile(TileSuit.Man, 9),
				new Tile(TileSuit.Pin, 1), new Tile(TileSuit.Pin, 2),
			]),
			[Seat.West] = new Hand(CreateThirteenFillerTiles()),
			[Seat.North] = new Hand(CreateThirteenFillerTiles()),
		};
		var engine = new MahjongEngine(
			Wall.CreateShuffled(new Random(1)), hands, Seat.South, (discardedTile, Seat.East));

		Assert.True(engine.CanPon(Seat.South));
	}

	/// <summary>パス条件: 直前の捨て牌が無い場合、CanPon(caller) が false を返すこと（例外にならないこと）。</summary>
	[Fact]
	public void CanPon_WithoutLastDiscard_ReturnsFalse()
	{
		var engine = MahjongEngine.Start(new Random(1));
		engine.DrawForCurrentPlayer();

		Assert.False(engine.CanPon(Seat.South));
	}

	/// <summary>パス条件: 自分自身の捨て牌の場合、CanPon(caller) が false を返すこと。</summary>
	[Fact]
	public void CanPon_ForSelfDiscard_ReturnsFalse()
	{
		var discardedTile = new Tile(TileSuit.Pin, 9);
		var hands = new Dictionary<Seat, Hand>
		{
			[Seat.East] = new Hand(
			[
				discardedTile, discardedTile,
				new Tile(TileSuit.Man, 1), new Tile(TileSuit.Man, 2), new Tile(TileSuit.Man, 3),
				new Tile(TileSuit.Man, 4), new Tile(TileSuit.Man, 5), new Tile(TileSuit.Man, 6),
				new Tile(TileSuit.Man, 7), new Tile(TileSuit.Man, 8), new Tile(TileSuit.Man, 9),
				new Tile(TileSuit.Pin, 1), new Tile(TileSuit.Pin, 2),
			]),
			[Seat.South] = new Hand(CreateThirteenFillerTiles()),
			[Seat.West] = new Hand(CreateThirteenFillerTiles()),
			[Seat.North] = new Hand(CreateThirteenFillerTiles()),
		};
		var engine = new MahjongEngine(
			Wall.CreateShuffled(new Random(1)), hands, Seat.South, (discardedTile, Seat.East));

		Assert.False(engine.CanPon(Seat.East));
	}

	/// <summary>パス条件: 上家の捨て牌に対し、有効な順子の組み合わせがある場合、CanChi(caller) が true を返すこと。</summary>
	[Fact]
	public void CanChi_ValidSequenceExists_ReturnsTrue()
	{
		var discardedTile = new Tile(TileSuit.Sou, 1);
		var hands = new Dictionary<Seat, Hand>
		{
			[Seat.East] = new Hand(CreateThirteenFillerTiles()),
			[Seat.South] = new Hand(
			[
				new Tile(TileSuit.Sou, 2), new Tile(TileSuit.Sou, 3),
				new Tile(TileSuit.Man, 1), new Tile(TileSuit.Man, 2), new Tile(TileSuit.Man, 3),
				new Tile(TileSuit.Man, 4), new Tile(TileSuit.Man, 5), new Tile(TileSuit.Man, 6),
				new Tile(TileSuit.Man, 7), new Tile(TileSuit.Man, 8), new Tile(TileSuit.Man, 9),
				new Tile(TileSuit.Pin, 1), new Tile(TileSuit.Pin, 2),
			]),
			[Seat.West] = new Hand(CreateThirteenFillerTiles()),
			[Seat.North] = new Hand(CreateThirteenFillerTiles()),
		};
		var engine = new MahjongEngine(
			Wall.CreateShuffled(new Random(1)), hands, Seat.South, (discardedTile, Seat.East));

		Assert.True(engine.CanChi(Seat.South));
	}

	/// <summary>パス条件: 上家（打牌者の下家）以外の場合、CanChi(caller) が false を返すこと。</summary>
	[Fact]
	public void CanChi_NotNextSeat_ReturnsFalse()
	{
		var discardedTile = new Tile(TileSuit.Sou, 1);
		var hands = new Dictionary<Seat, Hand>
		{
			[Seat.East] = new Hand(CreateThirteenFillerTiles()),
			[Seat.South] = new Hand(CreateThirteenFillerTiles()),
			[Seat.West] = new Hand(
			[
				new Tile(TileSuit.Sou, 2), new Tile(TileSuit.Sou, 3),
				new Tile(TileSuit.Man, 1), new Tile(TileSuit.Man, 2), new Tile(TileSuit.Man, 3),
				new Tile(TileSuit.Man, 4), new Tile(TileSuit.Man, 5), new Tile(TileSuit.Man, 6),
				new Tile(TileSuit.Man, 7), new Tile(TileSuit.Man, 8), new Tile(TileSuit.Man, 9),
				new Tile(TileSuit.Pin, 1), new Tile(TileSuit.Pin, 2),
			]),
			[Seat.North] = new Hand(CreateThirteenFillerTiles()),
		};
		var engine = new MahjongEngine(
			Wall.CreateShuffled(new Random(1)), hands, Seat.South, (discardedTile, Seat.East));

		Assert.False(engine.CanChi(Seat.West));
	}

	/// <summary>
	/// パス条件: 低め・中め・高めの3パターン全てに該当する組み合わせが手牌にある場合、
	/// GetChiCandidates(caller) が3件の組み合わせを全て返すこと。
	/// </summary>
	[Fact]
	public void GetChiCandidates_AllThreePatternsExist_ReturnsAllThreeCandidates()
	{
		var discardedTile = new Tile(TileSuit.Sou, 5);
		var hands = new Dictionary<Seat, Hand>
		{
			[Seat.East] = new Hand(CreateThirteenFillerTiles()),
			[Seat.South] = new Hand(
			[
				new Tile(TileSuit.Sou, 3), new Tile(TileSuit.Sou, 4),
				new Tile(TileSuit.Sou, 6), new Tile(TileSuit.Sou, 7),
				new Tile(TileSuit.Man, 1), new Tile(TileSuit.Man, 2), new Tile(TileSuit.Man, 3),
				new Tile(TileSuit.Man, 4), new Tile(TileSuit.Man, 5), new Tile(TileSuit.Man, 6),
				new Tile(TileSuit.Man, 7), new Tile(TileSuit.Man, 8), new Tile(TileSuit.Man, 9),
			]),
			[Seat.West] = new Hand(CreateThirteenFillerTiles()),
			[Seat.North] = new Hand(CreateThirteenFillerTiles()),
		};
		var engine = new MahjongEngine(
			Wall.CreateShuffled(new Random(1)), hands, Seat.South, (discardedTile, Seat.East));

		var candidates = engine.GetChiCandidates(Seat.South);

		Assert.Equal(3, candidates.Count);
		Assert.Contains((new Tile(TileSuit.Sou, 3), new Tile(TileSuit.Sou, 4)), candidates);
		Assert.Contains((new Tile(TileSuit.Sou, 4), new Tile(TileSuit.Sou, 6)), candidates);
		Assert.Contains((new Tile(TileSuit.Sou, 6), new Tile(TileSuit.Sou, 7)), candidates);
	}

	/// <summary>パス条件: チーできる条件を満たさない場合、GetChiCandidates(caller) が空を返すこと。</summary>
	[Fact]
	public void GetChiCandidates_NotNextSeat_ReturnsEmpty()
	{
		var discardedTile = new Tile(TileSuit.Sou, 1);
		var hands = new Dictionary<Seat, Hand>
		{
			[Seat.East] = new Hand(CreateThirteenFillerTiles()),
			[Seat.South] = new Hand(CreateThirteenFillerTiles()),
			[Seat.West] = new Hand(
			[
				new Tile(TileSuit.Sou, 2), new Tile(TileSuit.Sou, 3),
				new Tile(TileSuit.Man, 1), new Tile(TileSuit.Man, 2), new Tile(TileSuit.Man, 3),
				new Tile(TileSuit.Man, 4), new Tile(TileSuit.Man, 5), new Tile(TileSuit.Man, 6),
				new Tile(TileSuit.Man, 7), new Tile(TileSuit.Man, 8), new Tile(TileSuit.Man, 9),
				new Tile(TileSuit.Pin, 1), new Tile(TileSuit.Pin, 2),
			]),
			[Seat.North] = new Hand(CreateThirteenFillerTiles()),
		};
		var engine = new MahjongEngine(
			Wall.CreateShuffled(new Random(1)), hands, Seat.South, (discardedTile, Seat.East));

		Assert.Empty(engine.GetChiCandidates(Seat.West));
	}

	/// <summary>パス条件: 手牌の赤ドラがチー候補に含まれる場合、赤ドラの実インスタンス（IsRedFive=true）が返ること。</summary>
	[Fact]
	public void GetChiCandidates_RedFiveInHand_ReturnsRedFiveInstance()
	{
		var discardedTile = new Tile(TileSuit.Sou, 3);
		var redFive = new Tile(TileSuit.Sou, 5, isRedFive: true);
		var hands = new Dictionary<Seat, Hand>
		{
			[Seat.East] = new Hand(CreateThirteenFillerTiles()),
			[Seat.South] = new Hand(
			[
				new Tile(TileSuit.Sou, 4), redFive,
				new Tile(TileSuit.Man, 1), new Tile(TileSuit.Man, 2), new Tile(TileSuit.Man, 3),
				new Tile(TileSuit.Man, 4), new Tile(TileSuit.Man, 5), new Tile(TileSuit.Man, 6),
				new Tile(TileSuit.Man, 7), new Tile(TileSuit.Man, 8), new Tile(TileSuit.Man, 9),
				new Tile(TileSuit.Pin, 1), new Tile(TileSuit.Pin, 2),
			]),
			[Seat.West] = new Hand(CreateThirteenFillerTiles()),
			[Seat.North] = new Hand(CreateThirteenFillerTiles()),
		};
		var engine = new MahjongEngine(
			Wall.CreateShuffled(new Random(1)), hands, Seat.South, (discardedTile, Seat.East));

		var candidates = engine.GetChiCandidates(Seat.South);

		Assert.Contains((new Tile(TileSuit.Sou, 4), redFive), candidates);
	}

	/// <summary>パス条件: callerが直前の捨て牌と同じ種類を3枚持つ場合、CanOpenKan(caller) が true を返すこと。</summary>
	[Fact]
	public void CanOpenKan_CallerHasThreeMatchingTiles_ReturnsTrue()
	{
		var discardedTile = new Tile(TileSuit.Pin, 1);
		var hands = new Dictionary<Seat, Hand>
		{
			[Seat.East] = new Hand(CreateThirteenFillerTiles()),
			[Seat.South] = new Hand(
			[
				discardedTile, discardedTile, discardedTile,
				new Tile(TileSuit.Man, 1), new Tile(TileSuit.Man, 2), new Tile(TileSuit.Man, 3),
				new Tile(TileSuit.Man, 4), new Tile(TileSuit.Man, 5), new Tile(TileSuit.Man, 6),
				new Tile(TileSuit.Man, 7), new Tile(TileSuit.Man, 8), new Tile(TileSuit.Man, 9),
				new Tile(TileSuit.Pin, 2),
			]),
			[Seat.West] = new Hand(CreateThirteenFillerTiles()),
			[Seat.North] = new Hand(CreateThirteenFillerTiles()),
		};
		var engine = new MahjongEngine(
			Wall.CreateShuffled(new Random(1)), hands, Seat.South, (discardedTile, Seat.East));

		Assert.True(engine.CanOpenKan(Seat.South));
	}

	/// <summary>パス条件: 捨て牌を加えると和了形になり、フリテンでない場合、CanRon(caller) が true を返すこと。</summary>
	[Fact]
	public void CanRon_HandCompletesAndNotFuriten_ReturnsTrue()
	{
		var discardedTile = new Tile(TileSuit.Man, 9);
		var hands = new Dictionary<Seat, Hand>
		{
			[Seat.East] = new Hand(CreateThirteenFillerTiles()),
			[Seat.South] = new Hand(
			[
				new Tile(TileSuit.Man, 1), new Tile(TileSuit.Man, 1), new Tile(TileSuit.Man, 1),
				new Tile(TileSuit.Pin, 2), new Tile(TileSuit.Pin, 2), new Tile(TileSuit.Pin, 2),
				new Tile(TileSuit.Sou, 3), new Tile(TileSuit.Sou, 3), new Tile(TileSuit.Sou, 3),
				new Tile(TileSuit.Honor, 1), new Tile(TileSuit.Honor, 1), new Tile(TileSuit.Honor, 1),
				new Tile(TileSuit.Man, 9),
			]),
			[Seat.West] = new Hand(CreateThirteenFillerTiles()),
			[Seat.North] = new Hand(CreateThirteenFillerTiles()),
		};
		var engine = new MahjongEngine(
			Wall.CreateShuffled(new Random(1)), hands, Seat.South, (discardedTile, Seat.East));

		Assert.True(engine.CanRon(Seat.South));
	}

	/// <summary>パス条件: フリテンの場合、CanRon(caller) が false を返すこと。</summary>
	[Fact]
	public void CanRon_DiscardFuriten_ReturnsFalse()
	{
		var southHand = new Hand(CreateRyanmenTenpaiTiles());
		southHand.Draw(new Tile(TileSuit.Man, 3));
		southHand.Discard(new Tile(TileSuit.Man, 3));
		var hands = new Dictionary<Seat, Hand>
		{
			[Seat.East] = new Hand(CreateThirteenFillerTiles()),
			[Seat.South] = southHand,
			[Seat.West] = new Hand(CreateThirteenFillerTiles()),
			[Seat.North] = new Hand(CreateThirteenFillerTiles()),
		};
		var engine = new MahjongEngine(
			Wall.CreateShuffled(new Random(1)), hands, Seat.South, (new Tile(TileSuit.Man, 6), Seat.East));

		Assert.False(engine.CanRon(Seat.South));
	}

	private static Hand CreateHandReadyToDiscardTile(Tile tileToDiscard)
	{
		List<Tile> startingTiles =
		[
			new Tile(TileSuit.Man, 1), new Tile(TileSuit.Man, 2), new Tile(TileSuit.Man, 3),
			new Tile(TileSuit.Man, 4), new Tile(TileSuit.Man, 5), new Tile(TileSuit.Man, 6),
			new Tile(TileSuit.Man, 7), new Tile(TileSuit.Man, 8), new Tile(TileSuit.Man, 9),
			new Tile(TileSuit.Pin, 1), new Tile(TileSuit.Pin, 2), new Tile(TileSuit.Pin, 3),
			tileToDiscard,
		];
		var hand = new Hand(startingTiles);
		hand.Draw(new Tile(TileSuit.Pin, 4));
		return hand;
	}

	private static Hand CreateTenpaiHandReadyToRiichi()
	{
		List<Tile> startingTiles =
		[
			new Tile(TileSuit.Man, 2), new Tile(TileSuit.Man, 3),
			new Tile(TileSuit.Pin, 3), new Tile(TileSuit.Pin, 4), new Tile(TileSuit.Pin, 5),
			new Tile(TileSuit.Sou, 5), new Tile(TileSuit.Sou, 6), new Tile(TileSuit.Sou, 7),
			new Tile(TileSuit.Man, 8), new Tile(TileSuit.Man, 8), new Tile(TileSuit.Man, 8),
			new Tile(TileSuit.Pin, 2), new Tile(TileSuit.Pin, 2),
		];
		var hand = new Hand(startingTiles);
		hand.Draw(new Tile(TileSuit.Honor, 7));
		return hand;
	}

	private static Hand CreateHandReadyToAnkan(Tile ankanTile)
	{
		List<Tile> startingTiles =
		[
			new Tile(TileSuit.Man, 1), new Tile(TileSuit.Man, 2), new Tile(TileSuit.Man, 3),
			new Tile(TileSuit.Man, 4), new Tile(TileSuit.Man, 5), new Tile(TileSuit.Man, 6),
			new Tile(TileSuit.Man, 7), new Tile(TileSuit.Man, 8), new Tile(TileSuit.Man, 9),
			new Tile(TileSuit.Pin, 1),
			ankanTile, ankanTile, ankanTile,
		];
		var hand = new Hand(startingTiles);
		hand.Draw(ankanTile);
		return hand;
	}

	private static List<Tile> CreateNotenFillerTiles() =>
	[
		new Tile(TileSuit.Man, 2), new Tile(TileSuit.Man, 5), new Tile(TileSuit.Man, 8),
		new Tile(TileSuit.Pin, 2), new Tile(TileSuit.Pin, 5), new Tile(TileSuit.Pin, 8),
		new Tile(TileSuit.Sou, 2), new Tile(TileSuit.Sou, 5), new Tile(TileSuit.Sou, 8),
		new Tile(TileSuit.Honor, 1), new Tile(TileSuit.Honor, 2), new Tile(TileSuit.Honor, 3), new Tile(TileSuit.Honor, 4),
	];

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
