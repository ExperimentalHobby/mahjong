namespace Mahjong.Core.Domain;

/// <summary>
/// 半荘（東場・南場）全体を管理する。<see cref="MahjongEngine"/>が1局を管理するのに対し、
/// <see cref="MahjongMatch"/>は局から局への遷移（連荘・親の交代・場風の遷移）と終局判定
/// （南場最終局の親流れ、トビ）を管理する。西入・オーラス特別ルール・ウマ/オカによる
/// 最終順位点の計算・トリプルロン以外の中途流局（四風連打等）は対象外。
/// </summary>
public sealed class MahjongMatch
{
	private readonly Random _random;
	private int _dealerCycleCount;

	/// <summary>テスト用に対局状態を直接組み立てるための内部コンストラクタ。</summary>
	internal MahjongMatch(Random random, MahjongEngine currentEngine, int dealerCycleCount = 0, bool isMatchOver = false)
	{
		_random = random;
		CurrentEngine = currentEngine;
		_dealerCycleCount = dealerCycleCount;
		IsMatchOver = isMatchOver;
	}

	/// <summary>東場・親=東家・本場0・供託0・全員25000点から半荘を開始する。</summary>
	public static MahjongMatch Start(Random random) => new(random, MahjongEngine.Start(random));

	/// <summary>現在進行中の局。</summary>
	public MahjongEngine CurrentEngine { get; private set; }

	/// <summary>半荘が終了したかどうか（南場最終局で親が流れた場合、またはいずれかの持ち点がマイナスになった場合）。</summary>
	public bool IsMatchOver { get; private set; }

	/// <summary>
	/// <see cref="CurrentEngine"/>の局を確定させ、連荘・親の交代・場風の遷移・終局判定を行った上で
	/// 次局の<see cref="CurrentEngine"/>を組み立てる（終局した場合は<see cref="IsMatchOver"/>を<c>true</c>にし、
	/// <see cref="CurrentEngine"/>は最終局のまま据え置く）。荒牌流局がまだ確定していなければ自動的に
	/// <see cref="MahjongEngine.SettleExhaustiveDraw"/>を呼ぶ。
	/// </summary>
	/// <exception cref="InvalidOperationException">
	/// <see cref="CurrentEngine"/>が和了・荒牌流局・三家和のいずれの終局状態でもない場合。
	/// </exception>
	public void AdvanceToNextHand()
	{
		var engine = CurrentEngine;
		if (engine.Winners.Count == 0 && !engine.IsTripleRonDraw && !engine.IsExhaustiveDraw)
		{
			throw new InvalidOperationException("現在の局がまだ終了していません。");
		}

		if (engine.IsExhaustiveDraw && !engine.IsExhaustiveDrawSettled)
		{
			engine.SettleExhaustiveDraw();
		}

		if (engine.Scores.Values.Any(score => score < 0))
		{
			IsMatchOver = true;
			return;
		}

		var dealerWon = engine.Winners.Contains(engine.DealerSeat);
		var nonDealerWon = engine.Winners.Count > 0 && !dealerWon;
		var renchan = dealerWon || engine.IsTripleRonDraw ||
			(engine.IsExhaustiveDraw && engine.TenpaiSeats.Contains(engine.DealerSeat));
		var nextHonbaCount = nonDealerWon ? 0 : engine.HonbaCount + 1;
		var nextRiichiStickPot = engine.RiichiStickPot;

		Seat nextDealerSeat;
		Seat nextRoundWind;
		if (renchan)
		{
			nextDealerSeat = engine.DealerSeat;
			nextRoundWind = engine.RoundWind;
		}
		else if (_dealerCycleCount == 3)
		{
			if (engine.RoundWind == Seat.East)
			{
				nextDealerSeat = Seat.East;
				nextRoundWind = Seat.South;
				_dealerCycleCount = 0;
			}
			else
			{
				IsMatchOver = true;
				return;
			}
		}
		else
		{
			nextDealerSeat = NextSeat(engine.DealerSeat);
			nextRoundWind = engine.RoundWind;
			_dealerCycleCount++;
		}

		CurrentEngine = MahjongEngine.Start(
			_random, nextDealerSeat, nextRoundWind, nextHonbaCount, nextRiichiStickPot,
			new Dictionary<Seat, int>(engine.Scores));
	}

	private static Seat NextSeat(Seat seat) => seat switch
	{
		Seat.East => Seat.South,
		Seat.South => Seat.West,
		Seat.West => Seat.North,
		Seat.North => Seat.East,
		_ => throw new InvalidOperationException($"未知のSeatです: {seat}"),
	};
}
