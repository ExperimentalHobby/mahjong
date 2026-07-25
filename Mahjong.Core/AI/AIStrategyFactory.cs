namespace Mahjong.Core.AI;

/// <summary>難易度<see cref="AIDifficulty"/>に応じた<see cref="IAIStrategy"/>の実装を生成するファクトリ。</summary>
public static class AIStrategyFactory
{
	/// <summary>
	/// <paramref name="difficulty"/>に対応する<see cref="IAIStrategy"/>を生成する。<paramref name="random"/>は
	/// <see cref="AIDifficulty.Easy"/>の牌選択にのみ使われる。
	/// </summary>
	public static IAIStrategy Create(AIDifficulty difficulty, Random random) => difficulty switch
	{
		AIDifficulty.Easy => new RandomAIStrategy(random),
		AIDifficulty.Normal => new ShantenGreedyAIStrategy(),
		AIDifficulty.Hard => new SafeShantenGreedyAIStrategy(),
		_ => throw new ArgumentOutOfRangeException(nameof(difficulty), difficulty, $"未知の{nameof(AIDifficulty)}です: {difficulty}"),
	};
}
