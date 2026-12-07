using System.IO;
using System.Net.Http;
using System.Security;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using MySystemGui.Services;

namespace MySystemGui;

/// <summary>
/// Interaction logic for App.xaml
/// </summary>
public partial class App : Application
{
    private readonly ReleaseIntegrityVerifier _integrityVerifier = new();

    protected override async void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

#if DEBUG
        ShowMainWindow();
        return;
#endif

        ShutdownMode = ShutdownMode.OnExplicitShutdown;
        var checkWindow = CreateCheckWindow();
        using var checkCancellation = new CancellationTokenSource();
        var verificationFinished = false;
        checkWindow.Closing += (_, _) =>
        {
            if (!verificationFinished)
            {
                checkCancellation.Cancel();
            }
        };
        checkWindow.Show();

        try
        {
            var executablePath = Environment.ProcessPath
                ?? throw new InvalidOperationException("The running executable path could not be determined.");
            var result = await _integrityVerifier.VerifyAsync(executablePath, checkCancellation.Token);
            verificationFinished = true;
            checkWindow.Close();

            if (!result.IsVerified)
            {
                MessageBox.Show(
                    result.Message,
                    "MAS GUI - Integrity Check Failed",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
                Shutdown(1);
                return;
            }
        }
        catch (OperationCanceledException) when (checkCancellation.IsCancellationRequested)
        {
            verificationFinished = true;
            Shutdown();
            return;
        }
        catch (Exception ex) when (
            ex is HttpRequestException or OperationCanceledException or JsonException or IOException or
                UnauthorizedAccessException or SecurityException or InvalidOperationException)
        {
            verificationFinished = true;
            if (checkWindow.IsVisible)
            {
                checkWindow.Close();
            }

            MessageBox.Show(
                "The app could not verify its files against GitHub Releases. Check your Internet connection or GitHub availability, then try again.\n\n" +
                ex.Message,
                "MAS GUI - Online Verification Required",
                MessageBoxButton.OK,
                MessageBoxImage.Error);
            Shutdown(1);
            return;
        }

        ShowMainWindow();
    }

    private void ShowMainWindow()
    {
        var mainWindow = new MainWindow();
        MainWindow = mainWindow;
        ShutdownMode = ShutdownMode.OnMainWindowClose;
        mainWindow.Show();
    }

    private static Window CreateCheckWindow() => new()
    {
        Title = "MAS GUI",
        Width = 380,
        Height = 140,
        ResizeMode = ResizeMode.NoResize,
        WindowStartupLocation = WindowStartupLocation.CenterScreen,
        Background = new SolidColorBrush(Color.FromRgb(16, 16, 20)),
        Foreground = new SolidColorBrush(Color.FromRgb(243, 244, 246)),
        Content = new StackPanel
        {
            Margin = new Thickness(24),
            VerticalAlignment = VerticalAlignment.Center,
            Children =
            {
                new TextBlock
                {
                    Text = "Checking this app against GitHub Releases...",
                    Margin = new Thickness(0, 0, 0, 16),
                    FontSize = 14
                },
                new ProgressBar
                {
                    IsIndeterminate = true,
                    Height = 8,
                    Background = new SolidColorBrush(Color.FromRgb(42, 48, 56)),
                    Foreground = new SolidColorBrush(Color.FromRgb(16, 185, 129))
                }
            }
        }
    };
}

