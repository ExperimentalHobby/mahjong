namespace Mahjong.Core.Domain;

/// <summary>
/// 翻数・符から点数（支払額）を計算する。役満（国士無双・字一色）の点数、供託（リーチ棒）・積み棒（本場）
/// による加算、流局時の聴牌払いは対象外。
/// </summary>
public static class ScoreCalculator
{
	private const int MangenBasePoints = 2000;
	private const int HanemanBasePoints = 3000;
	private const int BaimanBasePoints = 4000;
	private const int SanbaimanBasePoints = 6000;
	private const int KazoeYakumanBasePoints = 8000;
	private const int YakumanBasePoints = 8000;

	private const int DealerRonMultiplier = 6;
	private const int NonDealerRonMultiplier = 4;
	private const int DealerTsumoMultiplierFromEach = 2;
	private const int NonDealerTsumoMultiplierFromDealer = 2;
	private const int NonDealerTsumoMultiplierFromNonDealer = 1;

	private const int HonbaRonBonus = 300;
	private const int HonbaTsumoBonusPerSeat = 100;
	private const int PointsRoundingUnit = 100;

	/// <summary>
	/// 翻数・符から基本点を計算する。5翻以上は符に関わらず固定表（満貫2000／跳満3000／倍満4000／
	/// 三倍満6000／数え役満8000）を用い、1〜4翻は<c>fu * 2^(2+han)</c>で計算した上で
	/// 2000点を超える場合は満貫（2000点）に切り上げる。
	/// </summary>
	public static int CalculateBasePoints(int han, int fu)
	{
		if (han >= 13)
		{
			return KazoeYakumanBasePoints;
		}

		if (han >= 11)
		{
			return SanbaimanBasePoints;
		}

		if (han >= 8)
		{
			return BaimanBasePoints;
		}

		if (han >= 6)
		{
			return HanemanBasePoints;
		}

		if (han == 5)
		{
			return MangenBasePoints;
		}

		var basePoints = fu * (1 << (2 + han));
		return Math.Min(basePoints, MangenBasePoints);
	}

	/// <summary>
	/// ロン和了の支払額を計算する（<paramref name="isDealer"/>が<c>true</c>なら親、基本点×6。子は基本点×4。
	/// 100点未満は切り上げ）。<paramref name="honbaCount"/>（積み棒の本数）1本につき300点を追加で加算する。
	/// </summary>
	public static int CalculateRonPoints(int han, int fu, bool isDealer, int honbaCount = 0) =>
		CalculateRonPointsFromBasePoints(CalculateBasePoints(han, fu), isDealer, honbaCount);

	/// <summary>
	/// 役満のロン和了の支払額を計算する（役満<paramref name="yakumanCount"/>個につき基本点8000点×個数を基準とする。
	/// 複合役満は個数分積み上げる）。倍率・積み棒加算は<see cref="CalculateRonPoints"/>と同じ。
	/// </summary>
	public static int CalculateYakumanRonPoints(int yakumanCount, bool isDealer, int honbaCount = 0) =>
		CalculateRonPointsFromBasePoints(yakumanCount * YakumanBasePoints, isDealer, honbaCount);

	private static int CalculateRonPointsFromBasePoints(int basePoints, bool isDealer, int honbaCount)
	{
		var multiplier = isDealer ? DealerRonMultiplier : NonDealerRonMultiplier;
		return RoundUpToHundred(basePoints * multiplier) + (HonbaRonBonus * honbaCount);
	}

	/// <summary>
	/// 子のツモ和了時の支払額を計算する。親からは基本点×2、他の子からは基本点×1
	/// （それぞれ100点未満は切り上げ）。<paramref name="honbaCount"/>（積み棒の本数）1本につき
	/// 各家100点を追加で加算する。
	/// </summary>
	public static (int FromDealer, int FromNonDealer) CalculateNonDealerTsumoPoints(int han, int fu, int honbaCount = 0) =>
		CalculateNonDealerTsumoPointsFromBasePoints(CalculateBasePoints(han, fu), honbaCount);

	/// <summary>
	/// 役満の子のツモ和了時の支払額を計算する（役満<paramref name="yakumanCount"/>個につき基本点8000点×個数を
	/// 基準とする。複合役満は個数分積み上げる）。倍率・積み棒加算は<see cref="CalculateNonDealerTsumoPoints"/>と同じ。
	/// </summary>
	public static (int FromDealer, int FromNonDealer) CalculateYakumanNonDealerTsumoPoints(int yakumanCount, int honbaCount = 0) =>
		CalculateNonDealerTsumoPointsFromBasePoints(yakumanCount * YakumanBasePoints, honbaCount);

	private static (int FromDealer, int FromNonDealer) CalculateNonDealerTsumoPointsFromBasePoints(int basePoints, int honbaCount)
	{
		var honbaBonus = HonbaTsumoBonusPerSeat * honbaCount;
		return (
			RoundUpToHundred(basePoints * NonDealerTsumoMultiplierFromDealer) + honbaBonus,
			RoundUpToHundred(basePoints * NonDealerTsumoMultiplierFromNonDealer) + honbaBonus);
	}

	/// <summary>
	/// 親のツモ和了時、子1人あたりの支払額を計算する（基本点×2、100点未満は切り上げ）。
	/// <paramref name="honbaCount"/>（積み棒の本数）1本につき各家100点を追加で加算する。
	/// </summary>
	public static int CalculateDealerTsumoPointsFromEach(int han, int fu, int honbaCount = 0) =>
		CalculateDealerTsumoPointsFromEachFromBasePoints(CalculateBasePoints(han, fu), honbaCount);

	/// <summary>
	/// 役満の親のツモ和了時、子1人あたりの支払額を計算する（役満<paramref name="yakumanCount"/>個につき
	/// 基本点8000点×個数を基準とする。複合役満は個数分積み上げる）。
	/// 倍率・積み棒加算は<see cref="CalculateDealerTsumoPointsFromEach"/>と同じ。
	/// </summary>
	public static int CalculateYakumanDealerTsumoPointsFromEach(int yakumanCount, int honbaCount = 0) =>
		CalculateDealerTsumoPointsFromEachFromBasePoints(yakumanCount * YakumanBasePoints, honbaCount);

	private static int CalculateDealerTsumoPointsFromEachFromBasePoints(int basePoints, int honbaCount) =>
		RoundUpToHundred(basePoints * DealerTsumoMultiplierFromEach) + (HonbaTsumoBonusPerSeat * honbaCount);

	/// <summary>
	/// 荒牌流局時、聴牌者が<paramref name="tenpaiCount"/>人いる場合の1人あたりの授受額を計算する
	/// （聴牌者が受け取る額・ノーテン者が支払う額の組。0人・4人は(0,0)、1人は(3000,1000)、
	/// 2人は(1500,1500)、3人は(1000,3000)）。
	/// </summary>
	/// <exception cref="ArgumentOutOfRangeException"><paramref name="tenpaiCount"/>が0〜4の範囲外の場合。</exception>
	public static (int PerTenpaiGain, int PerNotenLoss) CalculateExhaustiveDrawPayments(int tenpaiCount) => tenpaiCount switch
	{
		0 or 4 => (0, 0),
		1 => (3000, 1000),
		2 => (1500, 1500),
		3 => (1000, 3000),
		_ => throw new ArgumentOutOfRangeException(nameof(tenpaiCount), tenpaiCount, "聴牌人数は0〜4の範囲で指定してください。"),
	};

	private static int RoundUpToHundred(int points) =>
		(points + PointsRoundingUnit - 1) / PointsRoundingUnit * PointsRoundingUnit;
}
