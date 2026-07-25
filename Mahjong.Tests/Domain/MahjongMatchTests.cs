using Mahjong.Core.Domain;

namespace Mahjong.Tests.Domain;

public class MahjongMatchTests
{
	/// <summary>
	/// パス条件: Start(random) 直後は CurrentEngine が MahjongEngine.Start(random) と同じ初期状態
	/// （親=東家・場風=東・本場0・供託0・全員25000点）で、IsMatchOver が false であること。
	/// </summary>
	[Fact]
	public void Start_InitializesCurrentEngineWithDefaultState()
	{
		var match = MahjongMatch.Start(new Random(1));

		Assert.Equal(Seat.East, match.CurrentEngine.DealerSeat);
		Assert.Equal(Seat.East, match.CurrentEngine.RoundWind);
		Assert.Equal(0, match.CurrentEngine.HonbaCount);
		Assert.Equal(0, match.CurrentEngine.RiichiStickPot);
		foreach (var seat in new[] { Seat.East, Seat.South, Seat.West, Seat.North })
		{
			Assert.Equal(25000, match.CurrentEngine.Scores[seat]);
		}

		Assert.False(match.IsMatchOver);
	}

	/// <summary>パス条件: 親が和了した場合、AdvanceToNextHand() 後も親・場風は変わらず、本場が1増えること。</summary>
	[Fact]
	public void AdvanceToNextHand_DealerWins_KeepsDealerAndIncrementsHonba()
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
			[Seat.South] = new Hand(CreateNotenFillerTiles()),
			[Seat.West] = new Hand(CreateNotenFillerTiles()),
			[Seat.North] = new Hand(CreateNotenFillerTiles()),
		};
		var wall = new Wall(
			liveWall: [new Tile(TileSuit.Sou, 9)],
			deadWall: [new Tile(TileSuit.Honor, 5), new Tile(TileSuit.Honor, 1)]);
		var engine = new MahjongEngine(wall, hands, Seat.East, lastDiscard: null);
		engine.CallTsumo();
		var match = new MahjongMatch(new Random(1), engine);

		match.AdvanceToNextHand();

		Assert.Equal(Seat.East, match.CurrentEngine.DealerSeat);
		Assert.Equal(Seat.East, match.CurrentEngine.RoundWind);
		Assert.Equal(1, match.CurrentEngine.HonbaCount);
		Assert.False(match.IsMatchOver);
	}

	/// <summary>パス条件: 親以外が和了した場合、AdvanceToNextHand() 後は親が次の家に交代し、本場が0にリセットされること。</summary>
	[Fact]
	public void AdvanceToNextHand_NonDealerWins_RotatesDealerAndResetsHonba()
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
			[Seat.East] = new Hand(CreateNotenFillerTiles()),
			[Seat.South] = southHand,
			[Seat.West] = new Hand(CreateNotenFillerTiles()),
			[Seat.North] = new Hand(CreateNotenFillerTiles()),
		};
		var wall = new Wall(
			liveWall: [new Tile(TileSuit.Sou, 9)],
			deadWall: [new Tile(TileSuit.Honor, 5), new Tile(TileSuit.Honor, 1)]);
		var engine = new MahjongEngine(wall, hands, Seat.South, lastDiscard: null);
		engine.CallTsumo();
		var match = new MahjongMatch(new Random(1), engine);

		match.AdvanceToNextHand();

		Assert.Equal(Seat.South, match.CurrentEngine.DealerSeat);
		Assert.Equal(0, match.CurrentEngine.HonbaCount);
	}

	/// <summary>パス条件: 荒牌流局で親が聴牌していた場合、連荘扱いになり本場が1増えること（自動確定の確認も兼ねる）。</summary>
	[Fact]
	public void AdvanceToNextHand_ExhaustiveDrawDealerTenpai_KeepsDealerAndIncrementsHonba()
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
		var match = new MahjongMatch(new Random(1), engine);

		match.AdvanceToNextHand();

		Assert.Equal(Seat.East, match.CurrentEngine.DealerSeat);
		Assert.Equal(1, match.CurrentEngine.HonbaCount);
	}

	/// <summary>パス条件: 親が流し満貫を達成した場合、AdvanceToNextHand() 後も親・場風が変わらず本場が1増えること。</summary>
	[Fact]
	public void AdvanceToNextHand_DealerNagashiMangan_KeepsDealerAndIncrementsHonba()
	{
		var eastHand = new Hand(CreateNotenFillerTiles());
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
		var match = new MahjongMatch(new Random(1), engine);

		match.AdvanceToNextHand();

		Assert.Equal(Seat.East, match.CurrentEngine.DealerSeat);
		Assert.Equal(Seat.East, match.CurrentEngine.RoundWind);
		Assert.Equal(1, match.CurrentEngine.HonbaCount);
		Assert.False(match.IsMatchOver);
	}

	/// <summary>パス条件: 親以外が流し満貫を達成した場合、AdvanceToNextHand() 後は親が交代し、本場が0にリセットされること。</summary>
	[Fact]
	public void AdvanceToNextHand_NonDealerNagashiMangan_RotatesDealerAndResetsHonba()
	{
		var southHand = new Hand(CreateNotenFillerTiles());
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
		var match = new MahjongMatch(new Random(1), engine);

		match.AdvanceToNextHand();

		Assert.Equal(Seat.South, match.CurrentEngine.DealerSeat);
		Assert.Equal(0, match.CurrentEngine.HonbaCount);
	}

	/// <summary>パス条件: 荒牌流局で親がノーテンだった場合、親が交代し、本場は0にリセットされず1増えること。</summary>
	[Fact]
	public void AdvanceToNextHand_ExhaustiveDrawDealerNoten_RotatesDealerAndIncrementsHonba()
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
			[Seat.East] = new Hand(CreateNotenFillerTiles()),
			[Seat.South] = new Hand(tenpaiTiles),
			[Seat.West] = new Hand(CreateNotenFillerTiles()),
			[Seat.North] = new Hand(CreateNotenFillerTiles()),
		};
		var wall = new Wall(liveWall: [], deadWall: [new Tile(TileSuit.Honor, 1), new Tile(TileSuit.Honor, 1)]);
		var engine = new MahjongEngine(wall, hands, Seat.East, lastDiscard: null);
		var match = new MahjongMatch(new Random(1), engine);

		match.AdvanceToNextHand();

		Assert.Equal(Seat.South, match.CurrentEngine.DealerSeat);
		Assert.Equal(1, match.CurrentEngine.HonbaCount);
	}

	/// <summary>パス条件: 三家和（トリプルロン）成立時は連荘扱いになり本場が1増えること。</summary>
	[Fact]
	public void AdvanceToNextHand_TripleRon_KeepsDealerAndIncrementsHonba()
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
			[Seat.North] = new Hand(CreateNotenFillerTiles()),
		};
		var engine = new MahjongEngine(
			Wall.CreateShuffled(new Random(1)), hands, Seat.North, (discardedTile, Seat.North));
		engine.CallRon([Seat.East, Seat.South, Seat.West]);
		var match = new MahjongMatch(new Random(1), engine);

		match.AdvanceToNextHand();

		Assert.Equal(Seat.East, match.CurrentEngine.DealerSeat);
		Assert.Equal(1, match.CurrentEngine.HonbaCount);
	}

	/// <summary>
	/// パス条件: 四風連打（中途流局）成立時、AdvanceToNextHand() 後も親・場風が変わらず本場が1増えること
	/// （三家和以外の中途流局も連荘扱いになることの確認）。
	/// </summary>
	[Fact]
	public void AdvanceToNextHand_SuufonRendaDraw_KeepsDealerAndIncrementsHonba()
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
		var match = new MahjongMatch(new Random(1), engine);

		match.AdvanceToNextHand();

		Assert.Equal(Seat.East, match.CurrentEngine.DealerSeat);
		Assert.Equal(Seat.East, match.CurrentEngine.RoundWind);
		Assert.Equal(1, match.CurrentEngine.HonbaCount);
		Assert.False(match.IsMatchOver);
	}

	/// <summary>パス条件: 和了・流局後の持ち点が次局の初期 Scores に正しく引き継がれること。</summary>
	[Fact]
	public void AdvanceToNextHand_CarriesOverScoresFromFinishedHand()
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
			[Seat.South] = new Hand(CreateNotenFillerTiles()),
			[Seat.West] = new Hand(CreateNotenFillerTiles()),
			[Seat.North] = new Hand(CreateNotenFillerTiles()),
		};
		var wall = new Wall(
			liveWall: [new Tile(TileSuit.Sou, 9)],
			deadWall: [new Tile(TileSuit.Honor, 5), new Tile(TileSuit.Honor, 1)]);
		var engine = new MahjongEngine(wall, hands, Seat.East, lastDiscard: null);
		engine.CallTsumo();
		var expectedScores = new Dictionary<Seat, int>(engine.Scores);
		var match = new MahjongMatch(new Random(1), engine);

		match.AdvanceToNextHand();

		foreach (var seat in expectedScores.Keys)
		{
			Assert.Equal(expectedScores[seat], match.CurrentEngine.Scores[seat]);
		}
	}

	/// <summary>パス条件: 供託が残ったまま荒牌流局した場合、次局の RiichiStickPot に引き継がれること。</summary>
	[Fact]
	public void AdvanceToNextHand_ExhaustiveDrawWithRiichiStickPot_CarriesOverPot()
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
		var match = new MahjongMatch(new Random(1), engine);

		match.AdvanceToNextHand();

		Assert.Equal(1000, match.CurrentEngine.RiichiStickPot);
	}

	/// <summary>パス条件: 東場で親が北家まで一巡し連荘しなかった場合、場風が南に遷移し親が東家に戻ること。</summary>
	[Fact]
	public void AdvanceToNextHand_LastDealerInEastWindNoRenchan_AdvancesToSouthWind()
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
			[Seat.East] = new Hand(CreateNotenFillerTiles()),
			[Seat.South] = southHand,
			[Seat.West] = new Hand(CreateNotenFillerTiles()),
			[Seat.North] = new Hand(CreateNotenFillerTiles()),
		};
		var wall = new Wall(
			liveWall: [new Tile(TileSuit.Sou, 9)],
			deadWall: [new Tile(TileSuit.Honor, 5), new Tile(TileSuit.Honor, 1)]);
		var engine = new MahjongEngine(
			wall, hands, Seat.South, lastDiscard: null, dealerSeat: Seat.North, roundWind: Seat.East);
		engine.CallTsumo();
		var match = new MahjongMatch(new Random(1), engine, dealerCycleCount: 3);

		match.AdvanceToNextHand();

		Assert.Equal(Seat.South, match.CurrentEngine.RoundWind);
		Assert.Equal(Seat.East, match.CurrentEngine.DealerSeat);
		Assert.False(match.IsMatchOver);
	}

	/// <summary>
	/// パス条件: MatchLength.Tonpuusen で開始し、東場で親が北家まで一巡し連荘しなかった場合、
	/// 南場に遷移せず IsMatchOver が true になること。
	/// </summary>
	[Fact]
	public void AdvanceToNextHand_TonpuusenLastDealerInEastWindNoRenchan_EndsMatch()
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
			[Seat.East] = new Hand(CreateNotenFillerTiles()),
			[Seat.South] = southHand,
			[Seat.West] = new Hand(CreateNotenFillerTiles()),
			[Seat.North] = new Hand(CreateNotenFillerTiles()),
		};
		var wall = new Wall(
			liveWall: [new Tile(TileSuit.Sou, 9)],
			deadWall: [new Tile(TileSuit.Honor, 5), new Tile(TileSuit.Honor, 1)]);
		var engine = new MahjongEngine(
			wall, hands, Seat.South, lastDiscard: null, dealerSeat: Seat.North, roundWind: Seat.East);
		engine.CallTsumo();
		var match = new MahjongMatch(new Random(1), engine, dealerCycleCount: 3, matchLength: MatchLength.Tonpuusen);

		match.AdvanceToNextHand();

		Assert.True(match.IsMatchOver);
	}

	/// <summary>パス条件: 南場で親が北家まで一巡し連荘しなかった場合、IsMatchOver が true になり次局が生成されないこと。</summary>
	[Fact]
	public void AdvanceToNextHand_LastDealerInSouthWindNoRenchan_EndsMatch()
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
			[Seat.East] = new Hand(CreateNotenFillerTiles()),
			[Seat.South] = southHand,
			[Seat.West] = new Hand(CreateNotenFillerTiles()),
			[Seat.North] = new Hand(CreateNotenFillerTiles()),
		};
		var wall = new Wall(
			liveWall: [new Tile(TileSuit.Sou, 9)],
			deadWall: [new Tile(TileSuit.Honor, 5), new Tile(TileSuit.Honor, 1)]);
		var engine = new MahjongEngine(
			wall, hands, Seat.South, lastDiscard: null, dealerSeat: Seat.North, roundWind: Seat.South);
		engine.CallTsumo();
		var match = new MahjongMatch(new Random(1), engine, dealerCycleCount: 3);

		match.AdvanceToNextHand();

		Assert.True(match.IsMatchOver);
	}

	/// <summary>パス条件: いずれかの持ち点がマイナスになった場合、場風の遷移状況に関わらず IsMatchOver が true になること。</summary>
	[Fact]
	public void AdvanceToNextHand_NegativeScore_EndsMatchImmediately()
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
			[Seat.South] = new Hand(CreateNotenFillerTiles()),
			[Seat.West] = new Hand(CreateNotenFillerTiles()),
			[Seat.North] = new Hand(CreateNotenFillerTiles()),
		};
		var wall = new Wall(
			liveWall: [new Tile(TileSuit.Sou, 9)],
			deadWall: [new Tile(TileSuit.Honor, 5), new Tile(TileSuit.Honor, 1)]);
		var scores = new Dictionary<Seat, int>
		{
			[Seat.East] = 25000,
			[Seat.South] = 25000,
			[Seat.West] = -500,
			[Seat.North] = 25000,
		};
		var engine = new MahjongEngine(wall, hands, Seat.East, lastDiscard: null, scores: scores);
		engine.CallTsumo();
		var match = new MahjongMatch(new Random(1), engine);

		match.AdvanceToNextHand();

		Assert.True(match.IsMatchOver);
	}

	/// <summary>パス条件: 終局・和了未確定のいずれでもない状態で AdvanceToNextHand() を呼ぶと InvalidOperationException になること。</summary>
	[Fact]
	public void AdvanceToNextHand_WhenHandNotFinished_Throws()
	{
		var match = MahjongMatch.Start(new Random(1));

		Assert.Throws<InvalidOperationException>(() => match.AdvanceToNextHand());
	}

	/// <summary>
	/// パス条件: IsMatchOver が true の状態で CalculateFinalResults() を呼ぶと、CurrentEngine.Scores に
	/// 基づく結果（FinalScoreCalculator.CalculateFinalResults と同じ内容）が返ること。
	/// </summary>
	[Fact]
	public void CalculateFinalResults_WhenMatchOver_ReturnsResultsBasedOnCurrentEngineScores()
	{
		var scores = new Dictionary<Seat, int>
		{
			[Seat.East] = 35000,
			[Seat.South] = 25000,
			[Seat.West] = 20000,
			[Seat.North] = 20000,
		};
		var engine = MahjongEngine.Start(new Random(1), scores: scores);
		var match = new MahjongMatch(new Random(1), engine, isMatchOver: true);

		var results = match.CalculateFinalResults();

		var expected = FinalScoreCalculator.CalculateFinalResults(scores);
		Assert.Equal(expected, results);
	}

	/// <summary>パス条件: IsMatchOver が false の状態で CalculateFinalResults() を呼ぶと InvalidOperationException になること。</summary>
	[Fact]
	public void CalculateFinalResults_WhenMatchNotOver_Throws()
	{
		var match = MahjongMatch.Start(new Random(1));

		Assert.Throws<InvalidOperationException>(() => match.CalculateFinalResults());
	}

	private static List<Tile> CreateNotenFillerTiles() =>
	[
		new Tile(TileSuit.Man, 2), new Tile(TileSuit.Man, 5), new Tile(TileSuit.Man, 8),
		new Tile(TileSuit.Pin, 2), new Tile(TileSuit.Pin, 5), new Tile(TileSuit.Pin, 8),
		new Tile(TileSuit.Sou, 2), new Tile(TileSuit.Sou, 5), new Tile(TileSuit.Sou, 8),
		new Tile(TileSuit.Honor, 1), new Tile(TileSuit.Honor, 2), new Tile(TileSuit.Honor, 3), new Tile(TileSuit.Honor, 4),
	];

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
}
