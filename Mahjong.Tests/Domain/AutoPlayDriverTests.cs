using Mahjong.Core.AI;
using Mahjong.Core.Domain;

namespace Mahjong.Tests.Domain;

public class AutoPlayDriverTests
{
	/// <summary>
	/// パス条件: 特別な行動を選ばないAIの場合、ツモ→打牌が1ターン分進み、CurrentTurnが次の座席になること。
	/// </summary>
	[Fact]
	public void AdvanceOneTurn_NoSpecialActions_DrawsAndDiscardsThenAdvancesTurn()
	{
		var hands = new Dictionary<Seat, Hand>
		{
			[Seat.East] = new Hand(CreateThirteenFillerTiles()),
			[Seat.South] = new Hand(CreateThirteenFillerTiles()),
			[Seat.West] = new Hand(CreateThirteenFillerTiles()),
			[Seat.North] = new Hand(CreateThirteenFillerTiles()),
		};
		var wall = new Wall(liveWall: [new Tile(TileSuit.Honor, 5)], deadWall: [new Tile(TileSuit.Honor, 1)]);
		var engine = new MahjongEngine(wall, hands, Seat.East, lastDiscard: null);
		var strategies = new Dictionary<Seat, IAIStrategy>
		{
			[Seat.East] = new StubAIStrategy { ChooseDiscardFunc = e => e.Hands[e.CurrentTurn].ConcealedTiles[^1] },
			[Seat.South] = new StubAIStrategy(),
			[Seat.West] = new StubAIStrategy(),
			[Seat.North] = new StubAIStrategy(),
		};
		var driver = new AutoPlayDriver(strategies);

		driver.AdvanceOneTurn(engine);

		Assert.Equal(Seat.South, engine.CurrentTurn);
		Assert.Equal(13, engine.Hands[Seat.East].ConcealedTiles.Count);
		Assert.Single(engine.Hands[Seat.East].Discards);
	}

	/// <summary>パス条件: AIが九種九牌を選択した場合、IsKyuushuKyuuhaiDrawが成立すること。</summary>
	[Fact]
	public void AdvanceOneTurn_AIChoosesKyuushuKyuuhai_SetsIsKyuushuKyuuhaiDraw()
	{
		List<Tile> eastTiles =
		[
			new Tile(TileSuit.Man, 1), new Tile(TileSuit.Man, 9),
			new Tile(TileSuit.Pin, 1), new Tile(TileSuit.Pin, 9),
			new Tile(TileSuit.Sou, 1), new Tile(TileSuit.Sou, 9),
			new Tile(TileSuit.Honor, 1), new Tile(TileSuit.Honor, 2), new Tile(TileSuit.Honor, 3),
			new Tile(TileSuit.Man, 2), new Tile(TileSuit.Man, 3), new Tile(TileSuit.Man, 4), new Tile(TileSuit.Man, 5),
		];
		var hands = new Dictionary<Seat, Hand>
		{
			[Seat.East] = new Hand(eastTiles),
			[Seat.South] = new Hand(CreateThirteenFillerTiles()),
			[Seat.West] = new Hand(CreateThirteenFillerTiles()),
			[Seat.North] = new Hand(CreateThirteenFillerTiles()),
		};
		var wall = new Wall(liveWall: [new Tile(TileSuit.Man, 6)], deadWall: [new Tile(TileSuit.Honor, 1)]);
		var engine = new MahjongEngine(wall, hands, Seat.East, lastDiscard: null);
		var strategies = new Dictionary<Seat, IAIStrategy>
		{
			[Seat.East] = new StubAIStrategy { ShouldDeclareKyuushuKyuuhaiFunc = _ => true },
			[Seat.South] = new StubAIStrategy(),
			[Seat.West] = new StubAIStrategy(),
			[Seat.North] = new StubAIStrategy(),
		};
		var driver = new AutoPlayDriver(strategies);

		driver.AdvanceOneTurn(engine);

		Assert.True(engine.IsKyuushuKyuuhaiDraw);
	}

