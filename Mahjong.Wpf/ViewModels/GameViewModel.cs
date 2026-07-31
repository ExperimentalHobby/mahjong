using System.Windows.Input;
using Mahjong.Core.AI;
using Mahjong.Core.Domain;

namespace Mahjong.Wpf.ViewModels;

/// <summary>
/// 対局画面のViewModel。全座席をCPU AIが自動進行する観戦専用（表示のみ）の画面にバインドする。
/// AI・乱数の生成はコンストラクタインジェクションで受け取り、テスト時はFakeに差し替え可能にする。
/// </summary>
public sealed class GameViewModel : ViewModelBase
{
	private readonly Func<AIDifficulty, Random, IAIStrategy> _createAIStrategy;
	private readonly Random _random;
	private readonly AutoPlayDriver _autoPlayDriver;
	private readonly MahjongMatch _match;

	private string _roundInfoText = "";
	private string _currentTurnSeatText = "";
	private string _liveWallCountText = "";
	private string _resultText = "";
	private string _eastHandText = "";
	private string _eastDiscardsText = "";
	private string _eastScoreText = "";
	private string _southHandText = "";
	private string _southDiscardsText = "";
	private string _southScoreText = "";
	private string _westHandText = "";
	private string _westDiscardsText = "";
	private string _westScoreText = "";
	private string _northHandText = "";
	private string _northDiscardsText = "";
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

		var strategies = Enum.GetValues<Seat>()
			.ToDictionary(seat => seat, seat => CreateAIStrategy(AIDifficulty.Normal, _random));
		_autoPlayDriver = new AutoPlayDriver(strategies);

		AdvanceCommand = new RelayCommand(Advance, () => !_match.IsMatchOver);
		RefreshProperties();
	}

	/// <summary>注入されたAI生成デリゲートを使って、指定した難易度のCPU戦略を生成する。</summary>
	internal IAIStrategy CreateAIStrategy(AIDifficulty difficulty, Random random) => _createAIStrategy(difficulty, random);

	/// <summary>局・手番を1つ進めるコマンド。局が終了していれば次局へ進める。</summary>
	public ICommand AdvanceCommand { get; }

	/// <summary>場風・局数・本場数の表示（例: 「東1局 0本場」）。</summary>
	public string RoundInfoText { get => _roundInfoText; private set => SetField(ref _roundInfoText, value); }

	/// <summary>現在の手番の表示（例: 「現在の手番: 東家」）。</summary>
	public string CurrentTurnSeatText { get => _currentTurnSeatText; private set => SetField(ref _currentTurnSeatText, value); }

	/// <summary>生牌山の残り枚数の表示（例: 「残り牌: 70枚」）。</summary>
	public string LiveWallCountText { get => _liveWallCountText; private set => SetField(ref _liveWallCountText, value); }

	/// <summary>和了・流局・半荘終了時のメッセージ。通常は空文字。</summary>
	public string ResultText { get => _resultText; private set => SetField(ref _resultText, value); }

	/// <summary>東家の手牌・副露の表示。</summary>
	public string EastHandText { get => _eastHandText; private set => SetField(ref _eastHandText, value); }

	/// <summary>東家の捨て牌の表示。</summary>
	public string EastDiscardsText { get => _eastDiscardsText; private set => SetField(ref _eastDiscardsText, value); }

	/// <summary>東家の持ち点の表示。</summary>
	public string EastScoreText { get => _eastScoreText; private set => SetField(ref _eastScoreText, value); }

	/// <summary>南家の手牌・副露の表示。</summary>
	public string SouthHandText { get => _southHandText; private set => SetField(ref _southHandText, value); }

	/// <summary>南家の捨て牌の表示。</summary>
	public string SouthDiscardsText { get => _southDiscardsText; private set => SetField(ref _southDiscardsText, value); }

	/// <summary>南家の持ち点の表示。</summary>
	public string SouthScoreText { get => _southScoreText; private set => SetField(ref _southScoreText, value); }

	/// <summary>西家の手牌・副露の表示。</summary>
	public string WestHandText { get => _westHandText; private set => SetField(ref _westHandText, value); }

	/// <summary>西家の捨て牌の表示。</summary>
	public string WestDiscardsText { get => _westDiscardsText; private set => SetField(ref _westDiscardsText, value); }

	/// <summary>西家の持ち点の表示。</summary>
	public string WestScoreText { get => _westScoreText; private set => SetField(ref _westScoreText, value); }

	/// <summary>北家の手牌・副露の表示。</summary>
	public string NorthHandText { get => _northHandText; private set => SetField(ref _northHandText, value); }

	/// <summary>北家の捨て牌の表示。</summary>
	public string NorthDiscardsText { get => _northDiscardsText; private set => SetField(ref _northDiscardsText, value); }

	/// <summary>北家の持ち点の表示。</summary>
	public string NorthScoreText { get => _northScoreText; private set => SetField(ref _northScoreText, value); }

	private void Advance()
	{
		var engine = _match.CurrentEngine;
		if (engine.Winners.Count > 0 || engine.IsMidHandDraw || engine.IsExhaustiveDraw)
		{
			_match.AdvanceToNextHand();
		}
		else
		{
			_autoPlayDriver.AdvanceOneTurn(engine);
		}

		RefreshProperties();
	}

	private void RefreshProperties()
	{
		var engine = _match.CurrentEngine;
		RoundInfoText = $"{ToRoundWindKanji(engine.RoundWind)}{(int)engine.DealerSeat + 1}局 {engine.HonbaCount}本場";
		CurrentTurnSeatText = $"現在の手番: {ToSeatName(engine.CurrentTurn)}";
		LiveWallCountText = $"残り牌: {engine.LiveWallCount}枚";
		ResultText = BuildResultText(engine);

		EastHandText = BuildHandText(engine.Hands[Seat.East]);
		EastDiscardsText = BuildDiscardsText(engine.Hands[Seat.East]);
		EastScoreText = BuildScoreText(engine, Seat.East);

		SouthHandText = BuildHandText(engine.Hands[Seat.South]);
		SouthDiscardsText = BuildDiscardsText(engine.Hands[Seat.South]);
		SouthScoreText = BuildScoreText(engine, Seat.South);

		WestHandText = BuildHandText(engine.Hands[Seat.West]);
		WestDiscardsText = BuildDiscardsText(engine.Hands[Seat.West]);
		WestScoreText = BuildScoreText(engine, Seat.West);

		NorthHandText = BuildHandText(engine.Hands[Seat.North]);
		NorthDiscardsText = BuildDiscardsText(engine.Hands[Seat.North]);
		NorthScoreText = BuildScoreText(engine, Seat.North);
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

	private static string BuildHandText(Hand hand)
	{
		var concealed = string.Join(" ", hand.ConcealedTiles);
		var melds = string.Join(" ", hand.Melds.Select(meld => $"[{meld.Type}: {string.Join(" ", meld.Tiles)}]"));
		return melds.Length == 0 ? concealed : $"{concealed} {melds}";
	}

	private static string BuildDiscardsText(Hand hand) => string.Join(" ", hand.Discards);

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
}
