namespace Mahjong.Core.AI;

/// <summary>CPU戦略の難易度。</summary>
public enum AIDifficulty
{
	/// <summary>簡単。打牌をランダムに選ぶ。</summary>
	Easy,

	/// <summary>普通。シャンテン数最小化の貪欲法で打牌を選ぶ。</summary>
	Normal,

	/// <summary>難しい。シャンテン数最小化に加え、リーチ中の他家に対する危険牌回避を行う。</summary>
	Hard,
}
