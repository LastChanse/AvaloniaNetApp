using System;
using Avalonia.Controls;
using Avalonia.Controls.Templates;
using AvaloniaNetApp.ViewModels;
using AvaloniaNetApp.Views;

namespace AvaloniaNetApp;

/// <summary>
/// Автоматически находит View по имени ViewModel.
/// Например, для MainViewModel → MainView.
/// </summary>
public class ViewLocator : IDataTemplate
{
    public Control? Build(object? data)
    {
        Console.WriteLine("🔧 ViewLocator.Build вызван для: " + data?.GetType().Name);
        return new MainView();
        //if (data is null)
        //    return new TextBlock { Text = "No view found" };

        //var name = data.GetType().FullName!.Replace("ViewModel", "View");
        //var type = Type.GetType(name);

        //if (type is not null && Activator.CreateInstance(type) is Control control)
        //    return control;

        //return new TextBlock { Text = "Not Found: " + name };
    }

    public bool Match(object? data) => data is ViewModelBase;
}
