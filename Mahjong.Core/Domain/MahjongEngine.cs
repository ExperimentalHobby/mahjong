namespace Mahjong.Core.Domain;

/// <summary>
/// 四人麻雀の卓状態を管理し、ツモ・打牌・鳴き（ポン・チー・カン全種）・リーチ・ロン・ツモ和了・流局判定による
/// 手番進行を統括する。ロン/ツモ和了の成立時に<see cref="WinningYaku"/>で役牌・三暗刻・リーチ・ダブル立直・
/// 一発・嶺上開花・海底摸月・河底撈魚・槍槓・天和・地和を含む役を確定させ、<see cref="WinningHan"/>
/// （表ドラ・裏ドラ・赤ドラ込み）・<see cref="WinningFu"/>・<see cref="WinningPoints"/>（積み棒込み）で
/// 翻数・符・点数も計算し、<see cref="Scores"/>で座席ごとの持ち点も実際に増減させる（役満は翻数・符を
/// 介さず役満の数に基づいて点数を計算するため、<see cref="WinningHan"/>・<see cref="WinningFu"/>には
/// エントリを持たない）。
/// 供託（リーチ棒）は<see cref="RiichiStickPot"/>で管理し和了者がまとめて獲得する。荒牌流局時の聴牌払いは
/// <see cref="SettleExhaustiveDraw"/>で行う。このクラス自体は単一局のみを扱い、局をまたいだ連荘・
/// 場風の遷移・終局判定は<see cref="MahjongMatch"/>が担う。
/// </summary>
public sealed class MahjongEngine
{
	/// <summary>配給原点（対局開始時の持ち点）。<see cref="FinalScoreCalculator"/>のオカ計算でも再利用する。</summary>
	internal const int StartingScore = 25000;

	/// <summary>リーチ宣言時に供託へ積む点数。</summary>
	private const int RiichiStickCost = 1000;

	private readonly Wall _wall;
	private readonly Dictionary<Seat, Hand> _hands;
	private readonly Dictionary<Seat, int> _scores;
	private bool _isRinshanDraw;
	private bool _isChankanTile;
	private bool _hasAnyCallOccurred;
	private readonly HashSet<Seat> _doubleRiichiSeats;
	private readonly HashSet<Seat> _ippatsuEligibleSeats;
	private readonly HashSet<Seat> _seatsWithCalledDiscard;
	private readonly HashSet<Seat> _temporarilyFuritenSeats;
	private readonly HashSet<Seat> _permanentlyFuritenSeats;
	private int _riichiStickPot;
	private (TileSuit Suit, int Rank)? _kuikaeForbiddenKind;

	/// <summary>テスト用に卓状態を直接組み立てるための内部コンストラクタ。</summary>
	internal MahjongEngine(
		Wall wall, Dictionary<Seat, Hand> hands, Seat currentTurn, (Tile Tile, Seat Discarder)? lastDiscard,
		IReadOnlyList<Seat>? winners = null, Seat roundWind = Seat.East, bool isRinshanDraw = false,
		bool isChankanTile = false, Dictionary<Seat, int>? scores = null, bool hasAnyCallOccurred = false,
		IEnumerable<Seat>? doubleRiichiSeats = null, IEnumerable<Seat>? ippatsuEligibleSeats = null,
		int honbaCount = 0, int riichiStickPot = 0, Seat dealerSeat = Seat.East,
		IEnumerable<Seat>? seatsWithCalledDiscard = null, IEnumerable<Seat>? temporarilyFuritenSeats = null,
		IEnumerable<Seat>? permanentlyFuritenSeats = null)
	{
		_wall = wall;
		_hands = hands;
		CurrentTurn = currentTurn;
		LastDiscard = lastDiscard;
		Winners = winners ?? [];
		RoundWind = roundWind;
		_isRinshanDraw = isRinshanDraw;
		_isChankanTile = isChankanTile;
		_scores = scores ?? hands.Keys.ToDictionary(seat => seat, _ => StartingScore);
		_hasAnyCallOccurred = hasAnyCallOccurred;
		_doubleRiichiSeats = doubleRiichiSeats is null ? [] : [.. doubleRiichiSeats];
		_ippatsuEligibleSeats = ippatsuEligibleSeats is null ? [] : [.. ippatsuEligibleSeats];
		_seatsWithCalledDiscard = seatsWithCalledDiscard is null ? [] : [.. seatsWithCalledDiscard];
		_temporarilyFuritenSeats = temporarilyFuritenSeats is null ? [] : [.. temporarilyFuritenSeats];
		_permanentlyFuritenSeats = permanentlyFuritenSeats is null ? [] : [.. permanentlyFuritenSeats];
		HonbaCount = honbaCount;
		_riichiStickPot = riichiStickPot;
		DealerSeat = dealerSeat;
	}

	/// <summary>この局の本場数（積み棒の本数）。連荘判定による増減は局の推移マイルストーンで対応する。</summary>
	public int HonbaCount { get; }

	/// <summary>
	/// 供託（リーチ棒）の合計点数。リーチ宣言のたびに1000点ずつ積まれ、和了者がまとめて獲得する。
	/// 誰も和了しなかった場合はそのまま残る（次局への繰り越しは局の推移マイルストーンで対応する）。
	/// </summary>
	public int RiichiStickPot => _riichiStickPot;

	/// <summary>現在の手番の座席。</summary>
	public Seat CurrentTurn { get; private set; }

	/// <summary>
	/// 直前の捨て牌とその打牌者。まだ誰も鳴いていない場合のみ値を持つ
	/// （<see cref="DrawForCurrentPlayer"/> や鳴きの成立でnullに戻る）。
	/// </summary>
	public (Tile Tile, Seat Discarder)? LastDiscard { get; private set; }

	/// <summary>生牌山の残り枚数。</summary>
	public int LiveWallCount => _wall.LiveWallCount;

	/// <summary>この局の場風。役牌（場風牌）の判定に使う。局の推移（連荘・場風の遷移）自体は対象外で、単一の値として保持する。</summary>
	public Seat RoundWind { get; }

	/// <summary>
	/// この局の親（ディーラー）。<see cref="RoundWind"/>と同様、局開始時に決まる読み取り専用の値であり、
	/// 局をまたいだ連荘・親の交代自体は<see cref="MahjongMatch"/>が管理する。
	/// </summary>
	public Seat DealerSeat { get; }