	/// <summary>パス条件: AIがツモ和了を選択した場合、Winnersに現在の手番が設定されること。</summary>
	[Fact]
	public void AdvanceOneTurn_AIChoosesTsumo_SetsWinner()
	{
		List<Tile> eastTiles =
		[
			new Tile(TileSuit.Man, 1), new Tile(TileSuit.Man, 2), new Tile(TileSuit.Man, 3),
			new Tile(TileSuit.Man, 4), new Tile(TileSuit.Man, 5), new Tile(TileSuit.Man, 6),
			new Tile(TileSuit.Man, 7), new Tile(TileSuit.Man, 8), new Tile(TileSuit.Man, 9),
			new Tile(TileSuit.Pin, 1), new Tile(TileSuit.Pin, 1),
			new Tile(TileSuit.Pin, 3), new Tile(TileSuit.Pin, 4),
		];
		var hands = new Dictionary<Seat, Hand>
		{
			[Seat.East] = new Hand(eastTiles),
			[Seat.South] = new Hand(CreateThirteenFillerTiles()),
			[Seat.West] = new Hand(CreateThirteenFillerTiles()),
			[Seat.North] = new Hand(CreateThirteenFillerTiles()),
		};
		var wall = new Wall(liveWall: [new Tile(TileSuit.Pin, 5)], deadWall: [new Tile(TileSuit.Honor, 1)]);
		var engine = new MahjongEngine(wall, hands, Seat.East, lastDiscard: null);
		var strategies = new Dictionary<Seat, IAIStrategy>
		{
			[Seat.East] = new StubAIStrategy { ShouldTsumoFunc = _ => true },
			[Seat.South] = new StubAIStrategy(),
			[Seat.West] = new StubAIStrategy(),
			[Seat.North] = new StubAIStrategy(),
		};
		var driver = new AutoPlayDriver(strategies);

		driver.AdvanceOneTurn(engine);

		Assert.Equal([Seat.East], engine.Winners);
	}

	/// <summary>パス条件: AIがリーチを選択した場合、Hand.IsRiichiがtrueになり手番が次に進むこと。</summary>
	[Fact]
	public void AdvanceOneTurn_AIChoosesRiichi_HandBecomesRiichiAndAdvancesTurn()
	{
		List<Tile> eastTiles =
		[
			new Tile(TileSuit.Man, 1), new Tile(TileSuit.Man, 2), new Tile(TileSuit.Man, 3),
			new Tile(TileSuit.Man, 4), new Tile(TileSuit.Man, 5), new Tile(TileSuit.Man, 6),
			new Tile(TileSuit.Man, 7), new Tile(TileSuit.Man, 8), new Tile(TileSuit.Man, 9),
			new Tile(TileSuit.Pin, 1), new Tile(TileSuit.Pin, 1),
			new Tile(TileSuit.Pin, 3), new Tile(TileSuit.Pin, 4),
		];
		var hands = new Dictionary<Seat, Hand>
		{
			[Seat.East] = new Hand(eastTiles),
			[Seat.South] = new Hand(CreateThirteenFillerTiles()),
			[Seat.West] = new Hand(CreateThirteenFillerTiles()),
			[Seat.North] = new Hand(CreateThirteenFillerTiles()),
		};
		var wall = new Wall(liveWall: [new Tile(TileSuit.Honor, 1)], deadWall: [new Tile(TileSuit.Honor, 1)]);
		var engine = new MahjongEngine(wall, hands, Seat.East, lastDiscard: null);
		var strategies = new Dictionary<Seat, IAIStrategy>
		{
			[Seat.East] = new StubAIStrategy { ChooseRiichiTileFunc = _ => new Tile(TileSuit.Honor, 1) },
			[Seat.South] = new StubAIStrategy(),
			[Seat.West] = new StubAIStrategy(),
			[Seat.North] = new StubAIStrategy(),
		};
		var driver = new AutoPlayDriver(strategies);

		driver.AdvanceOneTurn(engine);

		Assert.True(engine.Hands[Seat.East].IsRiichi);
		Assert.Equal(Seat.South, engine.CurrentTurn);
	}

