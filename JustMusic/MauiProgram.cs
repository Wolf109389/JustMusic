using CommunityToolkit.Maui;
using JustMusic.Data;
using JustMusic.Views;
using JustMusic.Services;
using JustMusic.ViewModels;
using Microsoft.Extensions.Logging;
#if ANDROID
using JustMusic.Platforms.Android.Services;
#elif WINDOWS
using JustMusic.Platforms.Windows.Services;
//#elif IOS
//using JustMusic.Platforms.iOS.Services;
#endif

namespace JustMusic
{
    public static class MauiProgram
    {
        public static MauiApp CreateMauiApp()
        {
            var builder = MauiApp.CreateBuilder();
            builder
                .UseMauiApp<App>()
                .UseMauiCommunityToolkit()
                .UseMauiCommunityToolkitMediaElement(isAndroidForegroundServiceEnabled: false)
                .ConfigureFonts(fonts =>
                {
                    fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
                    fonts.AddFont("OpenSans-Semibold.ttf", "OpenSansSemibold");
                });

#if DEBUG
    		builder.Logging.AddDebug();
#endif

#if ANDROID
            builder.Services.AddSingleton<
                IExternalMusicService,
                AndroidExternalMusicService>();
#elif WINDOWS
            builder.Services.AddSingleton<
                IExternalMusicService,
                WindowsExternalMusicService>();
//#elif IOS
//            builder.Services.AddSingleton<
//                IExternalMusicService,
//                IOSExternalMusicService>();
#endif

            builder.Services.AddSingleton<AppData>();

            builder.Services.AddSingleton<PlayListPage>();
            builder.Services.AddSingleton<PlayListViewModel>();

            builder.Services.AddSingleton<MusicLibraryService>();
            builder.Services.AddSingleton<MusicImportService>();

            builder.Services.AddSingleton<BackendApiService>();
            builder.Services.AddTransient<ServerMusicViewModel>();
            builder.Services.AddTransient<ServerMusicPage>();

            return builder.Build();
        }
    }
}