	/// <summary>
	/// 和了した座席。まだ誰も和了していない場合は空。通常和了・ダブロン（頭跳ねなし）では1〜2人分の座席を含む
	/// （<see cref="CallRon"/>・<see cref="CallTsumo"/>で設定される。トリプルロン成立時は<see cref="IsTripleRonDraw"/>
	/// が<c>true</c>になり、空のままになる）。
	/// </summary>
	public IReadOnlyList<Seat> Winners { get; private set; } = [];

	/// <summary>
	/// 和了時に成立していた役。座席をキーにする（ダブロンでは和了者ごとに手牌・役が異なるため）。
	/// まだ誰も和了していない場合は空（<see cref="CallRon"/>・<see cref="CallTsumo"/>で設定される）。
	/// </summary>
	public IReadOnlyDictionary<Seat, IReadOnlyList<Yaku>> WinningYaku { get; private set; } =
		new Dictionary<Seat, IReadOnlyList<Yaku>>();

	/// <summary>
	/// 和了時の翻数。座席をキーにする。役満（国士無双・字一色）の場合は翻数で表現できないため
	/// エントリを持たない（<see cref="Winners"/>・<see cref="WinningYaku"/>には引き続き含まれる）。
	/// まだ誰も和了していない場合は空。
	/// </summary>
	public IReadOnlyDictionary<Seat, int> WinningHan { get; private set; } = new Dictionary<Seat, int>();

	/// <summary>
	/// 和了時の符。座席をキーにする。役満（国士無双・字一色）の場合は符の対象外のため
	/// エントリを持たない（<see cref="Winners"/>・<see cref="WinningYaku"/>・<see cref="WinningHan"/>には
	/// 引き続き含まれる）。まだ誰も和了していない場合は空。
	/// </summary>
	public IReadOnlyDictionary<Seat, int> WinningFu { get; private set; } = new Dictionary<Seat, int>();

	/// <summary>
	/// 和了時の点数。座席をキーにする。ツモ和了の場合は他家からの支払いの合計（内訳は含まない）。
	/// 役満の場合も翻数・符を介さず役満の数に基づいて計算された点数のエントリを持つ
	/// （<see cref="WinningHan"/>・<see cref="WinningFu"/>とは異なりエントリを持つ点に注意）。
	/// まだ誰も和了していない場合は空。
	/// </summary>
	public IReadOnlyDictionary<Seat, int> WinningPoints { get; private set; } = new Dictionary<Seat, int>();

	/// <summary>
	/// 座席ごとの持ち点。対局開始時は全員25000点。<see cref="CallRon"/>・<see cref="CallTsumo"/>の成立時に
	/// <see cref="WinningPoints"/>と同じ支払額に基づいて実際に増減する（役満を含む）。
	/// 供託（リーチ棒）・積み棒・流局時の聴牌払いは対象外。
	/// </summary>
	public IReadOnlyDictionary<Seat, int> Scores => _scores;

	/// <summary>
	/// 3人が同じ捨て牌に対して同時にロンを宣言した場合（三家和）に<c>true</c>になる。
	/// この場合、誰も和了せずその局は流局になる（<see cref="Winners"/>は空のまま）。
	/// </summary>
	public bool IsTripleRonDraw { get; private set; }

	/// <summary>
	/// 鳴きが一切発生していない状態で、4人全員の第一打が同じ風牌だった場合（四風連打）に<c>true</c>になる。
	/// </summary>
	public bool IsSuufonRendaDraw { get; private set; }

	/// <summary>4人全員がリーチを宣言した場合（四家立直）に<c>true</c>になる。</summary>
	public bool IsSuuchaRiichiDraw { get; private set; }

	/// <summary><see cref="CallKyuushuKyuuhai"/>が成立した場合（九種九牌）に<c>true</c>になる。</summary>
	public bool IsKyuushuKyuuhaiDraw { get; private set; }

	/// <summary>
	/// 4本のカンが成立し、かつそれが1人による4本ではない（2人以上にまたがる）場合（四槓散了）に<c>true</c>になる。
	/// </summary>
	public bool IsSuukaikanDraw { get; private set; }

	/// <summary>
	/// 中途流局（三家和・四風連打・四家立直・九種九牌・四槓散了のいずれか）が成立しているかどうか。
	/// これらのフラグは「その時点で成立し得る」ことを示すのみで、直後にツモ・ロンが成立する余地が
	/// あるかどうか（四槓散了直後の嶺上ツモ、四家立直直後のロン等）の判定は呼び出し側の責務とする。
	/// </summary>
	public bool IsMidHandDraw =>
		IsTripleRonDraw || IsSuufonRendaDraw || IsSuuchaRiichiDraw || IsKyuushuKyuuhaiDraw || IsSuukaikanDraw;

	/// <summary>生牌山が尽きて、かつ誰も和了しておらず中途流局でもない場合に<c>true</c>になる（荒牌流局）。</summary>
	public bool IsExhaustiveDraw => Winners.Count == 0 && !IsMidHandDraw && LiveWallCount == 0;

	/// <summary>
	/// 荒牌流局が成立し<see cref="SettleExhaustiveDraw"/>を呼んだ後、聴牌していた座席の一覧。
	/// 未成立の間は空。
	/// </summary>
	public IReadOnlyList<Seat> TenpaiSeats { get; private set; } = [];

	/// <summary><see cref="SettleExhaustiveDraw"/>で荒牌流局の点数が既に確定しているかどうか。</summary>
	public bool IsExhaustiveDrawSettled { get; private set; }

	/// <summary>
	/// <see cref="SettleExhaustiveDraw"/>で流し満貫（老頭牌・字牌のみを打牌し、誰にも鳴かれなかった座席）が
	/// 成立した座席の一覧。未成立の間、または流し満貫の座席が無かった場合は空。
	/// </summary>
	public IReadOnlyList<Seat> NagashiManganSeats { get; private set; } = [];

	/// <summary>座席ごとの手牌。</summary>
	public IReadOnlyDictionary<Seat, Hand> Hands => _hands;

	/// <summary>現在の手番のプレイヤーがリーチを宣言できるかどうか（例外は投げない）。</summary>
	public bool CanRiichi() => _hands[CurrentTurn].GetRiichiCandidates().Count > 0;

	/// <summary>現在の手番のプレイヤーがツモ和了を宣言できるかどうか（例外は投げない）。</summary>
	public bool CanTsumo() => _hands[CurrentTurn].HasPendingTile && _hands[CurrentTurn].IsComplete();

