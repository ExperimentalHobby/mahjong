using System.Windows.Input;
using Mahjong.Core.AI;
using Mahjong.Core.Domain;

namespace Mahjong.Wpf.ViewModels;

/// <summary>
/// 対局画面のViewModel。東家を人間プレイヤーとし、南家・西家・北家はCPU AIが自動進行する。
/// 人間側は打牌・ツモ・ロン・ポン・チー・リーチ・暗槓・加槓の選択が対象
/// （大明槓・九種九牌は対象外、常に見送り扱いになる）。
/// AI・乱数の生成はコンストラクタインジェクションで受け取り、テスト時はFakeに差し替え可能にする。
/// </summary>
public sealed class GameViewModel : ViewModelBase
{
	/// <summary>人間プレイヤーが担当する座席。</summary>
	private const Seat HumanSeat = Seat.East;

	private readonly Func<AIDifficulty, Random, IAIStrategy> _createAIStrategy;
	private readonly Random _random;
	private readonly AutoPlayDriver _autoPlayDriver;
	private readonly MahjongMatch _match;
	private readonly RelayCommand _advanceCommand;
	private readonly RelayCommand<Tile> _discardCommand;
	private readonly RelayCommand _tsumoCommand;
	private readonly RelayCommand _ronCommand;
	private readonly RelayCommand _ponCommand;
	private readonly RelayCommand<(Tile HandTile1, Tile HandTile2)> _chiCommand;
	private readonly RelayCommand _riichiModeCommand;
	private readonly RelayCommand<Tile> _closedKanCommand;
	private readonly RelayCommand<Tile> _addedKanCommand;
	private IReadOnlyList<Seat> _pendingAiRonCallers = [];

	private string _roundInfoText = "";
	private string _currentTurnSeatText = "";
	private string _liveWallCountText = "";
	private string _resultText = "";
	private string _advanceButtonText = "次へ";
	private string _riichiModeButtonText = "リーチ";
	private bool _isHumanTurn;
	private bool _isHumanRonAvailable;
	private bool _isHumanPonAvailable;
	private bool _isHumanChiAvailable;
	private bool _isHumanRiichiAvailable;
	private bool _isRiichiDeclarationPending;
	private bool _isHumanClosedKanAvailable;
	private bool _isHumanAddedKanAvailable;
	private IReadOnlyList<(Tile HandTile1, Tile HandTile2)> _chiCandidates = [];
	private IReadOnlyList<Tile> _riichiCandidates = [];
	private IReadOnlyList<Tile> _closedKanCandidates = [];
	private IReadOnlyList<Tile> _addedKanCandidates = [];
	private IReadOnlyList<Tile> _discardableTiles = [];
	private IReadOnlyList<Tile> _eastConcealedTiles = [];
	private IReadOnlyList<Meld> _eastMelds = [];
	private IReadOnlyList<Tile> _eastDiscardTiles = [];
	private string _eastScoreText = "";
	private IReadOnlyList<Tile> _southConcealedTiles = [];
	private IReadOnlyList<Meld> _southMelds = [];
	private IReadOnlyList<Tile> _southDiscardTiles = [];
	private string _southScoreText = "";
	private IReadOnlyList<Tile> _westConcealedTiles = [];
	private IReadOnlyList<Meld> _westMelds = [];
	private IReadOnlyList<Tile> _westDiscardTiles = [];
	private string _westScoreText = "";
	private IReadOnlyList<Tile> _northConcealedTiles = [];
	private IReadOnlyList<Meld> _northMelds = [];
	private IReadOnlyList<Tile> _northDiscardTiles = [];
	private string _northScoreText = "";

