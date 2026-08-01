using Mahjong.Core.AI;

namespace Mahjong.Core.Domain;

/// <summary>
/// 座席ごとのAI戦略に基づき、<see cref="MahjongEngine"/>を1ターン分自動で進める。
/// 全座席をCPUが打つ「観戦モード」（<see cref="AdvanceOneTurn"/>）に加え、いずれかの座席を人間が担う対局でも、
/// <see cref="AdvanceUntilDiscard"/>・<see cref="ResolveRon"/>・<see cref="DetermineAiRonCallers"/>を
/// 個別に呼び出すことで、人間のロン宣言をCPU側の判定と合わせて解決できる。
/// 鳴き（ポン・チー・大明槓）による割り込みは対象外（現状の全AI戦略が鳴きを行わないため）。
/// </summary>
public sealed class AutoPlayDriver
{
	private readonly IReadOnlyDictionary<Seat, IAIStrategy> _strategies;

	/// <summary>座席ごとのAI戦略<paramref name="strategies"/>を受け取ってこのドライバーを生成する。</summary>
	public AutoPlayDriver(IReadOnlyDictionary<Seat, IAIStrategy> strategies)
	{
		_strategies = strategies;
	}

	/// <summary>
	/// 現在の手番を1ターン分進める（ツモ→AIの意思決定→打牌→他家のロン確認）。
	/// 暗槓・加槓が成立した場合は、嶺上ツモ後に同じ座席で再度意思決定を行う。
	/// </summary>
	/// <exception cref="InvalidOperationException">局が既に終了している場合。</exception>
	public void AdvanceOneTurn(MahjongEngine engine)
	{
		AdvanceUntilDiscard(engine);

		if (engine.Winners.Count > 0 || engine.IsMidHandDraw)
		{
			return;
		}

		ResolveRon(engine);
	}

	/// <summary>
	/// 現在の手番のツモ→AIの意思決定→打牌のみを行い、他家のロン確認は行わない
	/// （呼び出し側が人間のロン宣言可否を確認してから<see cref="ResolveRon"/>を呼ぶ想定）。
	/// 暗槓・加槓が成立した場合は、嶺上ツモ後に同じ座席で再度意思決定を行う。
	/// </summary>
	/// <exception cref="InvalidOperationException">局が既に終了している場合。</exception>
	public void AdvanceUntilDiscard(MahjongEngine engine)
	{
		if (engine.Winners.Count > 0 || engine.IsMidHandDraw || engine.IsExhaustiveDraw)
		{
			throw new InvalidOperationException("局が終了しているため進行できません。");
		}

		engine.DrawForCurrentPlayer();
		ProcessCurrentPlayerTurn(engine);
	}

	private void ProcessCurrentPlayerTurn(MahjongEngine engine)
	{
		while (true)
		{
			var seat = engine.CurrentTurn;
			var strategy = _strategies[seat];

			if (engine.CanKyuushuKyuuhai() && strategy.ShouldDeclareKyuushuKyuuhai(engine))
			{
				engine.CallKyuushuKyuuhai();
				return;
			}

			if (engine.CanTsumo() && strategy.ShouldTsumo(engine))
			{
				engine.CallTsumo();
				return;
			}

			if (engine.CanClosedKan() && strategy.ChooseClosedKanTile(engine) is { } closedKanTile)
			{
				var tiles = FindConcealedTilesOfKind(engine, seat, closedKanTile, count: 4);
				engine.CallClosedKan(tiles[0], tiles[1], tiles[2], tiles[3]);
				continue;
			}

			if (engine.CanAddedKan() && strategy.ChooseAddedKanTile(engine) is { } addedKanTile)
			{
				engine.CallAddedKan(addedKanTile);
				if (ResolveRon(engine))
				{
					return;
				}

				engine.ResolveAddedKan();
				continue;
			}

			if (!engine.Hands[seat].IsRiichi && engine.CanRiichi() && strategy.ChooseRiichiTile(engine) is { } riichiTile)
			{
				engine.Riichi(riichiTile);
				return;
			}

			engine.Discard(strategy.ChooseDiscard(engine));
			return;
		}
	}

	/// <summary>
	/// 直前の打牌に対し、各座席のAI戦略に基づいてロンを解決する（複数家同時ロン込み）。
	/// 人間のロン宣言と合わせて解決する場合は、<see cref="DetermineAiRonCallers"/>の結果に
	/// 人間の座席を加えたリストを呼び出し側から直接<see cref="MahjongEngine.CallRon(IReadOnlyList{Seat})"/>に渡すこと。
	/// </summary>
	/// <returns>1人以上がロンを選択し成立した場合は<c>true</c>。</returns>
	public bool ResolveRon(MahjongEngine engine)
	{
		var callers = DetermineAiRonCallers(engine);
		if (callers.Count == 0)
		{
			return false;
		}

		engine.CallRon(callers);
		return true;
	}

	/// <summary>
	/// 直前の打牌に対し、各座席のAI戦略（<see cref="IAIStrategy.ShouldRon"/>）に基づいてロンを選択する座席の一覧を返す。
	/// engineの状態は変更しない。
	/// </summary>
	public IReadOnlyList<Seat> DetermineAiRonCallers(MahjongEngine engine)
	{
		var discarder = engine.LastDiscard!.Value.Discarder;
		return [.. OtherSeatsInPriorityOrder(discarder)
			.Where(seat => engine.CanRon(seat) && _strategies[seat].ShouldRon(engine, seat))];
	}

	/// <summary>捨て牌者の下家から反時計回りに、他の3座席を優先順位順に列挙する（同時ロン・鳴きの優先順位判定に使う）。</summary>
	private static IEnumerable<Seat> OtherSeatsInPriorityOrder(Seat discarder)
	{
		var seat = NextSeat(discarder);
		for (var i = 0; i < 3; i++)
		{
			yield return seat;
			seat = NextSeat(seat);
		}
	}

	private static Tile[] FindConcealedTilesOfKind(MahjongEngine engine, Seat seat, Tile kind, int count) =>
		[.. engine.Hands[seat].ConcealedTiles.Where(tile => tile.Suit == kind.Suit && tile.Rank == kind.Rank).Take(count)];

	private static Seat NextSeat(Seat seat) => seat switch
	{
		Seat.East => Seat.South,
		Seat.South => Seat.West,
		Seat.West => Seat.North,
		Seat.North => Seat.East,
		_ => throw new InvalidOperationException($"未知のSeatです: {seat}"),
	};
}