	/// <summary>現在の手番のプレイヤーが暗槓を宣言できるかどうか（例外は投げない）。</summary>
	public bool CanClosedKan() => _hands[CurrentTurn].GetClosedKanCandidates().Count > 0;

	/// <summary>現在の手番のプレイヤーが加槓を宣言できるかどうか（例外は投げない）。</summary>
	public bool CanAddedKan() => _hands[CurrentTurn].GetAddedKanCandidates().Count > 0;

	/// <summary>
	/// 牌山をシャッフルし、各座席に配牌して<paramref name="dealerSeat"/>（既定は東家）の手番から対局を開始する。
	/// <paramref name="roundWind"/>・<paramref name="honbaCount"/>・<paramref name="riichiStickPot"/>・
	/// <paramref name="scores"/>は<see cref="MahjongMatch"/>が次局を組み立てる際に、前局から引き継ぐ値を渡すために使う。
	/// </summary>
	public static MahjongEngine Start(
		Random random, Seat dealerSeat = Seat.East, Seat roundWind = Seat.East, int honbaCount = 0,
		int riichiStickPot = 0, Dictionary<Seat, int>? scores = null)
	{
		var wall = Wall.CreateShuffled(random);
		var dealt = wall.DealInitialHands();

		var hands = new Dictionary<Seat, Hand>();
		foreach (var (seat, tiles) in dealt)
		{
			hands[seat] = new Hand(tiles);
		}

		return new MahjongEngine(
			wall, hands, dealerSeat, lastDiscard: null, roundWind: roundWind, honbaCount: honbaCount,
			riichiStickPot: riichiStickPot, scores: scores, dealerSeat: dealerSeat);
	}

	/// <summary>現在の手番のプレイヤーが牌山から1枚ツモる。</summary>
	/// <exception cref="InvalidOperationException">生牌山が0枚のときに呼び出した場合。</exception>
	public void DrawForCurrentPlayer()
	{
		if (LastDiscard is { } lastDiscard)
		{
			MarkSeatsThatCouldHaveRonned(lastDiscard.Tile, lastDiscard.Discarder);
		}

		LastDiscard = null;
		_isRinshanDraw = false;
		_isChankanTile = false;
		var tile = _wall.Draw();
		_hands[CurrentTurn].Draw(tile);
	}

	/// <summary>
	/// 指定した牌が、直前のチー・ポンによる喰い替え禁止の対象（同じ種類）かどうかを判定する（例外は投げない）。
	/// 呼び出し側が<see cref="Discard"/>を呼ぶ前に確認し、<see cref="ArgumentException"/>を避けるために使う。
	/// </summary>
	public bool IsKuikaeForbidden(Tile tile) =>
		_kuikaeForbiddenKind is { } forbidden && tile.Suit == forbidden.Suit && tile.Rank == forbidden.Rank;

	/// <summary>現在の手番のプレイヤーが指定した牌を打牌し、手番を次の座席に進める。</summary>
	/// <exception cref="InvalidOperationException">打牌待ち（ツモ直後）でない場合。</exception>
	/// <exception cref="ArgumentException">
	/// 手牌に存在しない牌を指定した場合、または直前のチー・ポンに使った牌と同じ牌を指定した場合（喰い替え禁止）。
	/// </exception>
	public void Discard(Tile tile)
	{
		if (IsKuikaeForbidden(tile))
		{
			throw new ArgumentException("チー・ポンに使った牌と同じ牌は打牌できません（喰い替え禁止）。", nameof(tile));
		}

		var discarder = CurrentTurn;
		_hands[discarder].Discard(tile);
		LastDiscard = (tile, discarder);
		_isChankanTile = false;
		_kuikaeForbiddenKind = null;
		_ippatsuEligibleSeats.Remove(discarder);
		_temporarilyFuritenSeats.Remove(discarder);
		CheckSuufonRenda(tile);
		CurrentTurn = NextSeat(discarder);
	}

	/// <summary>
	/// 現在の手番のプレイヤーがリーチを宣言し、<paramref name="tile"/>を打牌して手番を次の座席に進める。
	/// </summary>
	/// <exception cref="InvalidOperationException">
	/// 打牌待ち（ツモ直後）でない場合、または既にリーチ宣言済みの場合。
	/// </exception>
	/// <exception cref="ArgumentException">
	/// 副露がある場合、手牌に存在しない牌を指定した場合、または指定した牌を打牌しても聴牌にならない場合。
	/// </exception>
	public void Riichi(Tile tile)
	{
		var discarder = CurrentTurn;
		if (_hands[discarder].Discards.Count == 0 && !_hasAnyCallOccurred)
		{
			_doubleRiichiSeats.Add(discarder);
		}

		_hands[discarder].Riichi(tile);
		LastDiscard = (tile, discarder);
		_isChankanTile = false;
		_ippatsuEligibleSeats.Add(discarder);
		_temporarilyFuritenSeats.Remove(discarder);
		_scores[discarder] -= RiichiStickCost;
		_riichiStickPot += RiichiStickCost;
		CheckSuufonRenda(tile);
		if (_hands.Values.All(hand => hand.IsRiichi))
		{
			IsSuuchaRiichiDraw = true;
		}

		CurrentTurn = NextSeat(discarder);
	}

	/// <summary>
	/// 直前の打牌<paramref name="tile"/>が四風連打の条件（鳴きなし・4人全員の第一打が同じ風牌）を
	/// 満たすかを判定し、満たせば<see cref="IsSuufonRendaDraw"/>を<c>true</c>にする。
	/// </summary>
	private void CheckSuufonRenda(Tile tile)
	{
		if (_hasAnyCallOccurred || tile.Suit != TileSuit.Honor || tile.Rank > 4)
		{
			return;
		}

		if (_hands.Values.Any(hand => hand.Discards.Count != 1))
		{
			return;
		}

		if (_hands.Values.All(hand => hand.Discards[0].Suit == tile.Suit && hand.Discards[0].Rank == tile.Rank))
		{
			IsSuufonRendaDraw = true;
		}
	}