	/// <summary>
	/// AI生成デリゲート<paramref name="createAIStrategy"/>・乱数<paramref name="random"/>を受け取ってこのViewModelを生成する。
	/// 省略時はそれぞれ<see cref="AIStrategyFactory.Create"/>・<c>new Random()</c>を使う。
	/// </summary>
	public GameViewModel(Func<AIDifficulty, Random, IAIStrategy>? createAIStrategy = null, Random? random = null)
	{
		_createAIStrategy = createAIStrategy ?? AIStrategyFactory.Create;
		_random = random ?? new Random();
		_match = MahjongMatch.Start(_random);

		var strategies = Enum.GetValues<Seat>().ToDictionary(
			seat => seat,
			seat => seat == HumanSeat
				? (IAIStrategy)new PassiveHumanPlaceholderStrategy()
				: CreateAIStrategy(AIDifficulty.Normal, _random));
		_autoPlayDriver = new AutoPlayDriver(strategies);

		_advanceCommand = new RelayCommand(Advance, () => !_match.IsMatchOver && !IsHumanTurn);
		_discardCommand = new RelayCommand<Tile>(
			Discard,
			tile => IsHumanTurn && !_match.CurrentEngine.IsKuikaeForbidden(tile) && (!IsRiichiDeclarationPending || RiichiCandidates.Contains(tile)));
		_tsumoCommand = new RelayCommand(Tsumo, () => IsHumanTurn && _match.CurrentEngine.CanTsumo());
		_ronCommand = new RelayCommand(Ron, () => IsHumanRonAvailable);
		_ponCommand = new RelayCommand(Pon, () => IsHumanPonAvailable);
		_chiCommand = new RelayCommand<(Tile HandTile1, Tile HandTile2)>(Chi, candidate => IsHumanChiAvailable && ChiCandidates.Contains(candidate));
		_riichiModeCommand = new RelayCommand(ToggleRiichiMode, () => IsHumanRiichiAvailable || IsRiichiDeclarationPending);
		_closedKanCommand = new RelayCommand<Tile>(ClosedKan, kind => IsHumanClosedKanAvailable && ClosedKanCandidates.Contains(kind));
		_addedKanCommand = new RelayCommand<Tile>(AddedKan, kind => IsHumanAddedKanAvailable && AddedKanCandidates.Contains(kind));
		DrawForHumanIfNeeded();
		RefreshProperties();
	}

	/// <summary>注入されたAI生成デリゲートを使って、指定した難易度のCPU戦略を生成する。</summary>
	internal IAIStrategy CreateAIStrategy(AIDifficulty difficulty, Random random) => _createAIStrategy(difficulty, random);

	/// <summary>局・手番を1つ進めるコマンド。局が終了していれば次局へ進める。人間の手番中は実行できない。</summary>
	public ICommand AdvanceCommand => _advanceCommand;

	/// <summary>人間プレイヤーが牌を選んで打牌するコマンド。人間の手番中のみ実行できる。</summary>
	public ICommand DiscardCommand => _discardCommand;

	/// <summary>人間プレイヤーがツモ和了を宣言するコマンド。人間の手番かつ和了形のときのみ実行できる。</summary>
	public ICommand TsumoCommand => _tsumoCommand;

	/// <summary>人間プレイヤーがロン和了を宣言するコマンド。<see cref="IsHumanRonAvailable"/>のときのみ実行できる。</summary>
	public ICommand RonCommand => _ronCommand;

	/// <summary>人間プレイヤーがポンを宣言するコマンド。<see cref="IsHumanPonAvailable"/>のときのみ実行できる。</summary>
	public ICommand PonCommand => _ponCommand;

	/// <summary>
	/// 人間プレイヤーがチーを宣言するコマンド。<see cref="IsHumanChiAvailable"/>かつ<see cref="ChiCandidates"/>に
	/// 含まれる組み合わせを引数に渡したときのみ実行できる。
	/// </summary>
	public ICommand ChiCommand => _chiCommand;

	/// <summary>
	/// 人間プレイヤーが「リーチ」ボタンでリーチ宣言モードの切り替え（開始／取消）を行うコマンド。
	/// <see cref="IsHumanRiichiAvailable"/>で開始でき、<see cref="IsRiichiDeclarationPending"/>中は取消として実行できる。
	/// </summary>
	public ICommand RiichiModeCommand => _riichiModeCommand;

	/// <summary>
	/// 人間プレイヤーが暗槓を宣言するコマンド。<see cref="IsHumanClosedKanAvailable"/>かつ
	/// <see cref="ClosedKanCandidates"/>に含まれる牌の種類を引数に渡したときのみ実行できる。
	/// </summary>
	public ICommand ClosedKanCommand => _closedKanCommand;

	/// <summary>
	/// 人間プレイヤーが加槓を宣言するコマンド。<see cref="IsHumanAddedKanAvailable"/>かつ
	/// <see cref="AddedKanCandidates"/>に含まれる牌の種類を引数に渡したときのみ実行できる。
	/// </summary>
	public ICommand AddedKanCommand => _addedKanCommand;

