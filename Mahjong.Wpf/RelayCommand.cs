using System.Windows.Input;

namespace Mahjong.Wpf;

/// <summary>
/// MVVMのコマンドバインディング用に<see cref="ICommand"/>を実装する簡易クラス。
/// <see cref="CanExecuteChanged"/>は<see cref="System.Windows.Input.CommandManager.RequerySuggested"/>に
/// 依存せず、ViewModel側で状態が変わるたびに<see cref="RaiseCanExecuteChanged"/>を明示的に呼び出す前提とする
/// （CommandManagerのUIイベント起点の自動再判定だけでは、コマンド実行同士の連鎖でボタンの有効/無効判定が
/// 更新されないタイミングが生じ得るため）。
/// </summary>
public sealed class RelayCommand : ICommand
{
	private readonly Action _execute;
	private readonly Func<bool>? _canExecute;

	/// <summary>実行デリゲート<paramref name="execute"/>と、実行可否を判定するデリゲート<paramref name="canExecute"/>を受け取る。</summary>
	public RelayCommand(Action execute, Func<bool>? canExecute = null)
	{
		_execute = execute;
		_canExecute = canExecute;
	}

	/// <inheritdoc/>
	public event EventHandler? CanExecuteChanged;

	/// <inheritdoc/>
	public bool CanExecute(object? parameter) => _canExecute?.Invoke() ?? true;

	/// <inheritdoc/>
	public void Execute(object? parameter) => _execute();

	/// <summary><see cref="CanExecuteChanged"/>を発火させ、バインド先のボタン等に有効/無効の再判定を促す。</summary>
	public void RaiseCanExecuteChanged() => CanExecuteChanged?.Invoke(this, EventArgs.Empty);
}

/// <summary>
/// MVVMのコマンドバインディング用に<see cref="ICommand"/>を実装する簡易クラス（<c>CommandParameter</c>を
/// 型付きで受け取る版）。<see cref="CanExecuteChanged"/>の扱いは<see cref="RelayCommand"/>と同様。
/// </summary>
public sealed class RelayCommand<T> : ICommand
{
	private readonly Action<T> _execute;
	private readonly Func<T, bool>? _canExecute;

	/// <summary>実行デリゲート<paramref name="execute"/>と、実行可否を判定するデリゲート<paramref name="canExecute"/>を受け取る。</summary>
	public RelayCommand(Action<T> execute, Func<T, bool>? canExecute = null)
	{
		_execute = execute;
		_canExecute = canExecute;
	}

	/// <inheritdoc/>
	public event EventHandler? CanExecuteChanged;

	/// <summary>
	/// <inheritdoc/>
	/// WPFはバインディング解決前など<paramref name="parameter"/>が<typeparamref name="T"/>でない
	/// （<c>null</c>を含む）タイミングで問い合わせてくることがあるため、その場合は例外を投げず<c>false</c>を返す。
	/// </summary>
	public bool CanExecute(object? parameter) => parameter is T value && (_canExecute?.Invoke(value) ?? true);

	/// <summary>
	/// <inheritdoc/>
	/// <paramref name="parameter"/>が<typeparamref name="T"/>でない場合は何もしない（<see cref="CanExecute"/>参照）。
	/// </summary>
	public void Execute(object? parameter)
	{
		if (parameter is T value)
		{
			_execute(value);
		}
	}

	/// <summary><see cref="CanExecuteChanged"/>を発火させ、バインド先のボタン等に有効/無効の再判定を促す。</summary>
	public void RaiseCanExecuteChanged() => CanExecuteChanged?.Invoke(this, EventArgs.Empty);
}
