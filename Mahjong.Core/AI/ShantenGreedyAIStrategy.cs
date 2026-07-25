using Mahjong.Core.Domain;

namespace Mahjong.Core.AI;

/// <summary>
/// シャンテン数最小化の貪欲法による、最初のシンプルなCPU戦略。鳴き（ポン・チー・大明槓）は一切せず
/// 門前を維持する（<see cref="ChoosePonTiles"/>・<see cref="ChooseChiTiles"/>・<see cref="ChooseOpenKanTiles"/>は
/// 常に<c>null</c>）。手牌の価値を下げない暗槓・加槓・リーチ・ロン・ツモ・九種九牌は可能なら常に宣言する。
/// </summary>
public sealed class ShantenGreedyAIStrategy : IAIStrategy
{
	/// <inheritdoc/>
	public Tile ChooseDiscard(MahjongEngine engine)
	{
		var hand = engine.Hands[engine.CurrentTurn];
		if (hand.IsRiichi)
		{
			return hand.ConcealedTiles[^1];
		}

		return ChooseBestTile(hand, hand.ConcealedTiles.Distinct());
	}

	/// <inheritdoc/>
	public Tile? ChooseRiichiTile(MahjongEngine engine)
	{
		var hand = engine.Hands[engine.CurrentTurn];
		var candidates = hand.GetRiichiCandidates();
		return candidates.Count > 0 ? ChooseBestTile(hand, candidates) : null;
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
	/// 最小になる牌を選ぶ。同点の場合は幺九牌（老頭牌・字牌）を優先する。
	/// </summary>
	private static Tile ChooseBestTile(Hand hand, IEnumerable<Tile> candidates)
	{
		var bestShanten = int.MaxValue;
		var bestCandidates = new List<Tile>();
		foreach (var candidate in candidates)
		{
			var clone = hand.Clone();
			clone.Discard(candidate);
			var shanten = clone.CalculateShanten();
			if (shanten < bestShanten)
			{
				bestShanten = shanten;
				bestCandidates.Clear();
				bestCandidates.Add(candidate);
			}
			else if (shanten == bestShanten)
			{
				bestCandidates.Add(candidate);
			}
		}

		foreach (var candidate in bestCandidates)
		{
			if (candidate.Suit == TileSuit.Honor || candidate.Rank is 1 or 9)
			{
				return candidate;
			}
		}

		return bestCandidates[0];
	}
}