	/// <summary>
	/// パス条件: AIが暗槓を選択した場合、Meldsに暗槓が追加され、同じ座席のまま打牌まで進んでから
	/// 手番が次に進むこと。
	/// </summary>
	[Fact]
	public void AdvanceOneTurn_AIChoosesClosedKan_AddsMeldAndContinuesUntilDiscard()
	{
		List<Tile> eastTiles =
		[
			new Tile(TileSuit.Man, 1), new Tile(TileSuit.Man, 1), new Tile(TileSuit.Man, 1), new Tile(TileSuit.Man, 1),
			new Tile(TileSuit.Man, 2), new Tile(TileSuit.Man, 3), new Tile(TileSuit.Man, 4),
			new Tile(TileSuit.Man, 5), new Tile(TileSuit.Man, 6), new Tile(TileSuit.Man, 7),
			new Tile(TileSuit.Pin, 1), new Tile(TileSuit.Pin, 1),
			new Tile(TileSuit.Pin, 3),
		];
		var hands = new Dictionary<Seat, Hand>
		{
			[Seat.East] = new Hand(eastTiles),
			[Seat.South] = new Hand(CreateThirteenFillerTiles()),
			[Seat.West] = new Hand(CreateThirteenFillerTiles()),
			[Seat.North] = new Hand(CreateThirteenFillerTiles()),
		};
		var wall = new Wall(
			liveWall: [new Tile(TileSuit.Pin, 9), new Tile(TileSuit.Honor, 1)],
			deadWall: [new Tile(TileSuit.Honor, 2)]);
		var engine = new MahjongEngine(wall, hands, Seat.East, lastDiscard: null);
		var strategies = new Dictionary<Seat, IAIStrategy>
		{
			[Seat.East] = new StubAIStrategy { ChooseClosedKanTileFunc = _ => new Tile(TileSuit.Man, 1) },
			[Seat.South] = new StubAIStrategy(),
			[Seat.West] = new StubAIStrategy(),
			[Seat.North] = new StubAIStrategy(),
		};
		var driver = new AutoPlayDriver(strategies);

		driver.AdvanceOneTurn(engine);

		var meld = Assert.Single(engine.Hands[Seat.East].Melds);
		Assert.Equal(MeldType.ClosedKan, meld.Type);
		Assert.Single(engine.Hands[Seat.East].Discards);
		Assert.Equal(Seat.South, engine.CurrentTurn);
	}

