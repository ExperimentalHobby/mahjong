using Mahjong.Core.AI;

namespace Mahjong.Tests.AI;

public class AIStrategyFactoryTests
{
	/// <summary>パス条件: AIDifficulty.Easy を指定すると RandomAIStrategy のインスタンスが返ること。</summary>
	[Fact]
	public void Create_Easy_ReturnsRandomAIStrategy()
	{
		var strategy = AIStrategyFactory.Create(AIDifficulty.Easy, new Random(1));

		Assert.IsType<RandomAIStrategy>(strategy);
	}

	/// <summary>パス条件: AIDifficulty.Normal を指定すると ShantenGreedyAIStrategy のインスタンスが返ること。</summary>
	[Fact]
	public void Create_Normal_ReturnsShantenGreedyAIStrategy()
	{
		var strategy = AIStrategyFactory.Create(AIDifficulty.Normal, new Random(1));

		Assert.IsType<ShantenGreedyAIStrategy>(strategy);
	}

	/// <summary>パス条件: AIDifficulty.Hard を指定すると SafeShantenGreedyAIStrategy のインスタンスが返ること。</summary>
	[Fact]
	public void Create_Hard_ReturnsSafeShantenGreedyAIStrategy()
	{
		var strategy = AIStrategyFactory.Create(AIDifficulty.Hard, new Random(1));

		Assert.IsType<SafeShantenGreedyAIStrategy>(strategy);
	}
}
