using System.Diagnostics;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using DigimonWorld.Frontend.WPF;
using DigimonWorld.Frontend.WPF.Windows.Dialogs;
using DigimonWorld.Frontend.WPF.Windows.Main.UserControls.DigiWiki.UserControls.Navigation.NavigationButtons;
using DigimonWorld.Frontend.WPF.Windows.Main.UserControls.EvolutionCalculator;
using NUnit.Framework;
using Shouldly;

namespace Frontend.WPF.Tests.Views;

/// <summary>
/// Creates and lays out every view without showing it. Catches missing resources, broken XAML and bindings to properties that do not exist.
/// </summary>
[TestFixture]
[Apartment(ApartmentState.STA)]
public sealed class ViewTests
{
    private static readonly Size _viewSize = new(1200, 900);

    private static IEnumerable<Type> Views => typeof(App).Assembly.GetTypes()
        .Where(type => !type.IsAbstract && (type.IsSubclassOf(typeof(UserControl)) || type.IsSubclassOf(typeof(Window))))
        .OrderBy(type => type.FullName, StringComparer.Ordinal);

    [SetUp]
    public void SetUp() => UiThread.Initialize();

    [TearDown]
    public void TearDown() => SynchronizationContext.SetSynchronizationContext(null);

    [TestCaseSource(nameof(Views))]
    public void View_ShouldLoadWithoutBindingErrors_WhenLaidOut(Type viewType)
    {
        // Arrange
        BindingErrorListener listener = new();
        PresentationTraceSources.Refresh();
        PresentationTraceSources.DataBindingSource.Switch.Level = SourceLevels.Error;
        PresentationTraceSources.DataBindingSource.Listeners.Add(listener);
        ContentControl? view = null;

        try
        {
            // Act
            view = Create(viewType);
            FrameworkElement root = view is Window ? (FrameworkElement)view.Content : view;
            root.Measure(_viewSize);
            root.Arrange(new Rect(_viewSize));
            root.UpdateLayout();
            UiThread.ProcessQueue();

            // Assert
            listener.Errors.ShouldBeEmpty();
        } finally
        {
            PresentationTraceSources.DataBindingSource.Listeners.Remove(listener);
            (view?.DataContext as IDisposable)?.Dispose();
        }
    }

    [Test]
    public void WikiNavigationButtons_ShouldEachHaveTheirOwnTooltip_WhenHovered()
    {
        // Act
        List<string> tooltips = Views.Where(type => type.IsSubclassOf(typeof(TopicNavigationButtonBase)))
            .Select(type => (StackPanel)Create(type).Content)
            .Select(panel => (string)((ToolTip)panel.Children.OfType<Button>().Single().ToolTip).Content)
            .ToList();

        // Assert
        tooltips.ShouldNotBeEmpty();
        tooltips.ShouldBeUnique();
    }

    [Test]
    public void CalculateButton_ShouldBeAsWideAsTheLabelsAndFieldsTogether()
    {
        // Arrange
        ContentControl view = Create(typeof(EvolutionCalculatorUserControl));
        TextBox field = (TextBox)view.FindName("Hp");
        Grid fields = (Grid)field.Parent;
        Button button = ((Grid)((GroupBox)fields.Parent).Parent).Children.OfType<Button>().Single();

        // Act
        view.Measure(_viewSize);
        view.Arrange(new Rect(_viewSize));
        view.UpdateLayout();

        // Assert
        double labelLeft = fields.Children.OfType<Label>().Min(label => label.TranslatePoint(new Point(0, 0), view).X);
        double fieldRight = field.TranslatePoint(new Point(field.ActualWidth, 0), view).X;
        double buttonLeft = button.TranslatePoint(new Point(0, 0), view).X;
        double buttonRight = button.TranslatePoint(new Point(button.ActualWidth, 0), view).X;
        (view.DataContext as IDisposable)?.Dispose();
        buttonLeft.ShouldBe(labelLeft, 1);
        buttonRight.ShouldBe(fieldRight, 1);
    }

    [Test]
    public void YesNoDialog_ShouldReturnTrue_WhenYesIsChosen()
    {
        // Arrange
        JijimonYesNoDialog dialog = new("Update?");
        JijimonYesNoDialogViewModel sut = (JijimonYesNoDialogViewModel)dialog.DataContext;

        // Act
        sut.YesCommand.Execute(null);

        // Assert
        dialog.Result.ShouldBeTrue();
    }

    [Test]
    public void YesNoDialog_ShouldHideButtonsAndDefaultToNo_WhenUsedAsProgressDialog()
    {
        // Arrange
        JijimonYesNoDialog dialog = new("Downloading");
        JijimonYesNoDialogViewModel sut = (JijimonYesNoDialogViewModel)dialog.DataContext;

        // Act
        sut.HideButtons();

        // Assert
        sut.ButtonsVisible.ShouldBeFalse();
        dialog.Result.ShouldBeFalse();
    }

    private static ContentControl Create(Type viewType)
    {
        ConstructorInfo constructor = viewType.GetConstructors().Single();

        object?[] arguments = constructor.GetParameters()
            .Select(parameter => parameter.ParameterType switch
            {
                { } type when type == typeof(string) => "text",
                { } type when type == typeof(Action) => () => { },
                { } type when type == typeof(Action<string, Action<string>>) => (Action<string, Action<string>>)((text, update) => update(text)),
                _ => (object?)null
            })
            .ToArray();

        return (ContentControl)constructor.Invoke(arguments);
    }

    private sealed class BindingErrorListener : TraceListener
    {
        public List<string> Errors { get; } = [];

        public override void Write(string? message)
        {
        }

        public override void WriteLine(string? message)
        {
            // An image without a value yet (no emulator connected) simply stays empty.
            if (message is not null && !message.StartsWith("Cannot convert '<null>'"))
            {
                Errors.Add(message);
            }
        }
    }
}