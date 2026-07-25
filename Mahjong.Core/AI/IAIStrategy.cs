using Mahjong.Core.Domain;

namespace Mahjong.Core.AI;

/// <summary>
/// 四人麻雀のCPUプレイヤーが打牌・リーチ・カン・和了・鳴きの判断を行うための戦略インターフェース。
/// <see cref="MahjongEngine.CurrentTurn"/>が対象の判断は<see cref="Seat"/>引数を取らず、他家の捨て牌への
/// 反応（ポン・チー・大明槓・ロン）は判断対象の座席を<see cref="Seat"/>引数で受け取る。
/// </summary>
public interface IAIStrategy
{
	/// <summary><see cref="MahjongEngine.CurrentTurn"/>が打牌する牌を選ぶ。</summary>
	Tile ChooseDiscard(MahjongEngine engine);

	/// <summary>
	/// <see cref="MahjongEngine.CurrentTurn"/>がリーチ宣言する場合、打牌する牌を返す。
	/// リーチしない場合は<c>null</c>。
	/// </summary>
	Tile? ChooseRiichiTile(MahjongEngine engine);

	/// <summary>
	/// <see cref="MahjongEngine.CurrentTurn"/>が暗槓を宣言する場合、対象の牌を返す。
	/// 宣言しない場合は<c>null</c>。
	/// </summary>
	Tile? ChooseClosedKanTile(MahjongEngine engine);

	/// <summary>
	/// <see cref="MahjongEngine.CurrentTurn"/>が加槓を宣言する場合、対象の牌を返す。
	/// 宣言しない場合は<c>null</c>。
	/// </summary>
	Tile? ChooseAddedKanTile(MahjongEngine engine);

	/// <summary><see cref="MahjongEngine.CurrentTurn"/>がツモ和了を宣言するかどうか。</summary>
	bool ShouldTsumo(MahjongEngine engine);

	/// <summary><see cref="MahjongEngine.CurrentTurn"/>が九種九牌を宣言するかどうか。</summary>
	bool ShouldDeclareKyuushuKyuuhai(MahjongEngine engine);

	/// <summary>
	/// <paramref name="caller"/>が直前の捨て牌に対してポンする場合、使用する手牌2枚を返す。
	/// しない場合は<c>null</c>。
	/// </summary>
	(Tile HandTile1, Tile HandTile2)? ChoosePonTiles(MahjongEngine engine, Seat caller);

	/// <summary>
	/// <paramref name="caller"/>が直前の捨て牌に対してチーする場合、使用する手牌2枚を返す。
	/// しない場合は<c>null</c>。
	/// </summary>
	(Tile HandTile1, Tile HandTile2)? ChooseChiTiles(MahjongEngine engine, Seat caller);

	/// <summary>
	/// <paramref name="caller"/>が直前の捨て牌に対して大明槓する場合、使用する手牌3枚を返す。
	/// しない場合は<c>null</c>。
	/// </summary>
	(Tile HandTile1, Tile HandTile2, Tile HandTile3)? ChooseOpenKanTiles(MahjongEngine engine, Seat caller);

	/// <summary><paramref name="caller"/>が直前の捨て牌に対してロン宣言するかどうか。</summary>
	bool ShouldRon(MahjongEngine engine, Seat caller);
}