	/// <summary>
	/// パス条件: AIが加槓を選択した場合、Meldsが加槓に更新され、同じ座席のまま打牌まで進んでから
	/// 手番が次に進むこと。
	/// </summary>
	[Fact]
	public void AdvanceOneTurn_AIChoosesAddedKan_UpdatesMeldAndContinuesUntilDiscard()
	{
		List<Tile> eastStartingTiles =
		[
			new Tile(TileSuit.Man, 1), new Tile(TileSuit.Man, 1),
			new Tile(TileSuit.Man, 2), new Tile(TileSuit.Man, 3), new Tile(TileSuit.Man, 4),
			new Tile(TileSuit.Man, 5), new Tile(TileSuit.Man, 6), new Tile(TileSuit.Man, 7),
			new Tile(TileSuit.Pin, 1), new Tile(TileSuit.Pin, 1),
			new Tile(TileSuit.Pin, 3), new Tile(TileSuit.Pin, 4),
			new Tile(TileSuit.Sou, 1),
		];
		var eastHand = new Hand(eastStartingTiles);
		eastHand.Pon(new Tile(TileSuit.Man, 1), new Tile(TileSuit.Man, 1), new Tile(TileSuit.Man, 1));
		eastHand.Discard(new Tile(TileSuit.Sou, 1));
		var hands = new Dictionary<Seat, Hand>
		{
			[Seat.East] = eastHand,
			[Seat.South] = new Hand(CreateThirteenFillerTiles()),
			[Seat.West] = new Hand(CreateThirteenFillerTiles()),
			[Seat.North] = new Hand(CreateThirteenFillerTiles()),
		};
		var wall = new Wall(
			liveWall: [new Tile(TileSuit.Pin, 9), new Tile(TileSuit.Man, 1)],
			deadWall: [new Tile(TileSuit.Honor, 2)]);
		var engine = new MahjongEngine(wall, hands, Seat.East, lastDiscard: null, hasAnyCallOccurred: true);
		var strategies = new Dictionary<Seat, IAIStrategy>
		{
			[Seat.East] = new StubAIStrategy { ChooseAddedKanTileFunc = _ => new Tile(TileSuit.Man, 1) },
			[Seat.South] = new StubAIStrategy(),
			[Seat.West] = new StubAIStrategy(),
			[Seat.North] = new StubAIStrategy(),
		};
		var driver = new AutoPlayDriver(strategies);

		driver.AdvanceOneTurn(engine);

		var meld = Assert.Single(engine.Hands[Seat.East].Melds);
		Assert.Equal(MeldType.AddedKan, meld.Type);
		Assert.Equal(Seat.South, engine.CurrentTurn);
	}

	/// <summary>パス条件: 加槓に対して他家がロン（槍槓）を選択した場合、Winnersにその座席が設定されること。</summary>
	[Fact]
	public void AdvanceOneTurn_AddedKanChankanRon_SetsWinner()
	{
		List<Tile> eastStartingTiles =
		[
			new Tile(TileSuit.Man, 1), new Tile(TileSuit.Man, 1),
			new Tile(TileSuit.Man, 2), new Tile(TileSuit.Man, 3), new Tile(TileSuit.Man, 4),
			new Tile(TileSuit.Man, 5), new Tile(TileSuit.Man, 6), new Tile(TileSuit.Man, 7),
			new Tile(TileSuit.Pin, 1), new Tile(TileSuit.Pin, 1),
			new Tile(TileSuit.Pin, 3), new Tile(TileSuit.Pin, 4),
			new Tile(TileSuit.Sou, 1),
		];
		var eastHand = new Hand(eastStartingTiles);
		eastHand.Pon(new Tile(TileSuit.Man, 1), new Tile(TileSuit.Man, 1), new Tile(TileSuit.Man, 1));
		eastHand.Discard(new Tile(TileSuit.Sou, 1));
		List<Tile> southTiles =
		[
			new Tile(TileSuit.Man, 2), new Tile(TileSuit.Man, 3),
			new Tile(TileSuit.Man, 4), new Tile(TileSuit.Man, 5), new Tile(TileSuit.Man, 6),
			new Tile(TileSuit.Man, 7), new Tile(TileSuit.Man, 8), new Tile(TileSuit.Man, 9),
			new Tile(TileSuit.Pin, 1), new Tile(TileSuit.Pin, 1),
			new Tile(TileSuit.Pin, 3), new Tile(TileSuit.Pin, 3), new Tile(TileSuit.Pin, 3),
		];
		var hands = new Dictionary<Seat, Hand>
		{
			[Seat.East] = eastHand,
			[Seat.South] = new Hand(southTiles),
			[Seat.West] = new Hand(CreateThirteenFillerTiles()),
			[Seat.North] = new Hand(CreateThirteenFillerTiles()),
		};
		var wall = new Wall(
			liveWall: [new Tile(TileSuit.Pin, 9), new Tile(TileSuit.Man, 1)],
			deadWall: [new Tile(TileSuit.Honor, 2)]);
		var engine = new MahjongEngine(wall, hands, Seat.East, lastDiscard: null, hasAnyCallOccurred: true);
		var strategies = new Dictionary<Seat, IAIStrategy>
		{
			[Seat.East] = new StubAIStrategy { ChooseAddedKanTileFunc = _ => new Tile(TileSuit.Man, 1) },
			[Seat.South] = new StubAIStrategy { ShouldRonFunc = (_, _) => true },
			[Seat.West] = new StubAIStrategy(),
			[Seat.North] = new StubAIStrategy(),
		};
		var driver = new AutoPlayDriver(strategies);

		driver.AdvanceOneTurn(engine);

		Assert.Equal([Seat.South], engine.Winners);
		Assert.Contains(Yaku.Chankan, engine.WinningYaku[Seat.South]);
	}

