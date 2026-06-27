using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media.Animation;
using JuggTweaks.ViewModels;

namespace JuggTweaks.Views.Pages;

public partial class GameBoosterPage : System.Windows.Controls.UserControl
{
    public GameBoosterPage(GameBoosterViewModel viewModel)
    {
        InitializeComponent();
         DataContext = viewModel;
         Loaded += (s, e) =>
         {
             if (App.AnimationsEnabled && Resources["FadeIn"] is Storyboard sb)
                 RootPanel.BeginStoryboard(sb);
             else
                 RootPanel.Opacity = 1;
         };
     }

     private void GamesScrollViewer_PreviewMouseWheel(object sender, MouseWheelEventArgs e)
     {
         if (sender is ScrollViewer sv)
         {
             sv.ScrollToHorizontalOffset(sv.HorizontalOffset - e.Delta);
             e.Handled = true;
         }
     }
 }