	/// <summary>場風・局数・本場数の表示（例: 「東1局 0本場」）。</summary>
	public string RoundInfoText { get => _roundInfoText; private set => SetField(ref _roundInfoText, value); }

	/// <summary>現在の手番の表示（例: 「現在の手番: 東家」）。</summary>
	public string CurrentTurnSeatText { get => _currentTurnSeatText; private set => SetField(ref _currentTurnSeatText, value); }

	/// <summary>生牌山の残り枚数の表示（例: 「残り牌: 70枚」）。</summary>
	public string LiveWallCountText { get => _liveWallCountText; private set => SetField(ref _liveWallCountText, value); }

	/// <summary>和了・流局・半荘終了時のメッセージ。通常は空文字。</summary>
	public string ResultText { get => _resultText; private set => SetField(ref _resultText, value); }

	/// <summary>「次へ」ボタンの表示テキスト。人間のロン宣言待ち中は「見送る」になる。</summary>
	public string AdvanceButtonText { get => _advanceButtonText; private set => SetField(ref _advanceButtonText, value); }

	/// <summary>現在の手番が人間プレイヤー（東家）かどうか。</summary>
	public bool IsHumanTurn { get => _isHumanTurn; private set => SetField(ref _isHumanTurn, value); }

	/// <summary>
	/// 人間プレイヤーが直前の他家の打牌に対してロンを宣言できるかどうか。
	/// この状態の間、<see cref="AdvanceCommand"/>を実行すると宣言を見送ったものとして扱われる。
	/// </summary>
	public bool IsHumanRonAvailable { get => _isHumanRonAvailable; private set => SetField(ref _isHumanRonAvailable, value); }

	/// <summary>
	/// 人間プレイヤーが直前の他家の打牌に対してポンを宣言できるかどうか。
	/// この状態の間、<see cref="AdvanceCommand"/>を実行すると宣言を見送ったものとして扱われる。
	/// </summary>
	public bool IsHumanPonAvailable { get => _isHumanPonAvailable; private set => SetField(ref _isHumanPonAvailable, value); }

	/// <summary>
	/// 人間プレイヤーが直前の他家（上家）の打牌に対してチーを宣言できるかどうか。
	/// この状態の間、<see cref="AdvanceCommand"/>を実行すると宣言を見送ったものとして扱われる。
	/// </summary>
	public bool IsHumanChiAvailable { get => _isHumanChiAvailable; private set => SetField(ref _isHumanChiAvailable, value); }

	/// <summary>
	/// <see cref="IsHumanChiAvailable"/>が<c>true</c>のとき、チーに使える手牌2枚の組み合わせの一覧。
	/// 低め・中め・高めの複数パターンに該当する場合は複数件になる。
	/// </summary>
	public IReadOnlyList<(Tile HandTile1, Tile HandTile2)> ChiCandidates { get => _chiCandidates; private set => SetField(ref _chiCandidates, value); }

	/// <summary>人間プレイヤーの手番中、まだリーチしておらずリーチ宣言できるかどうか。</summary>
	public bool IsHumanRiichiAvailable { get => _isHumanRiichiAvailable; private set => SetField(ref _isHumanRiichiAvailable, value); }

	/// <summary><see cref="IsHumanRiichiAvailable"/>が<c>true</c>のとき、リーチとして打牌可能な牌の一覧。</summary>
	public IReadOnlyList<Tile> RiichiCandidates { get => _riichiCandidates; private set => SetField(ref _riichiCandidates, value); }

	/// <summary>
	/// 「リーチ」ボタンが押され、次の打牌をリーチ宣言として扱う状態かどうか。
	/// この状態の間、<see cref="DiscardCommand"/>は<see cref="RiichiCandidates"/>に含まれる牌のみ実行できる。
	/// </summary>
	public bool IsRiichiDeclarationPending { get => _isRiichiDeclarationPending; private set => SetField(ref _isRiichiDeclarationPending, value); }

	/// <summary>「リーチ」ボタンの表示テキスト。宣言待ち中は取消であることを示す表示になる。</summary>
	public string RiichiModeButtonText { get => _riichiModeButtonText; private set => SetField(ref _riichiModeButtonText, value); }

	/// <summary>人間プレイヤーの手番中、暗槓を宣言できるかどうか。</summary>
	public bool IsHumanClosedKanAvailable { get => _isHumanClosedKanAvailable; private set => SetField(ref _isHumanClosedKanAvailable, value); }