	/// <summary>
	/// 打牌者以外の座席のうち、<paramref name="discardedTile"/>でロン可能だった（<see cref="Hand.CanWinOn"/>が
	/// <c>true</c>な）座席を、ロンせずに見送ったとみなして<see cref="_temporarilyFuritenSeats"/>に加える
	/// （同巡内フリテン）。リーチ中の座席は同時に<see cref="_permanentlyFuritenSeats"/>にも加える
	/// （リーチ後フリテン、局が終わるまで解除されない）。
	/// </summary>
	private void MarkSeatsThatCouldHaveRonned(Tile discardedTile, Seat discarder)
	{
		foreach (var seat in _hands.Keys.Where(seat => seat != discarder))
		{
			if (!_hands[seat].CanWinOn(discardedTile))
			{
				continue;
			}

			_temporarilyFuritenSeats.Add(seat);
			if (_hands[seat].IsRiichi)
			{
				_permanentlyFuritenSeats.Add(seat);
			}
		}
	}

	/// <summary>
	/// <paramref name="seat"/>が現在フリテン（通常・同巡内・リーチ後のいずれか）でロンできない状態かを判定する。
	/// </summary>
	private bool IsFuriten(Seat seat) =>
		_permanentlyFuritenSeats.Contains(seat) ||
		_temporarilyFuritenSeats.Contains(seat) ||
		_hands[seat].IsDiscardFuriten;

	/// <summary>現在の手番のプレイヤーが九種九牌を宣言できるかどうか（例外は投げない）。</summary>
	public bool CanKyuushuKyuuhai() =>
		!_hasAnyCallOccurred && _hands[CurrentTurn].Discards.Count == 0 && CountYaochuuKinds(CurrentTurn) >= 9;

	/// <summary>
	/// 現在の手番のプレイヤーが九種九牌を宣言する。第一巡・鳴きなしの自分の打牌前で、
	/// 手牌（老頭牌・字牌）の種類が9種類以上ある場合のみ成立する。
	/// </summary>
	/// <exception cref="InvalidOperationException">
	/// 第一巡・鳴きなしの自分の打牌前でない場合、または老頭牌・字牌の種類が9未満の場合。
	/// </exception>
	public void CallKyuushuKyuuhai()
	{
		if (_hasAnyCallOccurred || _hands[CurrentTurn].Discards.Count > 0)
		{
			throw new InvalidOperationException("九種九牌は第一巡・鳴きなしの自分の打牌前でのみ宣言できます。");
		}

		var yaochuuKindCount = CountYaochuuKinds(CurrentTurn);
		if (yaochuuKindCount < 9)
		{
			throw new InvalidOperationException($"老頭牌・字牌が9種類未満のため九種九牌を宣言できません(実際: {yaochuuKindCount}種類)。");
		}

		IsKyuushuKyuuhaiDraw = true;
	}

	/// <summary><paramref name="seat"/>の手牌に含まれる幺九牌（老頭牌・字牌）の種類数を返す（九種九牌の判定に使う）。</summary>
	private int CountYaochuuKinds(Seat seat) => _hands[seat].ConcealedTiles
		.Where(tile => tile.Suit == TileSuit.Honor || tile.Rank == 1 || tile.Rank == 9)
		.Select(tile => (tile.Suit, tile.Rank))
		.Distinct()
		.Count();

	/// <summary>直前の捨て牌に対して<paramref name="caller"/>がポンを宣言できるかどうか（例外は投げない）。</summary>
	public bool CanPon(Seat caller)
	{
		if (LastDiscard is not { } lastDiscard || _isChankanTile || caller == lastDiscard.Discarder)
		{
			return false;
		}

		return CountMatchingConcealedTiles(caller, lastDiscard.Tile) >= 2;
	}

	/// <summary>直前の捨て牌に対して<paramref name="caller"/>がチーを宣言できるかどうか（例外は投げない）。</summary>
	public bool CanChi(Seat caller) => GetChiCandidates(caller).Count > 0;

	/// <summary>
	/// 直前の捨て牌に対して<paramref name="caller"/>がチーを宣言できる手牌の組み合わせを、
	/// 低め・中め・高めの順子パターンごとに列挙する（該当しないパターンは含まない）。
	/// 複数のパターンに該当する場合は、それぞれを別の候補として返す（<see cref="CallChi"/>で
	/// どの組み合わせを使うか呼び出し側が選ぶ想定）。
	/// </summary>
	public IReadOnlyList<(Tile HandTile1, Tile HandTile2)> GetChiCandidates(Seat caller)
	{
		if (LastDiscard is not { } lastDiscard || _isChankanTile || caller != NextSeat(lastDiscard.Discarder))
		{
			return [];
		}

		var tile = lastDiscard.Tile;
		if (tile.Suit == TileSuit.Honor)
		{
			return [];
		}

		var concealedTiles = _hands[caller].ConcealedTiles;
		bool TryFindRank(int rank, out Tile found)
		{
			foreach (var concealed in concealedTiles)
			{
				if (concealed.Suit == tile.Suit && concealed.Rank == rank)
				{
					found = concealed;
					return true;
				}
			}

			found = default;
			return false;
		}

		var candidates = new List<(Tile, Tile)>();
		if (tile.Rank >= 3 && TryFindRank(tile.Rank - 2, out var low1) && TryFindRank(tile.Rank - 1, out var low2))
		{
			candidates.Add((low1, low2));
		}

		if (tile.Rank is >= 2 and <= 8 && TryFindRank(tile.Rank - 1, out var mid1) && TryFindRank(tile.Rank + 1, out var mid2))
		{
			candidates.Add((mid1, mid2));
		}

		if (tile.Rank <= 7 && TryFindRank(tile.Rank + 1, out var high1) && TryFindRank(tile.Rank + 2, out var high2))
		{
			candidates.Add((high1, high2));
		}

		return candidates;
	}

	/// <summary>直前の捨て牌に対して<paramref name="caller"/>が大明槓を宣言できるかどうか（例外は投げない）。</summary>
	public bool CanOpenKan(Seat caller)
	{
		if (LastDiscard is not { } lastDiscard || _isChankanTile || caller == lastDiscard.Discarder)
		{
			return false;
		}

		return CountMatchingConcealedTiles(caller, lastDiscard.Tile) >= 3;
	}

	/// <summary>直前の捨て牌に対して<paramref name="caller"/>がロンを宣言できるかどうか（例外は投げない）。</summary>
	public bool CanRon(Seat caller)
	{
		if (LastDiscard is not { } lastDiscard || caller == lastDiscard.Discarder)
		{
			return false;
		}

		return _hands[caller].CanWinOn(lastDiscard.Tile) && !IsFuriten(caller);
	}

