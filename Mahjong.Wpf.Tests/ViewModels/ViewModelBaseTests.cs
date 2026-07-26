using Mahjong.Wpf.ViewModels;

namespace Mahjong.Wpf.Tests.ViewModels;

public class ViewModelBaseTests
{
	private sealed class TestViewModel : ViewModelBase
	{
		private int _value;

		public int Value
		{
			get => _value;
			set => SetField(ref _value, value);
		}
	}

	/// <summary>パス条件: 値を変更するとPropertyChangedイベントが変更したプロパティ名で発火すること。</summary>
	[Fact]
	public void SetField_ValueChanges_RaisesPropertyChanged()
	{
		var viewModel = new TestViewModel();
		var raisedPropertyNames = new List<string?>();
		viewModel.PropertyChanged += (_, e) => raisedPropertyNames.Add(e.PropertyName);

		viewModel.Value = 1;

		Assert.Equal(["Value"], raisedPropertyNames);
	}

	/// <summary>パス条件: 現在の値と同じ値を設定した場合はPropertyChangedイベントが発火しないこと。</summary>
	[Fact]
	public void SetField_SameValue_DoesNotRaisePropertyChanged()
	{
		var viewModel = new TestViewModel { Value = 1 };
		var raisedCount = 0;
		viewModel.PropertyChanged += (_, _) => raisedCount++;

		viewModel.Value = 1;

		Assert.Equal(0, raisedCount);
	}
}