	/// <summary><see cref="IsHumanClosedKanAvailable"/>が<c>true</c>のとき、暗槓できる牌の種類の一覧。</summary>
	public IReadOnlyList<Tile> ClosedKanCandidates { get => _closedKanCandidates; private set => SetField(ref _closedKanCandidates, value); }

	/// <summary>人間プレイヤーの手番中、加槓を宣言できるかどうか。</summary>
	public bool IsHumanAddedKanAvailable { get => _isHumanAddedKanAvailable; private set => SetField(ref _isHumanAddedKanAvailable, value); }

	/// <summary><see cref="IsHumanAddedKanAvailable"/>が<c>true</c>のとき、加槓できる牌の種類の一覧。</summary>
	public IReadOnlyList<Tile> AddedKanCandidates { get => _addedKanCandidates; private set => SetField(ref _addedKanCandidates, value); }

	/// <summary>人間プレイヤーの手番中、打牌として選べる牌の一覧。手番でない場合は空。</summary>
	public IReadOnlyList<Tile> DiscardableTiles { get => _discardableTiles; private set => SetField(ref _discardableTiles, value); }

	/// <summary>東家の手牌（画像表示用）。</summary>
	public IReadOnlyList<Tile> EastConcealedTiles { get => _eastConcealedTiles; private set => SetField(ref _eastConcealedTiles, value); }

	/// <summary>東家の副露（画像表示用）。副露が無ければ空。</summary>
	public IReadOnlyList<Meld> EastMelds { get => _eastMelds; private set => SetField(ref _eastMelds, value); }

	/// <summary>東家の捨て牌（画像表示用）。</summary>
	public IReadOnlyList<Tile> EastDiscardTiles { get => _eastDiscardTiles; private set => SetField(ref _eastDiscardTiles, value); }

	/// <summary>東家の持ち点の表示。</summary>
	public string EastScoreText { get => _eastScoreText; private set => SetField(ref _eastScoreText, value); }

	/// <summary>南家の手牌（画像表示用）。</summary>
	public IReadOnlyList<Tile> SouthConcealedTiles { get => _southConcealedTiles; private set => SetField(ref _southConcealedTiles, value); }

	/// <summary>南家の副露（画像表示用）。副露が無ければ空。</summary>
	public IReadOnlyList<Meld> SouthMelds { get => _southMelds; private set => SetField(ref _southMelds, value); }

	/// <summary>南家の捨て牌（画像表示用）。</summary>
	public IReadOnlyList<Tile> SouthDiscardTiles { get => _southDiscardTiles; private set => SetField(ref _southDiscardTiles, value); }

	/// <summary>南家の持ち点の表示。</summary>
	public string SouthScoreText { get => _southScoreText; private set => SetField(ref _southScoreText, value); }

	/// <summary>西家の手牌（画像表示用）。</summary>
	public IReadOnlyList<Tile> WestConcealedTiles { get => _westConcealedTiles; private set => SetField(ref _westConcealedTiles, value); }

	/// <summary>西家の副露（画像表示用）。副露が無ければ空。</summary>
	public IReadOnlyList<Meld> WestMelds { get => _westMelds; private set => SetField(ref _westMelds, value); }

	/// <summary>西家の捨て牌（画像表示用）。</summary>
	public IReadOnlyList<Tile> WestDiscardTiles { get => _westDiscardTiles; private set => SetField(ref _westDiscardTiles, value); }

	/// <summary>西家の持ち点の表示。</summary>
	public string WestScoreText { get => _westScoreText; private set => SetField(ref _westScoreText, value); }

	/// <summary>北家の手牌（画像表示用）。</summary>
	public IReadOnlyList<Tile> NorthConcealedTiles { get => _northConcealedTiles; private set => SetField(ref _northConcealedTiles, value); }

	/// <summary>北家の副露（画像表示用）。副露が無ければ空。</summary>
	public IReadOnlyList<Meld> NorthMelds { get => _northMelds; private set => SetField(ref _northMelds, value); }

	/// <summary>北家の捨て牌（画像表示用）。</summary>
	public IReadOnlyList<Tile> NorthDiscardTiles { get => _northDiscardTiles; private set => SetField(ref _northDiscardTiles, value); }

