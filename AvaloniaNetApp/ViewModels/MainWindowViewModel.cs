using ReactiveUI;
using System;
using System.Reactive;

namespace AvaloniaNetApp.ViewModels;

public class MainWindowViewModel : ViewModelBase
{
    private ViewModelBase _currentView;

    public ViewModelBase CurrentView
    {
        get => _currentView;
        set => this.RaiseAndSetIfChanged(ref _currentView, value);
    }
    private MainViewModel _mainView = new();
    private GenerateGraphViewModel _generateView = new();


    // Команды для переключения представлений
    //public ReactiveCommand<Unit, Unit> ShowMainViewCommand { get; }
    //public ReactiveCommand<Unit, Unit> ShowGenerateGraphViewCommand { get; }
    //public ReactiveCommand<Unit, Unit> CloseCurrentViewCommand { get; }

    public MainWindowViewModel()
    {
        // Стартовое окно
        CurrentView = _mainView;

        //ShowMainViewCommand = ReactiveCommand.Create(() =>
        //{
        //    CurrentView = new MainViewModel();
        //});

        //ShowGenerateGraphViewCommand = ReactiveCommand.Create(() =>
        //{
        //    CurrentView = new GenerateGraphViewModel();
        //});

        //// Закрытие текущего View и возврат к MainView
        //CloseCurrentViewCommand = ReactiveCommand.Create(() =>
        //{
        //    CurrentView = new MainViewModel();
        //});
    }
}