	/// <summary>パス条件: 打牌に対して他家がロンを選択した場合、そのロンが成立しWinnersに含まれること。</summary>
	[Fact]
	public void AdvanceOneTurn_OtherSeatChoosesRon_SetsWinner()
	{
		List<Tile> southTiles =
		[
			new Tile(TileSuit.Man, 3), new Tile(TileSuit.Man, 4),
			new Tile(TileSuit.Man, 6), new Tile(TileSuit.Man, 7), new Tile(TileSuit.Man, 8),
			new Tile(TileSuit.Pin, 1), new Tile(TileSuit.Pin, 2), new Tile(TileSuit.Pin, 3),
			new Tile(TileSuit.Sou, 1), new Tile(TileSuit.Sou, 1),
			new Tile(TileSuit.Sou, 3), new Tile(TileSuit.Sou, 4), new Tile(TileSuit.Sou, 5),
		];
		var hands = new Dictionary<Seat, Hand>
		{
			[Seat.East] = new Hand(CreateThirteenFillerTiles()),
			[Seat.South] = new Hand(southTiles),
			[Seat.West] = new Hand(CreateThirteenFillerTiles()),
			[Seat.North] = new Hand(CreateThirteenFillerTiles()),
		};
		var wall = new Wall(liveWall: [new Tile(TileSuit.Honor, 1)], deadWall: [new Tile(TileSuit.Honor, 2)]);
		var engine = new MahjongEngine(wall, hands, Seat.East, lastDiscard: null);
		var strategies = new Dictionary<Seat, IAIStrategy>
		{
			[Seat.East] = new StubAIStrategy { ChooseDiscardFunc = _ => new Tile(TileSuit.Man, 5) },
			[Seat.South] = new StubAIStrategy { ShouldRonFunc = (_, _) => true },
			[Seat.West] = new StubAIStrategy(),
			[Seat.North] = new StubAIStrategy(),
		};
		var driver = new AutoPlayDriver(strategies);

		driver.AdvanceOneTurn(engine);

		Assert.Equal([Seat.South], engine.Winners);
	}

