namespace Mahjong.Core.Domain;

/// <summary>半荘終了時の最終持ち点から、順位・順位点（ウマ・オカ）を計算する。</summary>
public static class FinalScoreCalculator
{
	private static readonly int[] DefaultUmaByRank = [15000, 5000, -5000, -15000];

	/// <summary>
	/// 座席ごとの最終持ち点<paramref name="scores"/>から、各座席の順位・順位点を計算する。順位点は
	/// (素点 − 配給原点)＋順位に応じたウマ（<paramref name="umaByRank"/>。省略時は5-10）に加え、
	/// 1位のみ(<paramref name="returnPoint"/> − 配給原点)×人数分のオカを加算する。同点の場合は
	/// 東家に近い座席（東→南→西→北）を上位とする。結果は1位から順に並んだ状態で返す。
	/// </summary>
	/// <exception cref="ArgumentException"><paramref name="umaByRank"/>の要素数が座席数と一致しない場合。</exception>
	public static IReadOnlyList<(Seat Seat, int Rank, int Points)> CalculateFinalResults(
		IReadOnlyDictionary<Seat, int> scores, int returnPoint = 30000, IReadOnlyList<int>? umaByRank = null)
	{
		var uma = umaByRank ?? DefaultUmaByRank;
		if (uma.Count != scores.Count)
		{
			throw new ArgumentException("ウマは座席数と同じ要素数を指定してください。", nameof(umaByRank));
		}

		var oka = (returnPoint - MahjongEngine.StartingScore) * scores.Count;

		var ranked = scores
			.OrderByDescending(pair => pair.Value)
			.ThenBy(pair => SeatOrder(pair.Key))
			.ToList();

		var results = new List<(Seat Seat, int Rank, int Points)>();
		for (var i = 0; i < ranked.Count; i++)
		{
			var rank = i + 1;
			var points = (ranked[i].Value - MahjongEngine.StartingScore) + uma[i] + (rank == 1 ? oka : 0);
			results.Add((ranked[i].Key, rank, points));
		}

		return results;
	}

	private static int SeatOrder(Seat seat) => seat switch
	{
		Seat.East => 0,
		Seat.South => 1,
		Seat.West => 2,
		Seat.North => 3,
		_ => throw new ArgumentOutOfRangeException(nameof(seat), seat, $"未知のSeatです: {seat}"),
	};
}
