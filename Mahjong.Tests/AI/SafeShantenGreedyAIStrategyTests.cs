using Mahjong.Core.AI;
using Mahjong.Core.Domain;

namespace Mahjong.Tests.AI;

public class SafeShantenGreedyAIStrategyTests
{
	private readonly SafeShantenGreedyAIStrategy _strategy = new();

	/// <summary>
	/// パス条件: リーチ中の他家がいない場合、ShantenGreedyAIStrategy と同じ牌（シャンテン数最小の浮き牌）を
	/// 選ぶこと。
	/// </summary>
	[Fact]
	public void ChooseDiscard_NoRiichiOpponents_ChoosesSameTileAsShantenGreedy()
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

	/// <summary>
	/// パス条件: シャンテン数が同点の候補が複数あり、リーチ中の他家がいる場合、幺九牌優先より
	/// 現物（安全牌）を優先すること（ShantenGreedyAIStrategy が選ぶ牌とは異なることの確認）。
	/// </summary>
	[Fact]
	public void ChooseDiscard_TiedShantenWithRiichiOpponent_PrefersGenbutsuOverYaochuu()
	{
		List<Tile> southTenpaiTiles =
		[
			new Tile(TileSuit.Man, 1), new Tile(TileSuit.Man, 1), new Tile(TileSuit.Man, 1),
			new Tile(TileSuit.Pin, 2), new Tile(TileSuit.Pin, 2), new Tile(TileSuit.Pin, 2),
			new Tile(TileSuit.Sou, 3), new Tile(TileSuit.Sou, 3), new Tile(TileSuit.Sou, 3),
			new Tile(TileSuit.Honor, 1), new Tile(TileSuit.Honor, 1), new Tile(TileSuit.Honor, 1),
			new Tile(TileSuit.Man, 9),
		];
		var southHand = new Hand(southTenpaiTiles);
		southHand.Draw(new Tile(TileSuit.Man, 5));
		southHand.Discard(new Tile(TileSuit.Man, 5));
		southHand.Draw(new Tile(TileSuit.Honor, 7));
		southHand.Riichi(new Tile(TileSuit.Honor, 7));

		List<Tile> eastTiles =
		[
			new Tile(TileSuit.Man, 1), new Tile(TileSuit.Man, 1),
			new Tile(TileSuit.Pin, 1), new Tile(TileSuit.Pin, 1),
			new Tile(TileSuit.Sou, 1), new Tile(TileSuit.Sou, 1),
			new Tile(TileSuit.Honor, 1), new Tile(TileSuit.Honor, 1),
			new Tile(TileSuit.Honor, 2), new Tile(TileSuit.Honor, 2),
			new Tile(TileSuit.Honor, 3), new Tile(TileSuit.Honor, 3),
			new Tile(TileSuit.Man, 5),
		];
		var eastHand = new Hand(eastTiles);
		eastHand.Draw(new Tile(TileSuit.Honor, 4));
		var hands = new Dictionary<Seat, Hand>
		{
			[Seat.East] = eastHand,
			[Seat.South] = southHand,
			[Seat.West] = new Hand(CreateThirteenFillerTiles()),
			[Seat.North] = new Hand(CreateThirteenFillerTiles()),
		};
		var engine = new MahjongEngine(Wall.CreateShuffled(new Random(1)), hands, Seat.East, lastDiscard: null);

		var discard = _strategy.ChooseDiscard(engine);

		Assert.Equal(new Tile(TileSuit.Man, 5), discard);
	}

	/// <summary>
	/// パス条件: シャンテン数最小の候補がいずれも現物でない場合、安全性より打牌後のシャンテン数を
	/// 優先すること（シャンテン数を犠牲にしてまで安全牌を選ばないことのフォールバック確認）。
	/// </summary>
	[Fact]
	public void ChooseDiscard_BestShantenTileNotGenbutsu_StillChoosesIt()
	{
		List<Tile> southTenpaiTiles =
		[
			new Tile(TileSuit.Man, 1), new Tile(TileSuit.Man, 1), new Tile(TileSuit.Man, 1),
			new Tile(TileSuit.Pin, 2), new Tile(TileSuit.Pin, 2), new Tile(TileSuit.Pin, 2),
			new Tile(TileSuit.Sou, 3), new Tile(TileSuit.Sou, 3), new Tile(TileSuit.Sou, 3),
			new Tile(TileSuit.Honor, 1), new Tile(TileSuit.Honor, 1), new Tile(TileSuit.Honor, 1),
			new Tile(TileSuit.Man, 9),
		];
		var southHand = new Hand(southTenpaiTiles);
		southHand.Draw(new Tile(TileSuit.Pin, 9));
		southHand.Riichi(new Tile(TileSuit.Pin, 9));

		List<Tile> eastTiles =
		[
			new Tile(TileSuit.Man, 1), new Tile(TileSuit.Man, 2), new Tile(TileSuit.Man, 3),
			new Tile(TileSuit.Pin, 1), new Tile(TileSuit.Pin, 2), new Tile(TileSuit.Pin, 3),
			new Tile(TileSuit.Sou, 1), new Tile(TileSuit.Sou, 2), new Tile(TileSuit.Sou, 3),
			new Tile(TileSuit.Honor, 1), new Tile(TileSuit.Honor, 1),
			new Tile(TileSuit.Man, 5), new Tile(TileSuit.Man, 7),
		];
		var eastHand = new Hand(eastTiles);
		eastHand.Draw(new Tile(TileSuit.Honor, 7));
		var hands = new Dictionary<Seat, Hand>
		{
			[Seat.East] = eastHand,
			[Seat.South] = southHand,
			[Seat.West] = new Hand(CreateThirteenFillerTiles()),
			[Seat.North] = new Hand(CreateThirteenFillerTiles()),
		};
		var engine = new MahjongEngine(Wall.CreateShuffled(new Random(1)), hands, Seat.East, lastDiscard: null);

		var discard = _strategy.ChooseDiscard(engine);

		Assert.Equal(new Tile(TileSuit.Honor, 7), discard);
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