	/// <summary>パス条件: 複数家がロンを選択した場合、両方がWinnersに含まれること（ダブロン）。</summary>
	[Fact]
	public void AdvanceOneTurn_MultipleSeatsChooseRon_AllSetAsWinners()
	{
		List<Tile> tenpaiOnManFiveTiles =
		[
			new Tile(TileSuit.Man, 3), new Tile(TileSuit.Man, 4),
			new Tile(TileSuit.Man, 6), new Tile(TileSuit.Man, 7), new Tile(TileSuit.Man, 8),
			new Tile(TileSuit.Pin, 1), new Tile(TileSuit.Pin, 2), new Tile(TileSuit.Pin, 3),
			new Tile(TileSuit.Sou, 1), new Tile(TileSuit.Sou, 1),
			new Tile(TileSuit.Sou, 3), new Tile(TileSuit.Sou, 4), new Tile(TileSuit.Sou, 5),
		];
		var hands = new Dictionary<Seat, Hand>
		{
			[Seat.East] = new Hand(CreateThirteenFillerTiles()),
			[Seat.South] = new Hand(tenpaiOnManFiveTiles),
			[Seat.West] = new Hand(tenpaiOnManFiveTiles),
			[Seat.North] = new Hand(CreateThirteenFillerTiles()),
		};
		var wall = new Wall(liveWall: [new Tile(TileSuit.Honor, 1)], deadWall: [new Tile(TileSuit.Honor, 2)]);
		var engine = new MahjongEngine(wall, hands, Seat.East, lastDiscard: null);
		var strategies = new Dictionary<Seat, IAIStrategy>
		{
			[Seat.East] = new StubAIStrategy { ChooseDiscardFunc = _ => new Tile(TileSuit.Man, 5) },
			[Seat.South] = new StubAIStrategy { ShouldRonFunc = (_, _) => true },
			[Seat.West] = new StubAIStrategy { ShouldRonFunc = (_, _) => true },
			[Seat.North] = new StubAIStrategy(),
		};
		var driver = new AutoPlayDriver(strategies);

		driver.AdvanceOneTurn(engine);

		Assert.Equal(2, engine.Winners.Count);
		Assert.Contains(Seat.South, engine.Winners);
		Assert.Contains(Seat.West, engine.Winners);
	}

	/// <summary>
	/// パス条件: AdvanceUntilDiscardは打牌のみ行い、他家がロン可能な状況でもロンを解決しない
	/// （Winnersが空のまま、LastDiscardが打牌した牌のまま残る）こと。
	/// </summary>
	[Fact]
	public void AdvanceUntilDiscard_OtherSeatCouldRon_DoesNotResolveRon()
	{
		var (engine, driver) = CreateSingleRonScenario();

		driver.AdvanceUntilDiscard(engine);

		Assert.Empty(engine.Winners);
		Assert.Equal(new Tile(TileSuit.Man, 5), engine.LastDiscard!.Value.Tile);
	}

	/// <summary>パス条件: AdvanceUntilDiscardの後にResolveRonを呼ぶと、単独ロンが成立すること。</summary>
	[Fact]
	public void ResolveRon_AfterAdvanceUntilDiscard_ResolvesSingleRon()
	{
		var (engine, driver) = CreateSingleRonScenario();
		driver.AdvanceUntilDiscard(engine);

		var resolved = driver.ResolveRon(engine);

		Assert.True(resolved);
		Assert.Equal([Seat.South], engine.Winners);
	}

	/// <summary>
	/// パス条件: DetermineAiRonCallersはロン意思のあるAI座席の一覧を返し、engineの状態（Winners）を変更しないこと。
	/// </summary>
	[Fact]
	public void DetermineAiRonCallers_OneSeatWantsRon_ReturnsSeatWithoutMutatingEngine()
	{
		var (engine, driver) = CreateSingleRonScenario();
		driver.AdvanceUntilDiscard(engine);

		var callers = driver.DetermineAiRonCallers(engine);

		Assert.Equal([Seat.South], callers);
		Assert.Empty(engine.Winners);
	}

	/// <summary>パス条件: DetermineAiRonCallersは複数家該当時に両方の座席を返すこと（ダブロン相当）。</summary>
	[Fact]
	public void DetermineAiRonCallers_MultipleSeatsWantRon_ReturnsAllSeats()
	{
		var (engine, driver) = CreateMultipleRonScenario();
		driver.AdvanceUntilDiscard(engine);

		var callers = driver.DetermineAiRonCallers(engine);

		Assert.Equal(2, callers.Count);
		Assert.Contains(Seat.South, callers);
		Assert.Contains(Seat.West, callers);
		Assert.Empty(engine.Winners);
	}