	/// <summary>北家の持ち点の表示。</summary>
	public string NorthScoreText { get => _northScoreText; private set => SetField(ref _northScoreText, value); }

	/// <summary>
	/// 各コマンドの実行本体。WPFはボタンの入力イベントとレイアウト更新（<see cref="RelayCommand.CanExecuteChanged"/>
	/// に基づく再判定）のタイミングがずれることがあり、既に無効になったはずの操作がここまで届く場合がある。
	/// そのため<c>CanExecute</c>と同じ前提条件をここでも再確認し、満たさなければ何もしない。
	/// </summary>
	private void Advance()
	{
		if (_match.IsMatchOver || IsHumanTurn)
		{
			return;
		}

		if (IsHumanRonAvailable)
		{
			ResolvePendingRon(declareHumanRon: false);
			DrawForHumanIfNeeded();
			RefreshProperties();
			return;
		}

		if (IsHumanPonAvailable || IsHumanChiAvailable)
		{
			ClearPendingNakiState();
			DrawForHumanIfNeeded();
			RefreshProperties();
			return;
		}

		var engine = _match.CurrentEngine;
		if (engine.Winners.Count > 0 || engine.IsMidHandDraw || engine.IsExhaustiveDraw)
		{
			_match.AdvanceToNextHand();
		}
		else
		{
			_autoPlayDriver.AdvanceUntilDiscard(engine);
			if (engine.Winners.Count == 0 && !engine.IsMidHandDraw && engine.CanRon(HumanSeat))
			{
				_pendingAiRonCallers = _autoPlayDriver.DetermineAiRonCallers(engine);
				IsHumanRonAvailable = true;
				RefreshProperties();
				return;
			}

			_autoPlayDriver.ResolveRon(engine);

			if (engine.Winners.Count == 0)
			{
				var chiCandidates = engine.GetChiCandidates(HumanSeat);
				var canPon = engine.CanPon(HumanSeat);
				if (canPon || chiCandidates.Count > 0)
				{
					IsHumanPonAvailable = canPon;
					IsHumanChiAvailable = chiCandidates.Count > 0;
					ChiCandidates = chiCandidates;
					RefreshProperties();
					return;
				}
			}
		}

		DrawForHumanIfNeeded();
		RefreshProperties();
	}

	/// <summary>ポン・チーの保留状態（宣言待ち）をクリアする。どちらかを宣言した場合、または両方を見送った場合に呼ぶ。</summary>
	private void ClearPendingNakiState()
	{
		IsHumanPonAvailable = false;
		IsHumanChiAvailable = false;
		ChiCandidates = [];
	}

	private void Discard(Tile tile)
	{
		if (!IsHumanTurn || !_match.CurrentEngine.Hands[HumanSeat].ConcealedTiles.Contains(tile))
		{
			return;
		}

		if (_match.CurrentEngine.IsKuikaeForbidden(tile))
		{
			return;
		}

		if (IsRiichiDeclarationPending && !RiichiCandidates.Contains(tile))
		{
			return;
		}

		var engine = _match.CurrentEngine;
		if (IsRiichiDeclarationPending)
		{
			engine.Riichi(tile);
			IsRiichiDeclarationPending = false;
		}
		else
		{
			engine.Discard(tile);
		}

		_autoPlayDriver.ResolveRon(engine);
		DrawForHumanIfNeeded();
		RefreshProperties();
	}

	private void ClosedKan(Tile kind)
	{
		if (!IsHumanClosedKanAvailable || !ClosedKanCandidates.Contains(kind))
		{
			return;
		}

		var engine = _match.CurrentEngine;
		var matchingTiles = engine.Hands[HumanSeat].ConcealedTiles
			.Where(tile => tile.Suit == kind.Suit && tile.Rank == kind.Rank)
			.Take(4)
			.ToList();
		engine.CallClosedKan(matchingTiles[0], matchingTiles[1], matchingTiles[2], matchingTiles[3]);
		RefreshProperties();
	}

	private void AddedKan(Tile kind)
	{
		if (!IsHumanAddedKanAvailable || !AddedKanCandidates.Contains(kind))
		{
			return;
		}

		var engine = _match.CurrentEngine;
		engine.CallAddedKan(kind);
		_autoPlayDriver.ResolveRon(engine);
		if (engine.Winners.Count == 0)
		{
			engine.ResolveAddedKan();
		}

		RefreshProperties();
	}

