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
}
