using Mahjong.Core.Domain;

namespace Mahjong.Core.AI;

/// <summary>
/// 危険牌判定の共通処理。難易度に関わらず再利用できるよう、<see cref="MahjongEngine"/>から独立した
/// 静的メソッドとして提供する。
/// </summary>
public static class TileSafety
{
	/// <summary>
	/// <paramref name="tile"/>が、現在リーチ宣言中の全座席に対して現物（その座席が既に捨てた牌）かどうかを
	/// 判定する。フリテンにより現物は当該座席に対して安全なことが保証される。リーチ宣言中の座席が
	/// いなければ常に<c>true</c>。
	/// </summary>
	public static bool IsGenbutsuAgainstAllRiichi(MahjongEngine engine, Tile tile)
	{
		foreach (var hand in engine.Hands.Values)
		{
			if (!hand.IsRiichi)
			{
				continue;
			}

			if (!hand.Discards.Any(discard => discard.Suit == tile.Suit && discard.Rank == tile.Rank))
			{
				return false;
			}
		}

		return true;
	}
}