	private void ToggleRiichiMode()
	{
		if (!IsHumanRiichiAvailable && !IsRiichiDeclarationPending)
		{
			return;
		}

		IsRiichiDeclarationPending = !IsRiichiDeclarationPending;
		RefreshProperties();
	}

	private void Tsumo()
	{
		if (!IsHumanTurn || !_match.CurrentEngine.CanTsumo())
		{
			return;
		}

		_match.CurrentEngine.CallTsumo();
		RefreshProperties();
	}

	private void Ron()
	{
		if (!IsHumanRonAvailable)
		{
			return;
		}

		ResolvePendingRon(declareHumanRon: true);
		RefreshProperties();
	}

	private void Pon()
	{
		if (!IsHumanPonAvailable)
		{
			return;
		}

		var engine = _match.CurrentEngine;
		var claimedTile = engine.LastDiscard!.Value.Tile;
		var handTiles = engine.Hands[HumanSeat].ConcealedTiles
			.Where(tile => tile.Suit == claimedTile.Suit && tile.Rank == claimedTile.Rank)
			.Take(2)
			.ToList();
		engine.CallPon(HumanSeat, handTiles[0], handTiles[1]);
		ClearPendingNakiState();
		RefreshProperties();
	}

	private void Chi((Tile HandTile1, Tile HandTile2) candidate)
	{
		if (!IsHumanChiAvailable || !ChiCandidates.Contains(candidate))
		{
			return;
		}

		var engine = _match.CurrentEngine;
		engine.CallChi(HumanSeat, candidate.HandTile1, candidate.HandTile2);
		ClearPendingNakiState();
		RefreshProperties();
	}

	/// <summary>
	/// 保留していた他家のロン判定を解決する。<paramref name="declareHumanRon"/>が<c>true</c>の場合は
	/// 人間の座席も加えて<see cref="MahjongEngine.CallRon(IReadOnlyList{Seat})"/>を呼ぶ
	/// （3人同時ロンになる場合は三家和として既存エンジンの流局判定にそのまま従う）。
	/// </summary>
	private void ResolvePendingRon(bool declareHumanRon)
	{
		IReadOnlyList<Seat> callers = declareHumanRon ? [.. _pendingAiRonCallers, HumanSeat] : _pendingAiRonCallers;
		if (callers.Count > 0)
		{
			_match.CurrentEngine.CallRon(callers);
		}

		_pendingAiRonCallers = [];
		IsHumanRonAvailable = false;
	}

	/// <summary>
	/// 手番が人間プレイヤー（<see cref="HumanSeat"/>）に回ってきており、まだツモ牌が無ければツモる
	/// （人間が打牌を選べる状態を自動的に整える）。
	/// </summary>
	private void DrawForHumanIfNeeded()
	{
		var engine = _match.CurrentEngine;
		if (engine.Winners.Count == 0 && !engine.IsMidHandDraw && !engine.IsExhaustiveDraw &&
			engine.CurrentTurn == HumanSeat && !engine.Hands[HumanSeat].HasPendingTile)
		{
			engine.DrawForCurrentPlayer();
		}
	}