	private static (MahjongEngine Engine, AutoPlayDriver Driver) CreateSingleRonScenario()
	{
		List<Tile> southTiles =
		[
			new Tile(TileSuit.Man, 3), new Tile(TileSuit.Man, 4),
			new Tile(TileSuit.Man, 6), new Tile(TileSuit.Man, 7), new Tile(TileSuit.Man, 8),
			new Tile(TileSuit.Pin, 1), new Tile(TileSuit.Pin, 2), new Tile(TileSuit.Pin, 3),
			new Tile(TileSuit.Sou, 1), new Tile(TileSuit.Sou, 1),
			new Tile(TileSuit.Sou, 3), new Tile(TileSuit.Sou, 4), new Tile(TileSuit.Sou, 5),
		];
		var hands = new Dictionary<Seat, Hand>
		{
			[Seat.East] = new Hand(CreateThirteenFillerTiles()),
			[Seat.South] = new Hand(southTiles),
			[Seat.West] = new Hand(CreateThirteenFillerTiles()),
			[Seat.North] = new Hand(CreateThirteenFillerTiles()),
		};
		var wall = new Wall(liveWall: [new Tile(TileSuit.Honor, 1)], deadWall: [new Tile(TileSuit.Honor, 2)]);
		var engine = new MahjongEngine(wall, hands, Seat.East, lastDiscard: null);
		var strategies = new Dictionary<Seat, IAIStrategy>
		{
			[Seat.East] = new StubAIStrategy { ChooseDiscardFunc = _ => new Tile(TileSuit.Man, 5) },
			[Seat.South] = new StubAIStrategy { ShouldRonFunc = (_, _) => true },
			[Seat.West] = new StubAIStrategy(),
			[Seat.North] = new StubAIStrategy(),
		};
		return (engine, new AutoPlayDriver(strategies));
	}

	private static (MahjongEngine Engine, AutoPlayDriver Driver) CreateMultipleRonScenario()
	{
		List<Tile> tenpaiOnManFiveTiles =
		[
			new Tile(TileSuit.Man, 3), new Tile(TileSuit.Man, 4),
			new Tile(TileSuit.Man, 6), new Tile(TileSuit.Man, 7), new Tile(TileSuit.Man, 8),
			new Tile(TileSuit.Pin, 1), new Tile(TileSuit.Pin, 2), new Tile(TileSuit.Pin, 3),
			new Tile(TileSuit.Sou, 1), new Tile(TileSuit.Sou, 1),
			new Tile(TileSuit.Sou, 3), new Tile(TileSuit.Sou, 4), new Tile(TileSuit.Sou, 5),
		];
		var hands = new Dictionary<Seat, Hand>
		{
			[Seat.East] = new Hand(CreateThirteenFillerTiles()),
			[Seat.South] = new Hand(tenpaiOnManFiveTiles),
			[Seat.West] = new Hand(tenpaiOnManFiveTiles),
			[Seat.North] = new Hand(CreateThirteenFillerTiles()),
		};
		var wall = new Wall(liveWall: [new Tile(TileSuit.Honor, 1)], deadWall: [new Tile(TileSuit.Honor, 2)]);
		var engine = new MahjongEngine(wall, hands, Seat.East, lastDiscard: null);
		var strategies = new Dictionary<Seat, IAIStrategy>
		{
			[Seat.East] = new StubAIStrategy { ChooseDiscardFunc = _ => new Tile(TileSuit.Man, 5) },
			[Seat.South] = new StubAIStrategy { ShouldRonFunc = (_, _) => true },
			[Seat.West] = new StubAIStrategy { ShouldRonFunc = (_, _) => true },
			[Seat.North] = new StubAIStrategy(),
		};
		return (engine, new AutoPlayDriver(strategies));
	}

