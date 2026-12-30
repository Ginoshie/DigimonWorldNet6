using System;
using System.Windows.Input;
using DigimonWorld.Frontend.Common.ViewModelComponents;

namespace DigimonWorld.Frontend.Handheld.Pages;

/// <summary>A button of the menu. Its page is made the first time it opens, and stays after that.</summary>
public sealed class PageTab : BaseViewModel
{
    private readonly Lazy<object> _page;

    public PageTab(string name, string iconPath, Func<object> createPage, Action<PageTab> select)
    {
        _page = new Lazy<object>(createPage);
        Name = name;
        IconPath = iconPath;
        SelectCommand = new CommandHandler(() => select(this));
    }

    public string Name { get; }

    public string IconPath { get; }

    public ICommand SelectCommand { get; }

    public object Page => _page.Value;

    public bool IsOpened => _page.IsValueCreated;

    public bool IsSelected
    {
        get;
        set => SetField(ref field, value);
    }
}