	/// <summary><paramref name="seat"/>の手牌に含まれる、<paramref name="tile"/>と同じ種類（Suit/Rank）の枚数を返す。</summary>
	private int CountMatchingConcealedTiles(Seat seat, Tile tile) =>
		_hands[seat].ConcealedTiles.Count(concealed => concealed.Suit == tile.Suit && concealed.Rank == tile.Rank);

	/// <summary>
	/// 直前の捨て牌に対して<paramref name="caller"/>がポンを宣言する。
	/// 成立後、手番は<paramref name="caller"/>に移る（打牌待ちになるため、続けて<see cref="Discard"/>を呼ぶ想定）。
	/// </summary>
	/// <exception cref="InvalidOperationException">直前の捨て牌が無い場合、または槍槓成立待ちの場合。</exception>
	/// <exception cref="ArgumentException">
	/// 自分自身の捨て牌に対してポンしようとした場合、または<see cref="Hand.Pon"/>の既存バリデーションに違反する場合。
	/// </exception>
	public void CallPon(Seat caller, Tile handTile1, Tile handTile2)
	{
		if (LastDiscard is not { } lastDiscard)
		{
			throw new InvalidOperationException("ポンできる捨て牌がありません。");
		}

		if (_isChankanTile)
		{
			throw new InvalidOperationException("槍槓成立待ちの牌に対してポンはできません。");
		}

		if (caller == lastDiscard.Discarder)
		{
			throw new ArgumentException("自分の捨て牌はポンできません。", nameof(caller));
		}

		MarkSeatsThatCouldHaveRonned(lastDiscard.Tile, lastDiscard.Discarder);
		_hands[caller].Pon(lastDiscard.Tile, handTile1, handTile2);
		CurrentTurn = caller;
		LastDiscard = null;
		_hasAnyCallOccurred = true;
		_ippatsuEligibleSeats.Clear();
		_seatsWithCalledDiscard.Add(lastDiscard.Discarder);
		_kuikaeForbiddenKind = (lastDiscard.Tile.Suit, lastDiscard.Tile.Rank);
	}

	/// <summary>
	/// 直前の捨て牌に対して<paramref name="caller"/>がチーを宣言する。
	/// 成立後、手番は<paramref name="caller"/>に移る（打牌待ちになるため、続けて<see cref="Discard"/>を呼ぶ想定）。
	/// </summary>
	/// <exception cref="InvalidOperationException">直前の捨て牌が無い場合、または槍槓成立待ちの場合。</exception>
	/// <exception cref="ArgumentException">
	/// <paramref name="caller"/>が打牌者の下家（上家からの捨て牌）でない場合、
	/// または<see cref="Hand.Chi"/>の既存バリデーションに違反する場合。
	/// </exception>
	public void CallChi(Seat caller, Tile handTile1, Tile handTile2)
	{
		if (LastDiscard is not { } lastDiscard)
		{
			throw new InvalidOperationException("チーできる捨て牌がありません。");
		}

		if (_isChankanTile)
		{
			throw new InvalidOperationException("槍槓成立待ちの牌に対してチーはできません。");
		}

		if (caller != NextSeat(lastDiscard.Discarder))
		{
			throw new ArgumentException("チーは上家の捨て牌に対してのみ可能です。", nameof(caller));
		}

		MarkSeatsThatCouldHaveRonned(lastDiscard.Tile, lastDiscard.Discarder);
		_hands[caller].Chi(lastDiscard.Tile, handTile1, handTile2);
		CurrentTurn = caller;
		LastDiscard = null;
		_hasAnyCallOccurred = true;
		_ippatsuEligibleSeats.Clear();
		_seatsWithCalledDiscard.Add(lastDiscard.Discarder);
		_kuikaeForbiddenKind = (lastDiscard.Tile.Suit, lastDiscard.Tile.Rank);
	}

	/// <summary>
	/// 直前の捨て牌に対して<paramref name="caller"/>がロンを宣言する。
	/// 成立後、<see cref="Winners"/>が<paramref name="caller"/>のみを含むリストになる。
	/// </summary>
	/// <exception cref="InvalidOperationException">直前の捨て牌が無い場合。</exception>
	/// <exception cref="ArgumentException">
	/// 自分自身の捨て牌に対してロンしようとした場合、または捨て牌を加えても和了形にならない場合。
	/// </exception>
	public void CallRon(Seat caller) => CallRon([caller]);

