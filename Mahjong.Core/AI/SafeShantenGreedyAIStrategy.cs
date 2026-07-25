using Mahjong.Core.Domain;

namespace Mahjong.Core.AI;

/// <summary>
/// シャンテン数最小化の貪欲法に加え、リーチ中の他家に対する危険牌回避を行うCPU戦略（難易度「難しい」）。
/// シャンテン数最小の候補が複数ある場合のみ、その中から現物（安全牌）を優先する。シャンテン数を犠牲に
/// してまで安全牌を選ぶことはしない。打牌以外の判断（リーチ・暗槓・加槓・ロン・ツモ・九種九牌・鳴きなし）は
/// <see cref="ShantenGreedyAIStrategy"/>と同じ。
/// </summary>
public sealed class SafeShantenGreedyAIStrategy : IAIStrategy
{
	/// <inheritdoc/>
	public Tile ChooseDiscard(MahjongEngine engine)
	{
		var hand = engine.Hands[engine.CurrentTurn];
		if (hand.IsRiichi)
		{
			return hand.ConcealedTiles[^1];
		}

		return ChooseBestTile(engine, hand, hand.ConcealedTiles.Distinct());
	}

	/// <inheritdoc/>
	public Tile? ChooseRiichiTile(MahjongEngine engine)
	{
		var hand = engine.Hands[engine.CurrentTurn];
		var candidates = hand.GetRiichiCandidates();
		return candidates.Count > 0 ? ChooseBestTile(engine, hand, candidates) : null;
	}

	/// <inheritdoc/>
	public Tile? ChooseClosedKanTile(MahjongEngine engine)
	{
		var candidates = engine.Hands[engine.CurrentTurn].GetClosedKanCandidates();
		return candidates.Count > 0 ? candidates[0] : null;
	}

	/// <inheritdoc/>
	public Tile? ChooseAddedKanTile(MahjongEngine engine)
	{
		var candidates = engine.Hands[engine.CurrentTurn].GetAddedKanCandidates();
		return candidates.Count > 0 ? candidates[0] : null;
	}

	/// <inheritdoc/>
	public bool ShouldTsumo(MahjongEngine engine) => true;

	/// <inheritdoc/>
	public bool ShouldDeclareKyuushuKyuuhai(MahjongEngine engine) => true;

	/// <inheritdoc/>
	public (Tile HandTile1, Tile HandTile2)? ChoosePonTiles(MahjongEngine engine, Seat caller) => null;

	/// <inheritdoc/>
	public (Tile HandTile1, Tile HandTile2)? ChooseChiTiles(MahjongEngine engine, Seat caller) => null;

	/// <inheritdoc/>
	public (Tile HandTile1, Tile HandTile2, Tile HandTile3)? ChooseOpenKanTiles(MahjongEngine engine, Seat caller) => null;

	/// <inheritdoc/>
	public bool ShouldRon(MahjongEngine engine, Seat caller) => true;

	/// <summary>
	/// <paramref name="candidates"/>の中から、<paramref name="hand"/>で仮に打牌した場合のシャンテン数が
	/// 最小になる牌を選ぶ。同点の場合は現物（安全牌）を優先し、それでも複数残れば幺九牌を優先する。
	/// 最小シャンテン数の候補がいずれも現物でない場合は、安全性より打牌後のシャンテン数を優先する。
	/// </summary>
	private static Tile ChooseBestTile(MahjongEngine engine, Hand hand, IEnumerable<Tile> candidates)
	{
		var bestShantenTiles = ShantenTileSelector.FindBestShantenTiles(hand, candidates);
		var safeTiles = bestShantenTiles.Where(tile => TileSafety.IsGenbutsuAgainstAllRiichi(engine, tile)).ToList();
		var tileSet = safeTiles.Count > 0 ? safeTiles : bestShantenTiles;
		return ShantenTileSelector.PreferYaochuu(tileSet);
	}
}
