using System.Windows.Controls;
using System.Windows.Media.Animation;
using JuggTweaks.ViewModels;

namespace JuggTweaks.Views.Pages;

public partial class DashboardPage : System.Windows.Controls.UserControl
{
    public DashboardPage(DashboardViewModel viewModel)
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
 }