	private void RefreshProperties()
	{
		var engine = _match.CurrentEngine;
		RoundInfoText = $"{ToRoundWindKanji(engine.RoundWind)}{(int)engine.DealerSeat + 1}局 {engine.HonbaCount}本場";
		CurrentTurnSeatText = $"現在の手番: {ToSeatName(engine.CurrentTurn)}";
		LiveWallCountText = $"残り牌: {engine.LiveWallCount}枚";
		ResultText = BuildResultText(engine);
		AdvanceButtonText = IsHumanRonAvailable || IsHumanPonAvailable || IsHumanChiAvailable ? "見送る" : "次へ";
		IsHumanTurn = engine.Winners.Count == 0 && !engine.IsMidHandDraw && !engine.IsExhaustiveDraw &&
			engine.CurrentTurn == HumanSeat && engine.Hands[HumanSeat].HasPendingTile;
		DiscardableTiles = IsHumanTurn ? [.. engine.Hands[HumanSeat].ConcealedTiles] : [];
		IsHumanRiichiAvailable = IsHumanTurn && !engine.Hands[HumanSeat].IsRiichi && engine.CanRiichi();
		RiichiCandidates = IsHumanRiichiAvailable ? engine.Hands[HumanSeat].GetRiichiCandidates() : [];
		if (!IsHumanTurn)
		{
			IsRiichiDeclarationPending = false;
		}

		RiichiModeButtonText = IsRiichiDeclarationPending ? "リーチ中（取消）" : "リーチ";
		IsHumanClosedKanAvailable = IsHumanTurn && engine.CanClosedKan();
		ClosedKanCandidates = IsHumanClosedKanAvailable ? engine.Hands[HumanSeat].GetClosedKanCandidates() : [];
		IsHumanAddedKanAvailable = IsHumanTurn && engine.CanAddedKan();
		AddedKanCandidates = IsHumanAddedKanAvailable ? engine.Hands[HumanSeat].GetAddedKanCandidates() : [];

		EastConcealedTiles = [.. engine.Hands[Seat.East].ConcealedTiles];
		EastMelds = [.. engine.Hands[Seat.East].Melds];
		EastDiscardTiles = [.. engine.Hands[Seat.East].Discards];
		EastScoreText = BuildScoreText(engine, Seat.East);

		SouthConcealedTiles = [.. engine.Hands[Seat.South].ConcealedTiles];
		SouthMelds = [.. engine.Hands[Seat.South].Melds];
		SouthDiscardTiles = [.. engine.Hands[Seat.South].Discards];
		SouthScoreText = BuildScoreText(engine, Seat.South);

		WestConcealedTiles = [.. engine.Hands[Seat.West].ConcealedTiles];
		WestMelds = [.. engine.Hands[Seat.West].Melds];
		WestDiscardTiles = [.. engine.Hands[Seat.West].Discards];
		WestScoreText = BuildScoreText(engine, Seat.West);

		NorthConcealedTiles = [.. engine.Hands[Seat.North].ConcealedTiles];
		NorthMelds = [.. engine.Hands[Seat.North].Melds];
		NorthDiscardTiles = [.. engine.Hands[Seat.North].Discards];
		NorthScoreText = BuildScoreText(engine, Seat.North);

		_advanceCommand.RaiseCanExecuteChanged();
		_discardCommand.RaiseCanExecuteChanged();
		_tsumoCommand.RaiseCanExecuteChanged();
		_ronCommand.RaiseCanExecuteChanged();
		_ponCommand.RaiseCanExecuteChanged();
		_chiCommand.RaiseCanExecuteChanged();
		_riichiModeCommand.RaiseCanExecuteChanged();
		_closedKanCommand.RaiseCanExecuteChanged();
		_addedKanCommand.RaiseCanExecuteChanged();
	}

	private string BuildResultText(MahjongEngine engine)
	{
		if (engine.Winners.Count > 0)
		{
			var winners = string.Join("、", engine.Winners.Select(ToSeatName));
			return $"{winners} 和了（{string.Join("、", engine.Winners.Select(seat => $"{engine.WinningPoints[seat]}点"))}）";
		}

		if (engine.IsMidHandDraw || engine.IsExhaustiveDraw)
		{
			return "流局";
		}

		return _match.IsMatchOver ? "半荘終了" : "";
	}

	private static string BuildScoreText(MahjongEngine engine, Seat seat) => $"{engine.Scores[seat]}点";

	private static string ToSeatName(Seat seat) => seat switch
	{
		Seat.East => "東家",
		Seat.South => "南家",
		Seat.West => "西家",
		Seat.North => "北家",
		_ => throw new InvalidOperationException($"未知のSeatです: {seat}"),
	};

	private static string ToRoundWindKanji(Seat seat) => seat switch
	{
		Seat.East => "東",
		Seat.South => "南",
		Seat.West => "西",
		Seat.North => "北",
		_ => throw new InvalidOperationException($"未知のSeatです: {seat}"),
	};

	/// <summary>
	/// 人間プレイヤーの座席分の<see cref="IAIStrategy"/>エントリを埋めるためのプレースホルダー。
	/// <see cref="AutoPlayDriver"/>は全座席分の戦略を必要とするが（他家のロン判定で参照するため）、
	/// 人間の手番自体は<see cref="AutoPlayDriver"/>に渡さないため、打牌・ツモ等の選択が実際に
	/// 呼ばれることはない。ロン判定のみ常に見送る。
	/// </summary>
	private sealed class PassiveHumanPlaceholderStrategy : IAIStrategy
	{
		public Tile ChooseDiscard(MahjongEngine engine) => throw new NotSupportedException();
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
}