	/// <summary>
	/// 直前の捨て牌に対して<paramref name="callers"/>が同時にロンを宣言する（複数家同時ロンに対応）。
	/// 頭跳ねはせず、1〜2人の場合は全員が和了となり<see cref="Winners"/>に設定される。
	/// 3人（他家全員）の場合は三家和として流局になり（<see cref="IsTripleRonDraw"/>が<c>true</c>になる）、
	/// 誰も和了しない。
	/// </summary>
	/// <exception cref="InvalidOperationException">直前の捨て牌が無い場合。</exception>
	/// <exception cref="ArgumentException">
	/// <paramref name="callers"/>が空の場合、同じ座席を複数回指定した場合、
	/// いずれかが自分自身の捨て牌に対してロンしようとした場合、
	/// いずれかの手牌が捨て牌を加えても和了形にならない場合、
	/// またはいずれかがフリテン（通常・同巡内・リーチ後のいずれか）の場合。
	/// </exception>
	public void CallRon(IReadOnlyList<Seat> callers)
	{
		if (LastDiscard is not { } lastDiscard)
		{
			throw new InvalidOperationException("ロンできる捨て牌がありません。");
		}

		if (callers.Count == 0)
		{
			throw new ArgumentException("ロンする座席を1つ以上指定してください。", nameof(callers));
		}

		if (callers.Distinct().Count() != callers.Count)
		{
			throw new ArgumentException("同じ座席を複数回指定することはできません。", nameof(callers));
		}

		foreach (var caller in callers)
		{
			if (caller == lastDiscard.Discarder)
			{
				throw new ArgumentException("自分の捨て牌はロンできません。", nameof(callers));
			}

			if (!_hands[caller].CanWinOn(lastDiscard.Tile))
			{
				throw new ArgumentException($"捨て牌を加えても和了形になりません: {caller}", nameof(callers));
			}

			if (IsFuriten(caller))
			{
				throw new ArgumentException($"フリテンのためロンできません: {caller}", nameof(callers));
			}
		}

		if (callers.Count == 3)
		{
			IsTripleRonDraw = true;
			return;
		}

		Winners = callers;
		if (_riichiStickPot > 0)
		{
			var potWinner = FindClosestSeat(lastDiscard.Discarder, callers);
			_scores[potWinner] += _riichiStickPot;
			_riichiStickPot = 0;
		}

		var winningYaku = new Dictionary<Seat, IReadOnlyList<Yaku>>();
		var winningHan = new Dictionary<Seat, int>();
		var winningFu = new Dictionary<Seat, int>();
		var winningPoints = new Dictionary<Seat, int>();
		foreach (var caller in callers)
		{
			var yaku = new List<Yaku>(_hands[caller].DetermineYakuOn(lastDiscard.Tile, caller, RoundWind));
			if (_isChankanTile)
			{
				yaku.Add(Yaku.Chankan);
			}

			if (LiveWallCount == 0)
			{
				yaku.Add(Yaku.Houtei);
			}

			if (_doubleRiichiSeats.Contains(caller) && yaku.Remove(Yaku.Riichi))
			{
				yaku.Add(Yaku.DaburuRiichi);
			}

			if (_ippatsuEligibleSeats.Contains(caller))
			{
				yaku.Add(Yaku.Ippatsu);
			}

			winningYaku[caller] = yaku;
			if (!HanCalculator.IsYakuman(yaku))
			{
				var hypotheticalTiles = new List<Tile>(_hands[caller].ConcealedTiles) { lastDiscard.Tile };
				var han = HanCalculator.CalculateHan(yaku, _hands[caller].IsMenzen) +
					CalculateDoraHan(hypotheticalTiles, _hands[caller].Melds, _hands[caller].IsRiichi);

				var fu = FuCalculator.CalculateFu(
					hypotheticalTiles, _hands[caller].Melds, yaku, caller, RoundWind, lastDiscard.Tile);
				winningHan[caller] = han;
				winningFu[caller] = fu;
				var points = ScoreCalculator.CalculateRonPoints(han, fu, isDealer: caller == DealerSeat, HonbaCount);
				winningPoints[caller] = points;
				_scores[caller] += points;
				_scores[lastDiscard.Discarder] -= points;
			}
			else
			{
				var yakumanCount = HanCalculator.CountYakuman(yaku);
				var points = ScoreCalculator.CalculateYakumanRonPoints(
					yakumanCount, isDealer: caller == DealerSeat, HonbaCount);
				winningPoints[caller] = points;
				_scores[caller] += points;
				_scores[lastDiscard.Discarder] -= points;
			}
		}

		WinningYaku = winningYaku;
		WinningHan = winningHan;
		WinningFu = winningFu;
		WinningPoints = winningPoints;
	}

	/// <summary>
	/// 直前の捨て牌に対して<paramref name="caller"/>が大明槓を宣言する。
	/// 成立後、手番は<paramref name="caller"/>に移り、嶺上牌を1枚ツモった状態（打牌待ち）になる。
	/// </summary>
	/// <exception cref="InvalidOperationException">直前の捨て牌が無い場合、または槍槓成立待ちの場合。</exception>
	/// <exception cref="ArgumentException">
	/// 自分自身の捨て牌に対してカンしようとした場合、または<see cref="Hand.OpenKan"/>の既存バリデーションに違反する場合。
	/// </exception>
	public void CallOpenKan(Seat caller, Tile handTile1, Tile handTile2, Tile handTile3)
	{
		if (LastDiscard is not { } lastDiscard)
		{
			throw new InvalidOperationException("カンできる捨て牌がありません。");
		}

		if (_isChankanTile)
		{
			throw new InvalidOperationException("槍槓成立待ちの牌に対して大明槓はできません。");
		}

		if (caller == lastDiscard.Discarder)
		{
			throw new ArgumentException("自分の捨て牌はカンできません。", nameof(caller));
		}

		MarkSeatsThatCouldHaveRonned(lastDiscard.Tile, lastDiscard.Discarder);
		_hands[caller].OpenKan(lastDiscard.Tile, handTile1, handTile2, handTile3);
		CurrentTurn = caller;
		LastDiscard = null;
		_hasAnyCallOccurred = true;
		_ippatsuEligibleSeats.Clear();
		_seatsWithCalledDiscard.Add(lastDiscard.Discarder);

		var rinshanTile = _wall.DrawReplacement();
		_hands[caller].Draw(rinshanTile);
		_isRinshanDraw = true;
		CheckSuukaikan();
	}

	/// <summary>
	/// 現在の手番のプレイヤーが自分の手牌4枚（直前のツモを含む）で暗槓を宣言する。
	/// 成立後、嶺上牌を1枚ツモった状態（打牌待ち）になる。
	/// </summary>
	/// <exception cref="InvalidOperationException">打牌待ち（ツモ直後）でない場合。</exception>
	/// <exception cref="ArgumentException"><see cref="Hand.ClosedKan"/>の既存バリデーションに違反する場合。</exception>
	public void CallClosedKan(Tile tile1, Tile tile2, Tile tile3, Tile tile4)
	{
		_hands[CurrentTurn].ClosedKan(tile1, tile2, tile3, tile4);
		_hasAnyCallOccurred = true;
		_ippatsuEligibleSeats.Clear();

		var rinshanTile = _wall.DrawReplacement();
		_hands[CurrentTurn].Draw(rinshanTile);
		_isRinshanDraw = true;
		CheckSuukaikan();
	}

	/// <summary>
	/// 現在の手番のプレイヤーが既存のポンにツモ牌を追加して加槓を宣言する。成立後、嶺上牌はまだツモらず、
	/// 加槓した牌を<see cref="LastDiscard"/>として他家に公開する（槍槓の割り込み窓）。
	/// 誰もロン（槍槓）しなければ、続けて<see cref="ResolveAddedKan"/>を呼んで嶺上牌のツモを確定させる想定。
	/// </summary>
	/// <exception cref="InvalidOperationException">打牌待ち（ツモ直後）でない場合。</exception>
	/// <exception cref="ArgumentException"><see cref="Hand.AddedKan"/>の既存バリデーションに違反する場合。</exception>
	public void CallAddedKan(Tile tile)
	{
		_hands[CurrentTurn].AddedKan(tile);
		_hasAnyCallOccurred = true;
		_ippatsuEligibleSeats.Clear();

		LastDiscard = (tile, CurrentTurn);
		_isChankanTile = true;
	}

