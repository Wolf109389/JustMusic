using JustMusic.ViewModels;

namespace JustMusic.Views;

public partial class ServerMusicPage : ContentPage
{
    public ServerMusicPage()
    {
        InitializeComponent();

        // Отримуємо ViewModel разом з усіма залежностями з DI
        BindingContext = IPlatformApplication.Current?.Services.GetService<ServerMusicViewModel>();
    }

    public ServerMusicPage(ServerMusicViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }
}