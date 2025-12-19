using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;

using AvaloniaNetApp.ViewModels;
using AvaloniaNetApp.Views;

namespace AvaloniaNetApp;

/// <summary>
/// Точка входа приложения Avalonia.
/// Определяет поведение при инициализации фреймворка и создаёт главное окно/представление
/// в зависимости от типа платформы (Desktop, Browser, Mobile и т.д.).
/// </summary>
/// <remarks>
/// Проект построен по шаблону Avalonia MVVM Cross-Platform, поэтому поддерживает
/// запуск как классического десктопного приложения (<see cref="IClassicDesktopStyleApplicationLifetime"/>),
/// так и однопредставленческих платформ (Browser/WebAssembly, Android, iOS) через
/// <see cref="ISingleViewApplicationLifetime"/>.
/// 
/// Во всех случаях главному окну/представлению назначается один и тот же <see cref="MainViewModel"/>.
/// </remarks>
public partial class App : Application
{
    /// <summary>
    /// Вызывается при загрузке приложения. Загружает XAML-ресурсы (стили, словари и т.д.).
    /// </summary>
    public override void Initialize()
    {
        AvaloniaXamlLoader.Load(this);
    }

    /// <summary>
    /// Вызывается после полной инициализации Avalonia.
    /// Создаёт и показывает главное окно или главное представление в зависимости от типа жизненного цикла приложения.
    /// </summary>
    public override void OnFrameworkInitializationCompleted()
    {
        // Десктопная платформа (Windows, macOS, Linux)
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            desktop.MainWindow = new MainWindow
            {
                DataContext = new MainViewModel()
            };
        }
        // Кросс-платформенные сценарии: Browser (WebAssembly), Android, iOS и т.д.
        else if (ApplicationLifetime is ISingleViewApplicationLifetime singleViewPlatform)
        {
            singleViewPlatform.MainView = new MainView
            {
                DataContext = new MainViewModel()
            };
        }

        base.OnFrameworkInitializationCompleted();
    }
}