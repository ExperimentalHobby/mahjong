using System.Windows.Input;

namespace Mahjong.Wpf;

/// <summary>MVVMのコマンドバインディング用に<see cref="ICommand"/>を実装する簡易クラス。</summary>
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
	public event EventHandler? CanExecuteChanged
	{
		add => CommandManager.RequerySuggested += value;
		remove => CommandManager.RequerySuggested -= value;
	}

	/// <inheritdoc/>
	public bool CanExecute(object? parameter) => _canExecute?.Invoke() ?? true;

	/// <inheritdoc/>
	public void Execute(object? parameter) => _execute();
}
