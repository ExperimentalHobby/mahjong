namespace Mahjong.Core.Domain;

/// <summary>半荘の長さ（東場・南場をどこまで行うか）。</summary>
public enum MatchLength
{
	/// <summary>半荘戦。東場・南場の両方を行う。</summary>
	Hanchan,

	/// <summary>東風戦。東場のみで終局する。</summary>
	Tonpuusen,
}
