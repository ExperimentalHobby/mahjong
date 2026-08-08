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

	/// <summary>パス条件: 人間（東家）の打牌を済ませ、CPU（南家）の手番にした状態のViewModelを返す。</summary>
	private static GameViewModel CreateViewModelWithHumanTurnCompleted()
	{
		var viewModel = new GameViewModel((_, _) => new PassiveAIStrategy(), new Random(1));
		viewModel.DiscardCommand.Execute(viewModel.DiscardableTiles[0]);
		return viewModel;
	}

	/// <summary>パス条件: AdvanceCommand実行後、LiveWallCountTextの残り枚数が1減ること。</summary>
	[Fact]
	public void AdvanceCommand_Execute_DecreasesLiveWallCountByOne()
	{
		var viewModel = CreateViewModelWithHumanTurnCompleted();
		var before = ExtractWallCount(viewModel.LiveWallCountText);

		viewModel.AdvanceCommand.Execute(null);

		var after = ExtractWallCount(viewModel.LiveWallCountText);
		Assert.Equal(before - 1, after);
	}

	/// <summary>パス条件: AdvanceCommand実行後、CurrentTurnSeatTextが次の座席（西家）に変わること。</summary>
	[Fact]
	public void AdvanceCommand_Execute_AdvancesCurrentTurnSeat()
	{
		var viewModel = CreateViewModelWithHumanTurnCompleted();

		viewModel.AdvanceCommand.Execute(null);

		Assert.Equal("現在の手番: 西家", viewModel.CurrentTurnSeatText);
	}

	/// <summary>パス条件: AdvanceCommand実行でいずれかのプロパティについてPropertyChangedが発火すること。</summary>
	[Fact]
	public void AdvanceCommand_Execute_RaisesPropertyChanged()
	{
		var viewModel = CreateViewModelWithHumanTurnCompleted();
		var raisedPropertyNames = new List<string?>();
		viewModel.PropertyChanged += (_, e) => raisedPropertyNames.Add(e.PropertyName);

		viewModel.AdvanceCommand.Execute(null);

		Assert.Contains(nameof(GameViewModel.CurrentTurnSeatText), raisedPropertyNames);
	}

	/// <summary>パス条件: CPUの手番中はAdvanceCommand.CanExecute()がtrueであること。</summary>
	[Fact]
	public void AdvanceCommand_CpuTurnInProgress_CanExecuteReturnsTrue()
	{
		var viewModel = CreateViewModelWithHumanTurnCompleted();

		Assert.True(viewModel.AdvanceCommand.CanExecute(null));
	}

	/// <summary>パス条件: 人間の手番中はAdvanceCommand.CanExecute()がfalseであること。</summary>
	[Fact]
	public void AdvanceCommand_HumanTurnInProgress_CanExecuteReturnsFalse()
	{
		var viewModel = new GameViewModel((_, _) => new PassiveAIStrategy(), new Random(1));

		Assert.False(viewModel.AdvanceCommand.CanExecute(null));
	}

	private static int ExtractWallCount(string liveWallCountText) =>
		int.Parse(liveWallCountText.Replace("残り牌: ", "").Replace("枚", ""));

	/// <summary>パス条件: コンストラクタ直後、IsHumanTurnがtrueであること（配牌の東家が最初の手番のため）。</summary>
	[Fact]
	public void IsHumanTurn_Initially_ReturnsTrue()
	{
		var viewModel = new GameViewModel((_, _) => new PassiveAIStrategy(), new Random(1));

		Assert.True(viewModel.IsHumanTurn);
	}

	/// <summary>パス条件: コンストラクタ直後、DiscardableTilesが14枚（配牌13+自動ツモ1）であること。</summary>
	[Fact]
	public void DiscardableTiles_Initially_Has14Tiles()
	{
		var viewModel = new GameViewModel((_, _) => new PassiveAIStrategy(), new Random(1));

		Assert.Equal(14, viewModel.DiscardableTiles.Count);
	}

	/// <summary>パス条件: DiscardCommand実行後、指定した牌がDiscardableTilesから消え、CurrentTurnSeatTextが南家になること。</summary>
	[Fact]
	public void DiscardCommand_Execute_RemovesTileAndAdvancesTurnToSouth()
	{
		var viewModel = new GameViewModel((_, _) => new PassiveAIStrategy(), new Random(1));
		var discardedTile = viewModel.DiscardableTiles[0];

		viewModel.DiscardCommand.Execute(discardedTile);

		Assert.Equal("現在の手番: 南家", viewModel.CurrentTurnSeatText);
		Assert.False(viewModel.IsHumanTurn);
		Assert.Empty(viewModel.DiscardableTiles);
	}

	/// <summary>パス条件: DiscardCommand実行後、AdvanceCommand.CanExecute()がtrueになること。</summary>
	[Fact]
	public void DiscardCommand_Execute_EnablesAdvanceCommand()
	{
		var viewModel = new GameViewModel((_, _) => new PassiveAIStrategy(), new Random(1));

		viewModel.DiscardCommand.Execute(viewModel.DiscardableTiles[0]);

		Assert.True(viewModel.AdvanceCommand.CanExecute(null));
	}

	/// <summary>
	/// パス条件: 人間が打牌した後、CPU3人分AdvanceCommandを実行して一巡させると、再びIsHumanTurnがtrueに戻り、
	/// DiscardableTilesが14枚に自動補充されていること（自動ツモの確認）。
	/// </summary>
	[Fact]
	public void AdvanceCommand_AfterFullRotation_ReturnsToHumanTurnWithFourteenTiles()
	{
		var viewModel = CreateViewModelWithHumanTurnCompleted();

		viewModel.AdvanceCommand.Execute(null);
		viewModel.AdvanceCommand.Execute(null);
		viewModel.AdvanceCommand.Execute(null);

		Assert.True(viewModel.IsHumanTurn);
		Assert.Equal(14, viewModel.DiscardableTiles.Count);
	}

	/// <summary>パス条件: コンストラクタ直後、SouthConcealedTilesが配牌枚数（13枚）であること（南家はまだツモっていないため）。</summary>
	[Fact]
	public void SouthConcealedTiles_Initially_Has13Tiles()
	{
		var viewModel = new GameViewModel((_, _) => new PassiveAIStrategy(), new Random(1));

		Assert.Equal(13, viewModel.SouthConcealedTiles.Count);
	}

	/// <summary>パス条件: 東家が打牌すると、EastConcealedTilesとEastDiscardTilesがHandsの内容と一致すること。</summary>
	[Fact]
	public void DiscardCommand_Execute_UpdatesEastConcealedAndDiscardTiles()
	{
		var viewModel = new GameViewModel((_, _) => new PassiveAIStrategy(), new Random(1));
		var discardedTile = viewModel.DiscardableTiles[0];

		viewModel.DiscardCommand.Execute(discardedTile);

		Assert.Equal(13, viewModel.EastConcealedTiles.Count);
		Assert.Equal([discardedTile], viewModel.EastDiscardTiles);
	}

	/// <summary>
	/// パス条件: DiscardCommand実行後、EastConcealedTilesについてPropertyChangedが発火すること
	/// （Hand.ConcealedTilesは内部のListをミュータブルに変更するだけで参照が変わらないため、
	/// RefreshProperties側で対策していないと参照比較のSetFieldが変化を検知できずUIが更新されない）。
	/// </summary>
	[Fact]
	public void DiscardCommand_Execute_RaisesPropertyChangedForEastConcealedTiles()
	{
		var viewModel = new GameViewModel((_, _) => new PassiveAIStrategy(), new Random(1));
		var discardedTile = viewModel.DiscardableTiles[0];
		var raisedPropertyNames = new List<string?>();
		viewModel.PropertyChanged += (_, e) => raisedPropertyNames.Add(e.PropertyName);

		viewModel.DiscardCommand.Execute(discardedTile);

		Assert.Contains(nameof(GameViewModel.EastConcealedTiles), raisedPropertyNames);
	}

	/// <summary>パス条件: コンストラクタ直後（手牌が和了形でない）、TsumoCommand.CanExecute()がfalseであること。</summary>
	[Fact]
	public void TsumoCommand_InitialHandNotComplete_CanExecuteReturnsFalse()
	{
		var viewModel = new GameViewModel((_, _) => new PassiveAIStrategy(), new Random(1));

		Assert.False(viewModel.TsumoCommand.CanExecute(null));
	}

	/// <summary>
	/// パス条件: 手牌に存在しない牌でDiscardCommand.Executeを呼んでも例外を投げず、手番・手牌が変化しないこと
	/// （WPFの入力イベントとレイアウト更新のタイミング次第で、既に無効な牌を指すボタンがクリックされることがあるため、
	/// ViewModel側で防御的に無視する）。
	/// </summary>
	[Fact]
	public void DiscardCommand_TileNotInHand_DoesNotThrowAndStateUnchanged()
	{
		var viewModel = new GameViewModel((_, _) => new PassiveAIStrategy(), new Random(1));
		var tileNotInHand = AllTileKinds().First(tile => !viewModel.DiscardableTiles.Contains(tile));

		var exception = Record.Exception(() => viewModel.DiscardCommand.Execute(tileNotInHand));

		Assert.Null(exception);
		Assert.True(viewModel.IsHumanTurn);
		Assert.Equal(14, viewModel.EastConcealedTiles.Count);
	}

	/// <summary>パス条件: 和了形でない状態でTsumoCommand.Executeを呼んでも例外を投げないこと。</summary>
	[Fact]
	public void TsumoCommand_HandNotComplete_ExecuteDoesNotThrow()
	{
		var viewModel = new GameViewModel((_, _) => new PassiveAIStrategy(), new Random(1));

		var exception = Record.Exception(() => viewModel.TsumoCommand.Execute(null));

		Assert.Null(exception);
	}

	/// <summary>パス条件: コンストラクタ直後（ロン宣言可能な状況でない）、RonCommand.CanExecute()がfalseであること。</summary>
	[Fact]
	public void RonCommand_InitialState_CanExecuteReturnsFalse()
	{
		var viewModel = new GameViewModel((_, _) => new PassiveAIStrategy(), new Random(1));

		Assert.False(viewModel.RonCommand.CanExecute(null));
	}

	/// <summary>パス条件: ロン宣言可能でない状態でRonCommand.Executeを呼んでも例外を投げず、Winnersが変化しないこと。</summary>
	[Fact]
	public void RonCommand_NotAvailable_ExecuteDoesNotThrowAndDoesNotWin()
	{
		var viewModel = new GameViewModel((_, _) => new PassiveAIStrategy(), new Random(1));

		var exception = Record.Exception(() => viewModel.RonCommand.Execute(null));

		Assert.Null(exception);
		Assert.Equal("", viewModel.ResultText);
	}

	/// <summary>パス条件: コンストラクタ直後（ポン宣言可能な状況でない）、PonCommand.CanExecute()がfalseであること。</summary>
	[Fact]
	public void PonCommand_InitialState_CanExecuteReturnsFalse()
	{
		var viewModel = new GameViewModel((_, _) => new PassiveAIStrategy(), new Random(1));

		Assert.False(viewModel.PonCommand.CanExecute(null));
	}

	/// <summary>パス条件: ポン宣言可能でない状態でPonCommand.Executeを呼んでも例外を投げず、東家の手牌枚数が変化しないこと。</summary>
	[Fact]
	public void PonCommand_NotAvailable_ExecuteDoesNotThrowAndHandUnchanged()
	{
		var viewModel = new GameViewModel((_, _) => new PassiveAIStrategy(), new Random(1));
		var concealedCountBefore = viewModel.EastConcealedTiles.Count;

		var exception = Record.Exception(() => viewModel.PonCommand.Execute(null));

		Assert.Null(exception);
		Assert.Equal(concealedCountBefore, viewModel.EastConcealedTiles.Count);
	}

	/// <summary>パス条件: コンストラクタ直後（チー宣言可能な状況でない）、ChiCommand.CanExecute()がfalseであること。</summary>
	[Fact]
	public void ChiCommand_InitialState_CanExecuteReturnsFalse()
	{
		var viewModel = new GameViewModel((_, _) => new PassiveAIStrategy(), new Random(1));
		var dummyCandidate = (new Tile(TileSuit.Man, 1), new Tile(TileSuit.Man, 2));

		Assert.False(viewModel.ChiCommand.CanExecute(dummyCandidate));
	}

	/// <summary>パス条件: チー宣言可能でない状態でChiCommand.Executeを呼んでも例外を投げず、東家の手牌枚数が変化しないこと。</summary>
	[Fact]
	public void ChiCommand_NotAvailable_ExecuteDoesNotThrowAndHandUnchanged()
	{
		var viewModel = new GameViewModel((_, _) => new PassiveAIStrategy(), new Random(1));
		var concealedCountBefore = viewModel.EastConcealedTiles.Count;
		var dummyCandidate = (new Tile(TileSuit.Man, 1), new Tile(TileSuit.Man, 2));

		var exception = Record.Exception(() => viewModel.ChiCommand.Execute(dummyCandidate));

		Assert.Null(exception);
		Assert.Equal(concealedCountBefore, viewModel.EastConcealedTiles.Count);
	}

	/// <summary>
	/// パス条件: コンストラクタ直後（配牌がリーチ可能な聴牌形とは限らない）、RiichiModeCommand.CanExecute()がfalseであること。
	/// </summary>
	[Fact]
	public void RiichiModeCommand_InitialState_CanExecuteReturnsFalse()
	{
		var viewModel = new GameViewModel((_, _) => new PassiveAIStrategy(), new Random(1));

		Assert.False(viewModel.RiichiModeCommand.CanExecute(null));
	}

	/// <summary>
	/// パス条件: RiichiModeCommand.CanExecute()がfalseのときExecuteを呼んでも例外を投げず、
	/// IsRiichiDeclarationPendingが変化しないこと。
	/// </summary>
	[Fact]
	public void RiichiModeCommand_NotAvailable_ExecuteDoesNotThrowAndDoesNotSetPending()
	{
		var viewModel = new GameViewModel((_, _) => new PassiveAIStrategy(), new Random(1));

		var exception = Record.Exception(() => viewModel.RiichiModeCommand.Execute(null));

		Assert.Null(exception);
		Assert.False(viewModel.IsRiichiDeclarationPending);
	}

	/// <summary>パス条件: コンストラクタ直後（暗槓可能な状況でない）、ClosedKanCommand.CanExecute()がfalseであること。</summary>
	[Fact]
	public void ClosedKanCommand_InitialState_CanExecuteReturnsFalse()
	{
		var viewModel = new GameViewModel((_, _) => new PassiveAIStrategy(), new Random(1));
		var dummyKind = new Tile(TileSuit.Man, 1);

		Assert.False(viewModel.ClosedKanCommand.CanExecute(dummyKind));
	}

	/// <summary>パス条件: 暗槓可能でない状態でClosedKanCommand.Executeを呼んでも例外を投げず、東家の手牌枚数が変化しないこと。</summary>
	[Fact]
	public void ClosedKanCommand_NotAvailable_ExecuteDoesNotThrowAndHandUnchanged()
	{
		var viewModel = new GameViewModel((_, _) => new PassiveAIStrategy(), new Random(1));
		var concealedCountBefore = viewModel.EastConcealedTiles.Count;
		var dummyKind = new Tile(TileSuit.Man, 1);

		var exception = Record.Exception(() => viewModel.ClosedKanCommand.Execute(dummyKind));

		Assert.Null(exception);
		Assert.Equal(concealedCountBefore, viewModel.EastConcealedTiles.Count);
	}

	/// <summary>パス条件: コンストラクタ直後（加槓可能な状況でない）、AddedKanCommand.CanExecute()がfalseであること。</summary>
	[Fact]
	public void AddedKanCommand_InitialState_CanExecuteReturnsFalse()
	{
		var viewModel = new GameViewModel((_, _) => new PassiveAIStrategy(), new Random(1));
		var dummyKind = new Tile(TileSuit.Man, 1);

		Assert.False(viewModel.AddedKanCommand.CanExecute(dummyKind));
	}

	/// <summary>パス条件: 加槓可能でない状態でAddedKanCommand.Executeを呼んでも例外を投げず、東家の手牌枚数が変化しないこと。</summary>
	[Fact]
	public void AddedKanCommand_NotAvailable_ExecuteDoesNotThrowAndHandUnchanged()
	{
		var viewModel = new GameViewModel((_, _) => new PassiveAIStrategy(), new Random(1));
		var concealedCountBefore = viewModel.EastConcealedTiles.Count;
		var dummyKind = new Tile(TileSuit.Man, 1);

		var exception = Record.Exception(() => viewModel.AddedKanCommand.Execute(dummyKind));

		Assert.Null(exception);
		Assert.Equal(concealedCountBefore, viewModel.EastConcealedTiles.Count);
	}

	/// <summary>
	/// パス条件: 人間の手番中（本来AdvanceCommandは無効）にExecuteを直接呼んでも例外を投げないこと
	/// （CanExecuteのUI側の再判定タイミングに関わらず、実行本体側でも人間の手番中は何もしないよう防御する）。
	/// </summary>
	[Fact]
	public void AdvanceCommand_HumanTurnInProgress_ExecuteDoesNotThrow()
	{
		var viewModel = new GameViewModel((_, _) => new PassiveAIStrategy(), new Random(1));

		var exception = Record.Exception(() => viewModel.AdvanceCommand.Execute(null));

		Assert.Null(exception);
		Assert.True(viewModel.IsHumanTurn);
	}

	private static IEnumerable<Tile> AllTileKinds()
	{
		foreach (var suit in new[] { TileSuit.Man, TileSuit.Pin, TileSuit.Sou })
		{
			for (var rank = 1; rank <= 9; rank++)
			{
				yield return new Tile(suit, rank);
			}
		}

		for (var rank = 1; rank <= 7; rank++)
		{
			yield return new Tile(TileSuit.Honor, rank);
		}
	}
}
