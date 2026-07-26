using Mahjong.Core.AI;

namespace Mahjong.Wpf.ViewModels;

/// <summary>
/// 対局画面のViewModel。CPU AIの生成はコンストラクタインジェクションで受け取り、テスト時はFakeに
/// 差し替え可能にする。対局状態のバインディングは未実装（雛形段階）。
/// </summary>
public sealed class GameViewModel : ViewModelBase
{
	private readonly Func<AIDifficulty, Random, IAIStrategy> _createAIStrategy;

	/// <summary>
	/// AI生成デリゲート<paramref name="createAIStrategy"/>を受け取ってこのViewModelを生成する。
	/// 省略時は<see cref="AIStrategyFactory.Create"/>を使う。
	/// </summary>
	public GameViewModel(Func<AIDifficulty, Random, IAIStrategy>? createAIStrategy = null)
	{
		_createAIStrategy = createAIStrategy ?? AIStrategyFactory.Create;
	}

	/// <summary>注入されたAI生成デリゲートを使って、指定した難易度のCPU戦略を生成する。</summary>
	internal IAIStrategy CreateAIStrategy(AIDifficulty difficulty, Random random) => _createAIStrategy(difficulty, random);
}