	/// <summary>
	/// <see cref="CallAddedKan"/>成立後、誰も槍槓（ロン）しなかった場合に呼び出し、嶺上牌を1枚ツモった状態
	/// （打牌待ち）に確定させる。
	/// </summary>
	/// <exception cref="InvalidOperationException"><see cref="CallAddedKan"/>による槍槓成立待ちの状態でない場合。</exception>
	public void ResolveAddedKan()
	{
		if (!_isChankanTile)
		{
			throw new InvalidOperationException("加槓が成立していないため、嶺上牌をツモれません。");
		}

		LastDiscard = null;
		_isChankanTile = false;

		var rinshanTile = _wall.DrawReplacement();
		_hands[CurrentTurn].Draw(rinshanTile);
		_isRinshanDraw = true;
		CheckSuukaikan();
	}

	/// <summary>
	/// 座席ごとの<see cref="Hand.Melds"/>からカン系Meldの合計数を求め、4本かつ1座席に偏っていなければ
	/// （2人以上にまたがっていれば）<see cref="IsSuukaikanDraw"/>を<c>true</c>にする（四槓散了）。
	/// </summary>
	private void CheckSuukaikan()
	{
		var kanMeldCountBySeat = _hands.Values
			.Select(hand => hand.Melds.Count(meld => meld.Type is MeldType.OpenKan or MeldType.ClosedKan or MeldType.AddedKan))
			.ToList();
		var totalKanCount = kanMeldCountBySeat.Sum();
		if (totalKanCount == 4 && kanMeldCountBySeat.All(count => count != 4))
		{
			IsSuukaikanDraw = true;
		}
	}

	/// <summary>
	/// 現在の手番のプレイヤーがツモ和了を宣言する。成立後、<see cref="Winners"/>が現在の手番のみを含むリストになる。
	/// </summary>
	/// <exception cref="InvalidOperationException">打牌待ち（ツモ直後）でない場合。</exception>
	/// <exception cref="ArgumentException">手牌が和了形になっていない場合。</exception>
	public void CallTsumo()
	{
		if (!_hands[CurrentTurn].IsComplete())
		{
			throw new ArgumentException("現在の手牌はツモ和了できる形になっていません。");
		}

		Winners = [CurrentTurn];
		if (_riichiStickPot > 0)
		{
			_scores[CurrentTurn] += _riichiStickPot;
			_riichiStickPot = 0;
		}

		var yaku = new List<Yaku>(_hands[CurrentTurn].DetermineYaku(CurrentTurn, RoundWind));
		if (_isRinshanDraw)
		{
			yaku.Add(Yaku.RinshanKaihou);
		}
		else if (LiveWallCount == 0)
		{
			yaku.Add(Yaku.Haitei);
		}

		if (!_isRinshanDraw && !_hasAnyCallOccurred && _hands[CurrentTurn].Discards.Count == 0)
		{
			yaku.Add(CurrentTurn == DealerSeat ? Yaku.Tenhou : Yaku.Chiihou);
		}

		if (_doubleRiichiSeats.Contains(CurrentTurn) && yaku.Remove(Yaku.Riichi))
		{
			yaku.Add(Yaku.DaburuRiichi);
		}

		if (_ippatsuEligibleSeats.Contains(CurrentTurn))
		{
			yaku.Add(Yaku.Ippatsu);
		}

		WinningYaku = new Dictionary<Seat, IReadOnlyList<Yaku>> { [CurrentTurn] = yaku };

		var winningHan = new Dictionary<Seat, int>();
		var winningFu = new Dictionary<Seat, int>();
		var winningPoints = new Dictionary<Seat, int>();
		if (!HanCalculator.IsYakuman(yaku))
		{
			var han = HanCalculator.CalculateHan(yaku, _hands[CurrentTurn].IsMenzen) +
				CalculateDoraHan(_hands[CurrentTurn].ConcealedTiles, _hands[CurrentTurn].Melds, _hands[CurrentTurn].IsRiichi);
			var fu = FuCalculator.CalculateFu(
				_hands[CurrentTurn].ConcealedTiles, _hands[CurrentTurn].Melds, yaku, CurrentTurn, RoundWind, ronTile: null);
			winningHan[CurrentTurn] = han;
			winningFu[CurrentTurn] = fu;
			if (CurrentTurn == DealerSeat)
			{
				var each = ScoreCalculator.CalculateDealerTsumoPointsFromEach(han, fu, HonbaCount);
				winningPoints[CurrentTurn] = each * 3;
				foreach (var seat in _hands.Keys.Where(seat => seat != CurrentTurn))
				{
					_scores[seat] -= each;
				}

				_scores[CurrentTurn] += each * 3;
			}
			else
			{
				var (fromDealer, fromNonDealer) = ScoreCalculator.CalculateNonDealerTsumoPoints(han, fu, HonbaCount);
				winningPoints[CurrentTurn] = fromDealer + (fromNonDealer * 2);
				_scores[DealerSeat] -= fromDealer;
				foreach (var seat in _hands.Keys.Where(seat => seat != CurrentTurn && seat != DealerSeat))
				{
					_scores[seat] -= fromNonDealer;
				}

				_scores[CurrentTurn] += fromDealer + (fromNonDealer * 2);
			}
		}
		else
		{
			var yakumanCount = HanCalculator.CountYakuman(yaku);
			if (CurrentTurn == DealerSeat)
			{
				var each = ScoreCalculator.CalculateYakumanDealerTsumoPointsFromEach(yakumanCount, HonbaCount);
				winningPoints[CurrentTurn] = each * 3;
				foreach (var seat in _hands.Keys.Where(seat => seat != CurrentTurn))
				{
					_scores[seat] -= each;
				}

				_scores[CurrentTurn] += each * 3;
			}
			else
			{
				var (fromDealer, fromNonDealer) = ScoreCalculator.CalculateYakumanNonDealerTsumoPoints(yakumanCount, HonbaCount);
				winningPoints[CurrentTurn] = fromDealer + (fromNonDealer * 2);
				_scores[DealerSeat] -= fromDealer;
				foreach (var seat in _hands.Keys.Where(seat => seat != CurrentTurn && seat != DealerSeat))
				{
					_scores[seat] -= fromNonDealer;
				}

				_scores[CurrentTurn] += fromDealer + (fromNonDealer * 2);
			}
		}

		WinningHan = winningHan;
		WinningFu = winningFu;
		WinningPoints = winningPoints;
	}

