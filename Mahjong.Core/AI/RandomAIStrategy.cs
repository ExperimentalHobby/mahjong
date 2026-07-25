using Mahjong.Core.Domain;

namespace Mahjong.Core.AI;

/// <summary>
/// 打牌をランダムに選ぶ、最も弱いCPU戦略（難易度「簡単」）。打牌以外の判断（リーチ・暗槓・加槓・ロン・
/// ツモ・九種九牌・鳴きなし）は<see cref="ShantenGreedyAIStrategy"/>と同じ。
/// </summary>
public sealed class RandomAIStrategy : IAIStrategy
{
	private readonly Random _random;

	/// <summary>牌選択に使う乱数生成器<paramref name="random"/>を受け取ってこの戦略を生成する。</summary>
	public RandomAIStrategy(Random random)
	{
		_random = random;
	}

	/// <inheritdoc/>
	public Tile ChooseDiscard(MahjongEngine engine)
	{
		var hand = engine.Hands[engine.CurrentTurn];
		if (hand.IsRiichi)
		{
			return hand.ConcealedTiles[^1];
		}

		return hand.ConcealedTiles[_random.Next(hand.ConcealedTiles.Count)];
	}

	/// <inheritdoc/>
	public Tile? ChooseRiichiTile(MahjongEngine engine)
	{
		var candidates = engine.Hands[engine.CurrentTurn].GetRiichiCandidates();
		return candidates.Count > 0 ? candidates[0] : null;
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
}
