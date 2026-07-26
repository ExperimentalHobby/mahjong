using Mahjong.Core.AI;
using Mahjong.Core.Domain;
using Mahjong.Wpf.ViewModels;

namespace Mahjong.Wpf.Tests.ViewModels;

public class GameViewModelTests
{
	private sealed class FakeAIStrategy : IAIStrategy
	{
		public Tile ChooseDiscard(MahjongEngine engine) => throw new NotSupportedException();
		public Tile? ChooseRiichiTile(MahjongEngine engine) => throw new NotSupportedException();
		public Tile? ChooseClosedKanTile(MahjongEngine engine) => throw new NotSupportedException();
		public Tile? ChooseAddedKanTile(MahjongEngine engine) => throw new NotSupportedException();
		public bool ShouldTsumo(MahjongEngine engine) => throw new NotSupportedException();
		public bool ShouldDeclareKyuushuKyuuhai(MahjongEngine engine) => throw new NotSupportedException();
		public (Tile HandTile1, Tile HandTile2)? ChoosePonTiles(MahjongEngine engine, Seat caller) => throw new NotSupportedException();
		public (Tile HandTile1, Tile HandTile2)? ChooseChiTiles(MahjongEngine engine, Seat caller) => throw new NotSupportedException();
		public (Tile HandTile1, Tile HandTile2, Tile HandTile3)? ChooseOpenKanTiles(MahjongEngine engine, Seat caller) => throw new NotSupportedException();
		public bool ShouldRon(MahjongEngine engine, Seat caller) => throw new NotSupportedException();
	}

	/// <summary>パス条件: コンストラクタでFakeのAI生成デリゲートを注入した場合、CreateAIStrategyがそのFakeを返すこと。</summary>
	[Fact]
	public void CreateAIStrategy_FakeDelegateInjected_ReturnsFakeInstance()
	{
		var fake = new FakeAIStrategy();
		var viewModel = new GameViewModel((_, _) => fake);

		var strategy = viewModel.CreateAIStrategy(AIDifficulty.Normal, new Random(1));

		Assert.Same(fake, strategy);
	}

	/// <summary>パス条件: AI生成デリゲートを省略した場合、AIStrategyFactory.Createと同じ型の戦略が返ること。</summary>
	[Fact]
	public void CreateAIStrategy_NoDelegateInjected_UsesDefaultFactory()
	{
		var viewModel = new GameViewModel();

		var strategy = viewModel.CreateAIStrategy(AIDifficulty.Hard, new Random(1));

		Assert.IsType<SafeShantenGreedyAIStrategy>(strategy);
	}
}