	/// <summary>
	/// 荒牌流局（<see cref="IsExhaustiveDraw"/>）の点数を授受する。流し満貫（老頭牌・字牌のみを打牌し、
	/// 誰にも鳴かれなかった座席がいる場合）が成立していれば、通常の聴牌/ノーテン払いの代わりに
	/// 満貫ツモ相当の点数を授受する（複数座席が同時成立した場合はそれぞれ独立して適用する）。
	/// 流し満貫が無ければ通常通り聴牌/ノーテンを判定して点数を授受する。
	/// 供託（<see cref="RiichiStickPot"/>）はいずれの場合も誰も和了していないためそのまま残る。
	/// </summary>
	/// <exception cref="InvalidOperationException">
	/// <see cref="IsExhaustiveDraw"/>が<c>false</c>の場合、または既に<see cref="IsExhaustiveDrawSettled"/>が<c>true</c>の場合。
	/// </exception>
	public void SettleExhaustiveDraw()
	{
		if (!IsExhaustiveDraw)
		{
			throw new InvalidOperationException("荒牌流局の状態ではありません。");
		}

		if (IsExhaustiveDrawSettled)
		{
			throw new InvalidOperationException("荒牌流局の点数は既に確定しています。");
		}

		var nagashiManganSeats = _hands.Keys.Where(IsNagashiMangan).ToList();
		if (nagashiManganSeats.Count > 0)
		{
			foreach (var seat in nagashiManganSeats)
			{
				if (seat == DealerSeat)
				{
					var each = ScoreCalculator.CalculateDealerTsumoPointsFromEach(5, 30, HonbaCount);
					foreach (var other in _hands.Keys.Where(s => s != seat))
					{
						_scores[other] -= each;
					}

					_scores[seat] += each * 3;
				}
				else
				{
					var (fromDealer, fromNonDealer) = ScoreCalculator.CalculateNonDealerTsumoPoints(5, 30, HonbaCount);
					_scores[DealerSeat] -= fromDealer;
					foreach (var other in _hands.Keys.Where(s => s != seat && s != DealerSeat))
					{
						_scores[other] -= fromNonDealer;
					}

					_scores[seat] += fromDealer + (fromNonDealer * 2);
				}
			}

			NagashiManganSeats = nagashiManganSeats;
			TenpaiSeats = _hands.Where(pair => pair.Value.CalculateShanten() == 0).Select(pair => pair.Key).ToList();
			IsExhaustiveDrawSettled = true;
			return;
		}

		var tenpaiSeats = _hands.Where(pair => pair.Value.CalculateShanten() == 0).Select(pair => pair.Key).ToList();
		var (perTenpaiGain, perNotenLoss) = ScoreCalculator.CalculateExhaustiveDrawPayments(tenpaiSeats.Count);
		foreach (var seat in _hands.Keys)
		{
			_scores[seat] += tenpaiSeats.Contains(seat) ? perTenpaiGain : -perNotenLoss;
		}

		TenpaiSeats = tenpaiSeats;
		IsExhaustiveDrawSettled = true;
	}

	/// <summary>
	/// <paramref name="seat"/>の捨て牌が全て老頭牌・字牌で、かつ誰にも鳴かれていない場合に<c>true</c>を返す
	/// （流し満貫の判定）。
	/// </summary>
	private bool IsNagashiMangan(Seat seat) =>
		_hands[seat].Discards.Count > 0 &&
		!_seatsWithCalledDiscard.Contains(seat) &&
		_hands[seat].Discards.All(tile => tile.Suit == TileSuit.Honor || tile.Rank == 1 || tile.Rank == 9);

	/// <summary>この卓状態の独立した複製を返す（複製後は互いの操作が影響し合わない）。</summary>
	public MahjongEngine Clone()
	{
		var clonedHands = new Dictionary<Seat, Hand>();
		foreach (var (seat, hand) in _hands)
		{
			clonedHands[seat] = hand.Clone();
		}

		return new MahjongEngine(
			_wall.Clone(), clonedHands, CurrentTurn, LastDiscard, Winners, RoundWind, _isRinshanDraw, _isChankanTile,
			new Dictionary<Seat, int>(_scores), _hasAnyCallOccurred, _doubleRiichiSeats, _ippatsuEligibleSeats,
			HonbaCount, _riichiStickPot, DealerSeat, _seatsWithCalledDiscard, _temporarilyFuritenSeats,
			_permanentlyFuritenSeats)
		{
			WinningYaku = WinningYaku,
			WinningHan = WinningHan,
			WinningFu = WinningFu,
			WinningPoints = WinningPoints,
			IsTripleRonDraw = IsTripleRonDraw,
			IsSuufonRendaDraw = IsSuufonRendaDraw,
			IsSuuchaRiichiDraw = IsSuuchaRiichiDraw,
			IsKyuushuKyuuhaiDraw = IsKyuushuKyuuhaiDraw,
			IsSuukaikanDraw = IsSuukaikanDraw,
			TenpaiSeats = TenpaiSeats,
			IsExhaustiveDrawSettled = IsExhaustiveDrawSettled,
			NagashiManganSeats = NagashiManganSeats,
		};
	}

	private static Seat NextSeat(Seat seat) => seat switch
	{
		Seat.East => Seat.South,
		Seat.South => Seat.West,
		Seat.West => Seat.North,
		Seat.North => Seat.East,
		_ => throw new InvalidOperationException($"未知のSeatです: {seat}"),
	};

	/// <summary>
	/// <paramref name="from"/>から<see cref="NextSeat"/>を辿り、<paramref name="candidates"/>に最初に
	/// 一致する座席を返す（ダブロン時、放銃者に最も近い和了者が供託を総取りする、という判定に使う）。
	/// </summary>
	private static Seat FindClosestSeat(Seat from, IReadOnlyList<Seat> candidates)
	{
		var seat = NextSeat(from);
		while (!candidates.Contains(seat))
		{
			seat = NextSeat(seat);
		}

		return seat;
	}

	/// <summary>
	/// 表ドラ・赤ドラの翻数を計算する。リーチ中（<paramref name="isRiichi"/>）であれば裏ドラも加算する。
	/// </summary>
	private int CalculateDoraHan(IReadOnlyList<Tile> tiles, IReadOnlyList<Meld> melds, bool isRiichi)
	{
		var doraIndicators = new List<Tile>(_wall.DoraIndicators);
		if (isRiichi)
		{
			doraIndicators.AddRange(_wall.UraDoraIndicators);
		}

		return DoraCalculator.CountDora(tiles, melds, doraIndicators) + DoraCalculator.CountAkaDora(tiles, melds);
	}
}
