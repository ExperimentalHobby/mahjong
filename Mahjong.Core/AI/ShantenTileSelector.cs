using Mahjong.Core.Domain;

namespace Mahjong.Core.AI;

/// <summary>
/// シャンテン数最小化に基づく打牌候補の絞り込みを行う共通処理。<see cref="ShantenGreedyAIStrategy"/>と
/// <see cref="SafeShantenGreedyAIStrategy"/>で共有する。
/// </summary>
internal static class ShantenTileSelector
{
	/// <summary>
	/// <paramref name="candidates"/>の中から、<paramref name="hand"/>で仮に打牌した場合のシャンテン数が
	/// 最小になる牌を全て返す（同点が複数あれば全て含む）。
	/// </summary>
	public static IReadOnlyList<Tile> FindBestShantenTiles(Hand hand, IEnumerable<Tile> candidates)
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

		return bestCandidates;
	}

	/// <summary><paramref name="candidates"/>の中に幺九牌（老頭牌・字牌）があればその先頭を、無ければ候補の先頭を返す。</summary>
	public static Tile PreferYaochuu(IReadOnlyList<Tile> candidates)
	{
		foreach (var candidate in candidates)
		{
			if (candidate.Suit == TileSuit.Honor || candidate.Rank is 1 or 9)
			{
				return candidate;
			}
		}

		return candidates[0];
	}
}
