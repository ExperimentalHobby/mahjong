namespace Mahjong.Core.Domain;

/// <summary>四人麻雀の牌山（山札）。</summary>
public sealed class Wall
{
	private const int DeadWallSize = 14;

	private static readonly Seat[] DealingOrder = [Seat.East, Seat.South, Seat.West, Seat.North];

	private const int MaxKanDoraCount = 4;

	private readonly List<Tile> _liveWall;
	private readonly List<Tile> _deadWall;
	private int _revealedKanDoraCount;

	/// <summary>テスト用に牌山を直接組み立てるための内部コンストラクタ。</summary>
	internal Wall(List<Tile> liveWall, List<Tile> deadWall, int revealedKanDoraCount = 0)
	{
		_liveWall = liveWall;
		_deadWall = deadWall;
		_revealedKanDoraCount = revealedKanDoraCount;
	}

	/// <summary>生牌山の残り枚数。</summary>
	public int LiveWallCount => _liveWall.Count;

	/// <summary>初期ドラ表示牌（王牌から1枚）。カンドラを含む全てのドラ表示牌は<see cref="DoraIndicators"/>を使う。</summary>
	public Tile DoraIndicator => _deadWall[0];

	/// <summary>
	/// 裏ドラ表示牌（王牌から1枚。リーチして和了した場合のみ<see cref="DoraCalculator"/>で使う）。
	/// カン裏ドラを含む全ての裏ドラ表示牌は<see cref="UraDoraIndicators"/>を使う。
	/// </summary>
	public Tile UraDoraIndicator => _deadWall[1];

	/// <summary>
	/// 表ドラ表示牌の一覧（初期ドラ+公開済みカンドラ）。<see cref="DrawReplacement"/>による補充対象に
	/// ならない安定した位置（deadWall[0,2,4,6,8]）から、カン成立回数（最大4）に応じて取り出す。
	/// </summary>
	public IReadOnlyList<Tile> DoraIndicators =>
		Enumerable.Range(0, 1 + _revealedKanDoraCount).Select(i => _deadWall[i * 2]).ToList();

	/// <summary>
	/// 裏ドラ表示牌の一覧（初期裏ドラ+公開済みカン裏ドラ）。<see cref="DoraIndicators"/>と対になる
	/// 位置（deadWall[1,3,5,7,9]）から、カン成立回数（最大4）に応じて取り出す。
	/// </summary>
	public IReadOnlyList<Tile> UraDoraIndicators =>
		Enumerable.Range(0, 1 + _revealedKanDoraCount).Select(i => _deadWall[(i * 2) + 1]).ToList();

	/// <summary>
	/// 136枚をシャッフルし、王牌14枚を分離した牌山を生成する。
	/// 生牌山は136-14=122枚となる。
	/// </summary>
	public static Wall CreateShuffled(Random random)
	{
		var tiles = new List<Tile>(CreateStandardTileSet());

		for (var i = tiles.Count - 1; i > 0; i--)
		{
			var j = random.Next(i + 1);
			(tiles[i], tiles[j]) = (tiles[j], tiles[i]);
		}

		var deadWall = tiles.GetRange(tiles.Count - DeadWallSize, DeadWallSize);
		var liveWall = tiles.GetRange(0, tiles.Count - DeadWallSize);

		return new Wall(liveWall, deadWall);
	}

	/// <summary>この牌山の独立した複製を返す（複製後は互いのDraw()/DrawReplacement()が影響し合わない）。</summary>
	public Wall Clone() => new(new List<Tile>(_liveWall), new List<Tile>(_deadWall), _revealedKanDoraCount);

	/// <summary>
	/// カン成立時に王牌から嶺上牌を1枚引く。王牌を14枚に保つため、生牌山の末尾から1枚を王牌に補充する
	/// （ドラ表示牌の位置＝deadWall[0,2,4,6,8]・裏ドラ表示牌の位置＝deadWall[1,3,5,7,9]は補充対象にしない）。
	/// あわせて新しいカンドラを1つ公開する（最大4つまで。<see cref="DoraIndicators"/>参照）。
	/// </summary>
	/// <exception cref="InvalidOperationException">生牌山が0枚のときに呼び出した場合。</exception>
	public Tile DrawReplacement()
	{
		if (_liveWall.Count == 0)
		{
			throw new InvalidOperationException("生牌山が尽きているため嶺上牌を引けません。");
		}

		var rinshanTile = _deadWall[^1];
		_deadWall.RemoveAt(_deadWall.Count - 1);

		_deadWall.Add(_liveWall[^1]);
		_liveWall.RemoveAt(_liveWall.Count - 1);

		if (_revealedKanDoraCount < MaxKanDoraCount)
		{
			_revealedKanDoraCount++;
		}

		return rinshanTile;
	}

	/// <summary>生牌山から1枚引く。</summary>
	/// <exception cref="InvalidOperationException">生牌山が0枚のときに呼び出した場合。</exception>
	public Tile Draw()
	{
		if (_liveWall.Count == 0)
		{
			throw new InvalidOperationException("生牌山が尽きています。");
		}

		var tile = _liveWall[^1];
		_liveWall.RemoveAt(_liveWall.Count - 1);
		return tile;
	}

	/// <summary>
	/// 配牌として East→South→West→North の順に各13枚を生牌山から引く。
	/// 東家の14枚目（最初のツモ）はここには含めない。
	/// </summary>
	public IReadOnlyDictionary<Seat, IReadOnlyList<Tile>> DealInitialHands()
	{
		var hands = new Dictionary<Seat, IReadOnlyList<Tile>>();

		foreach (var seat in DealingOrder)
		{
			var hand = new List<Tile>(13);
			for (var i = 0; i < 13; i++)
			{
				hand.Add(Draw());
			}

			hands[seat] = hand;
		}

		return hands;
	}

	/// <summary>
	/// 四人麻雀で使う136枚の牌一式を、シャッフルしていない決定的な順序で生成する。
	/// 数牌の各スートのRank=5は1枚を赤ドラとする。
	/// </summary>
	internal static IReadOnlyList<Tile> CreateStandardTileSet()
	{
		var tiles = new List<Tile>(136);

		foreach (var suit in new[] { TileSuit.Man, TileSuit.Pin, TileSuit.Sou })
		{
			for (var rank = 1; rank <= 9; rank++)
			{
				for (var copy = 0; copy < 4; copy++)
				{
					var isRedFive = rank == 5 && copy == 0;
					tiles.Add(new Tile(suit, rank, isRedFive));
				}
			}
		}

		for (var rank = 1; rank <= 7; rank++)
		{
			for (var copy = 0; copy < 4; copy++)
			{
				tiles.Add(new Tile(TileSuit.Honor, rank));
			}
		}

		return tiles;
	}
}
