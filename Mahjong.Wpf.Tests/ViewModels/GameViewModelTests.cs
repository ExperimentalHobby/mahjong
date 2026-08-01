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

	/// <summary>パス条件: コンストラクタ直後、RoundInfoTextが「東1局 0本場」であること。</summary>
	[Fact]
	public void RoundInfoText_Initially_ShowsEastOneZeroHonba()
	{
		var viewModel = new GameViewModel(random: new Random(1));

		Assert.Equal("東1局 0本場", viewModel.RoundInfoText);
	}

	/// <summary>パス条件: コンストラクタ直後、CurrentTurnSeatTextが東家を示すこと。</summary>
	[Fact]
	public void CurrentTurnSeatText_Initially_ShowsEast()
	{
		var viewModel = new GameViewModel(random: new Random(1));

		Assert.Equal("現在の手番: 東家", viewModel.CurrentTurnSeatText);
	}

	/// <summary>鳴き・リーチ・カン・ツモ・九種九牌のいずれも選ばず、必ず打牌のみで手番を1つ進めるStub。</summary>
	private sealed class PassiveAIStrategy : IAIStrategy
	{
		public Tile ChooseDiscard(MahjongEngine engine) => engine.Hands[engine.CurrentTurn].ConcealedTiles[0];
		public Tile? ChooseRiichiTile(MahjongEngine engine) => null;
		public Tile? ChooseClosedKanTile(MahjongEngine engine) => null;
		public Tile? ChooseAddedKanTile(MahjongEngine engine) => null;
		public bool ShouldTsumo(MahjongEngine engine) => false;
		public bool ShouldDeclareKyuushuKyuuhai(MahjongEngine engine) => false;
		public (Tile HandTile1, Tile HandTile2)? ChoosePonTiles(MahjongEngine engine, Seat caller) => null;
		public (Tile HandTile1, Tile HandTile2)? ChooseChiTiles(MahjongEngine engine, Seat caller) => null;
		public (Tile HandTile1, Tile HandTile2, Tile HandTile3)? ChooseOpenKanTiles(MahjongEngine engine, Seat caller) => null;
		public bool ShouldRon(MahjongEngine engine, Seat caller) => false;
	}

	/// <summary>パス条件: AdvanceCommand実行後、LiveWallCountTextの残り枚数が1減ること。</summary>
	[Fact]
	public void AdvanceCommand_Execute_DecreasesLiveWallCountByOne()
	{
		var viewModel = new GameViewModel((_, _) => new PassiveAIStrategy(), new Random(1));
		var before = ExtractWallCount(viewModel.LiveWallCountText);

		viewModel.AdvanceCommand.Execute(null);

		var after = ExtractWallCount(viewModel.LiveWallCountText);
		Assert.Equal(before - 1, after);
	}

	/// <summary>パス条件: AdvanceCommand実行後、CurrentTurnSeatTextが次の座席（南家）に変わること。</summary>
	[Fact]
	public void AdvanceCommand_Execute_AdvancesCurrentTurnSeat()
	{
		var viewModel = new GameViewModel((_, _) => new PassiveAIStrategy(), new Random(1));

		viewModel.AdvanceCommand.Execute(null);

		Assert.Equal("現在の手番: 南家", viewModel.CurrentTurnSeatText);
	}

	/// <summary>パス条件: AdvanceCommand実行でいずれかのプロパティについてPropertyChangedが発火すること。</summary>
	[Fact]
	public void AdvanceCommand_Execute_RaisesPropertyChanged()
	{
		var viewModel = new GameViewModel((_, _) => new PassiveAIStrategy(), new Random(1));
		var raisedPropertyNames = new List<string?>();
		viewModel.PropertyChanged += (_, e) => raisedPropertyNames.Add(e.PropertyName);

		viewModel.AdvanceCommand.Execute(null);

		Assert.Contains(nameof(GameViewModel.CurrentTurnSeatText), raisedPropertyNames);
	}

	/// <summary>パス条件: 半荘継続中はAdvanceCommand.CanExecute()がtrueであること。</summary>
	[Fact]
	public void AdvanceCommand_MatchInProgress_CanExecuteReturnsTrue()
	{
		var viewModel = new GameViewModel(random: new Random(1));

		Assert.True(viewModel.AdvanceCommand.CanExecute(null));
	}

	private static int ExtractWallCount(string liveWallCountText) =>
		int.Parse(liveWallCountText.Replace("残り牌: ", "").Replace("枚", ""));
}