	/// <summary>パス条件: 局が既に終了している状態で呼び出した場合、InvalidOperationExceptionを投げること。</summary>
	[Fact]
	public void AdvanceOneTurn_HandAlreadyEnded_ThrowsInvalidOperationException()
	{
		List<Tile> eastTiles =
		[
			new Tile(TileSuit.Man, 1), new Tile(TileSuit.Man, 2), new Tile(TileSuit.Man, 3),
			new Tile(TileSuit.Man, 4), new Tile(TileSuit.Man, 5), new Tile(TileSuit.Man, 6),
			new Tile(TileSuit.Man, 7), new Tile(TileSuit.Man, 8), new Tile(TileSuit.Man, 9),
			new Tile(TileSuit.Pin, 1), new Tile(TileSuit.Pin, 1),
			new Tile(TileSuit.Pin, 3), new Tile(TileSuit.Pin, 4),
		];
		var hands = new Dictionary<Seat, Hand>
		{
			[Seat.East] = new Hand(eastTiles),
			[Seat.South] = new Hand(CreateThirteenFillerTiles()),
			[Seat.West] = new Hand(CreateThirteenFillerTiles()),
			[Seat.North] = new Hand(CreateThirteenFillerTiles()),
		};
		var wall = new Wall(liveWall: [new Tile(TileSuit.Pin, 5)], deadWall: [new Tile(TileSuit.Honor, 1)]);
		var engine = new MahjongEngine(wall, hands, Seat.East, lastDiscard: null);
		var strategies = new Dictionary<Seat, IAIStrategy>
		{
			[Seat.East] = new StubAIStrategy { ShouldTsumoFunc = _ => true },
			[Seat.South] = new StubAIStrategy(),
			[Seat.West] = new StubAIStrategy(),
			[Seat.North] = new StubAIStrategy(),
		};
		var driver = new AutoPlayDriver(strategies);
		driver.AdvanceOneTurn(engine);

		Assert.Throws<InvalidOperationException>(() => driver.AdvanceOneTurn(engine));
	}

	private sealed class StubAIStrategy : IAIStrategy
	{
		public Func<MahjongEngine, Tile>? ChooseDiscardFunc { get; set; }

		public Func<MahjongEngine, Tile?>? ChooseRiichiTileFunc { get; set; }

		public Func<MahjongEngine, Tile?>? ChooseClosedKanTileFunc { get; set; }

		public Func<MahjongEngine, Tile?>? ChooseAddedKanTileFunc { get; set; }

		public Func<MahjongEngine, bool>? ShouldTsumoFunc { get; set; }

		public Func<MahjongEngine, bool>? ShouldDeclareKyuushuKyuuhaiFunc { get; set; }

		public Func<MahjongEngine, Seat, bool>? ShouldRonFunc { get; set; }

		public Tile ChooseDiscard(MahjongEngine engine) =>
			ChooseDiscardFunc?.Invoke(engine) ?? engine.Hands[engine.CurrentTurn].ConcealedTiles[0];

		public Tile? ChooseRiichiTile(MahjongEngine engine) => ChooseRiichiTileFunc?.Invoke(engine);

		public Tile? ChooseClosedKanTile(MahjongEngine engine) => ChooseClosedKanTileFunc?.Invoke(engine);

		public Tile? ChooseAddedKanTile(MahjongEngine engine) => ChooseAddedKanTileFunc?.Invoke(engine);

		public bool ShouldTsumo(MahjongEngine engine) => ShouldTsumoFunc?.Invoke(engine) ?? false;

		public bool ShouldDeclareKyuushuKyuuhai(MahjongEngine engine) => ShouldDeclareKyuushuKyuuhaiFunc?.Invoke(engine) ?? false;

		public (Tile HandTile1, Tile HandTile2)? ChoosePonTiles(MahjongEngine engine, Seat caller) => null;

		public (Tile HandTile1, Tile HandTile2)? ChooseChiTiles(MahjongEngine engine, Seat caller) => null;

		public (Tile HandTile1, Tile HandTile2, Tile HandTile3)? ChooseOpenKanTiles(MahjongEngine engine, Seat caller) => null;

		public bool ShouldRon(MahjongEngine engine, Seat caller) => ShouldRonFunc?.Invoke(engine, caller) ?? false;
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
