namespace Mahjong.Wpf.Tests;

public class RelayCommandTests
{
	/// <summary>パス条件: canExecuteを指定しない場合、CanExecuteが常にtrueを返すこと。</summary>
	[Fact]
	public void CanExecute_NoCanExecuteDelegate_AlwaysReturnsTrue()
	{
		var command = new RelayCommand(() => { });

		Assert.True(command.CanExecute(null));
	}

	/// <summary>パス条件: canExecuteデリゲートの戻り値がそのままCanExecuteの結果になること。</summary>
	[Fact]
	public void CanExecute_CanExecuteDelegateReturnsFalse_ReturnsFalse()
	{
		var command = new RelayCommand(() => { }, () => false);

		Assert.False(command.CanExecute(null));
	}

	/// <summary>パス条件: Execute実行でexecuteデリゲートが呼び出されること。</summary>
	[Fact]
	public void Execute_Invoked_CallsExecuteDelegate()
	{
		var callCount = 0;
		var command = new RelayCommand(() => callCount++);

		command.Execute(null);

		Assert.Equal(1, callCount);
	}

	/// <summary>パス条件: Execute実行でCommandParameterがそのままexecuteデリゲートに渡されること。</summary>
	[Fact]
	public void GenericExecute_Invoked_PassesParameterToExecuteDelegate()
	{
		var received = "";
		var command = new RelayCommand<string>(value => received = value);

		command.Execute("5m");

		Assert.Equal("5m", received);
	}

	/// <summary>
	/// パス条件: RaiseCanExecuteChanged呼び出しでCanExecuteChangedイベントが発火すること
	/// （CommandManager.RequerySuggestedのみに依存せず、ViewModel側から明示的にボタンの有効/無効を再判定させるため）。
	/// </summary>
	[Fact]
	public void RaiseCanExecuteChanged_Invoked_RaisesCanExecuteChangedEvent()
	{
		var command = new RelayCommand(() => { });
		var raisedCount = 0;
		command.CanExecuteChanged += (_, _) => raisedCount++;

		command.RaiseCanExecuteChanged();

		Assert.Equal(1, raisedCount);
	}

	/// <summary>パス条件: 型付きRelayCommand&lt;T&gt;でもRaiseCanExecuteChanged呼び出しでCanExecuteChangedイベントが発火すること。</summary>
	[Fact]
	public void GenericRaiseCanExecuteChanged_Invoked_RaisesCanExecuteChangedEvent()
	{
		var command = new RelayCommand<string>(_ => { });
		var raisedCount = 0;
		command.CanExecuteChanged += (_, _) => raisedCount++;

		command.RaiseCanExecuteChanged();

		Assert.Equal(1, raisedCount);
	}

	/// <summary>
	/// パス条件: CommandParameterが未解決でnullのときにCanExecuteを呼んでも例外を投げず、falseを返すこと
	/// （WPFはバインディング解決前にCommandParameter=nullでCanExecuteを問い合わせることがあるため、
	/// 値型Tへの強制キャストで例外を投げるとWPF側でコマンドが機能しなくなる）。
	/// </summary>
	[Fact]
	public void GenericCanExecute_NullParameter_ReturnsFalseWithoutThrowing()
	{
		var command = new RelayCommand<int>(_ => { }, _ => true);

		var result = command.CanExecute(null);

		Assert.False(result);
	}

	/// <summary>パス条件: CommandParameterがnullのときにExecuteを呼んでも例外を投げず、executeデリゲートが呼ばれないこと。</summary>
	[Fact]
	public void GenericExecute_NullParameter_DoesNotThrowAndDoesNotInvokeDelegate()
	{
		var callCount = 0;
		var command = new RelayCommand<int>(_ => callCount++);

		command.Execute(null);

		Assert.Equal(0, callCount);
	}
}
