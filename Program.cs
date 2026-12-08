using Avalonia;

namespace QinjiImuLinux
{
    /// <summary>Linux 版入口：Avalonia 跨平台应用。</summary>
    internal static class Program
    {
        [System.STAThread]
        public static void Main(string[] args) => BuildAvaloniaApp().StartWithClassicDesktopLifetime(args);

        public static AppBuilder BuildAvaloniaApp()
            => AppBuilder.Configure<App>()
                .UsePlatformDetect()
                .WithInterFont()
                .LogToTrace();
    }
}
