using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace Mahjong.Wpf.ViewModels;

/// <summary>MVVMのViewModel共通の基底クラス。プロパティ変更通知（<see cref="INotifyPropertyChanged"/>）を提供する。</summary>
public abstract class ViewModelBase : INotifyPropertyChanged
{
	/// <inheritdoc/>
	public event PropertyChangedEventHandler? PropertyChanged;

	/// <summary>
	/// <paramref name="field"/>に<paramref name="value"/>を設定する。値が変化した場合のみ
	/// <see cref="PropertyChanged"/>を発火し<c>true</c>を返す。変化しなければ何もせず<c>false</c>を返す。
	/// </summary>
	protected bool SetField<T>(ref T field, T value, [CallerMemberName] string? propertyName = null)
	{
		if (EqualityComparer<T>.Default.Equals(field, value))
		{
			return false;
		}

		field = value;
		PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
		return true;
	}
}
