using System.Windows;
using Mahjong.Wpf.ViewModels;

namespace Mahjong.Wpf;

/// <summary>
/// Interaction logic for MainWindow.xaml
/// </summary>
public partial class MainWindow : Window
{
	public MainWindow()
	{
		InitializeComponent();
		DataContext = new GameViewModel();
	}
}
