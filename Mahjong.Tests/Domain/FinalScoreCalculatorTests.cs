using Mahjong.Core.Domain;

namespace Mahjong.Tests.Domain;

public class FinalScoreCalculatorTests
{
	/// <summary>
	/// パス条件: 素点(東40000/南30000/西20000/北10000)・既定ウマ(5-10)・既定オカ(25000持ち30000返し)から、
	/// 各座席の順位・順位点が正しく計算されること（オカ20000点が1位にのみ加算されることも合わせて確認）。
	/// </summary>
	[Fact]
	public void CalculateFinalResults_DefaultUmaAndOka_ReturnsCorrectRanksAndPoints()
	{
		var scores = new Dictionary<Seat, int>
		{
			[Seat.East] = 40000,
			[Seat.South] = 30000,
			[Seat.West] = 20000,
			[Seat.North] = 10000,
		};

		var results = FinalScoreCalculator.CalculateFinalResults(scores);

		Assert.Equal((Seat.East, 1, 50000), results[0]);
		Assert.Equal((Seat.South, 2, 10000), results[1]);
		Assert.Equal((Seat.West, 3, -10000), results[2]);
		Assert.Equal((Seat.North, 4, -30000), results[3]);
	}

	/// <summary>パス条件: 4座席とも同点の場合、東家に近い座席（東→南→西→北）ほど上位の順位になること。</summary>
	[Fact]
	public void CalculateFinalResults_TiedScores_RanksBySeatOrderFromEast()
	{
		var scores = new Dictionary<Seat, int>
		{
			[Seat.East] = 25000,
			[Seat.South] = 25000,
			[Seat.West] = 25000,
			[Seat.North] = 25000,
		};

		var results = FinalScoreCalculator.CalculateFinalResults(scores);

		Assert.Equal(1, results.Single(r => r.Seat == Seat.East).Rank);
		Assert.Equal(2, results.Single(r => r.Seat == Seat.South).Rank);
		Assert.Equal(3, results.Single(r => r.Seat == Seat.West).Rank);
		Assert.Equal(4, results.Single(r => r.Seat == Seat.North).Rank);
	}

	/// <summary>パス条件: カスタムウマ配列（10-20）を指定した場合、既定値ではなく指定した値が使われること。</summary>
	[Fact]
	public void CalculateFinalResults_CustomUmaByRank_UsesProvidedValues()
	{
		var scores = new Dictionary<Seat, int>
		{
			[Seat.East] = 40000,
			[Seat.South] = 30000,
			[Seat.West] = 20000,
			[Seat.North] = 10000,
		};
		int[] umaByRank = [20000, 10000, -10000, -20000];

		var results = FinalScoreCalculator.CalculateFinalResults(scores, umaByRank: umaByRank);

		Assert.Equal((Seat.East, 1, 55000), results[0]);
		Assert.Equal((Seat.South, 2, 15000), results[1]);
		Assert.Equal((Seat.West, 3, -15000), results[2]);
		Assert.Equal((Seat.North, 4, -35000), results[3]);
	}

	/// <summary>パス条件: ウマ配列の要素数が4でない場合、ArgumentExceptionになること。</summary>
	[Fact]
	public void CalculateFinalResults_UmaByRankNotFourElements_Throws()
	{
		var scores = new Dictionary<Seat, int>
		{
			[Seat.East] = 25000,
			[Seat.South] = 25000,
			[Seat.West] = 25000,
			[Seat.North] = 25000,
		};
		int[] umaByRank = [15000, 5000, -5000];

		Assert.Throws<ArgumentException>(() => FinalScoreCalculator.CalculateFinalResults(scores, umaByRank: umaByRank));
	}
}
