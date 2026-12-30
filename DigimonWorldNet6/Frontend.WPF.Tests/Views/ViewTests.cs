using DigimonWorld.Frontend.Common.EvolutionCalculator;
using System.Diagnostics;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using DigimonWorld.Frontend.WPF;
using DigimonWorld.Frontend.WPF.Windows.Dialogs;
using DigimonWorld.Frontend.WPF.Windows.Main;
using DigimonWorld.Frontend.WPF.Windows.Main.UserControls.DigiWiki.UserControls.Navigation.NavigationButtons;
using DigimonWorld.Frontend.WPF.Windows.Main.UserControls.EvolutionCalculator;
using MemoryAccess.MemoryValues.World;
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

    [TestCase(MoveStatus.CanLearn, "28% chance that your Digimon learns this move after a battle in which the enemy uses it")]
    [TestCase(MoveStatus.Learned, "Your Digimon already knows this move")]
    [TestCase(MoveStatus.CannotLearn, "Your Digimon can't learn this move")]
    [TestCase(MoveStatus.Unknown, "Connect to an emulator to see if your Digimon can learn this move")]
    public void EnemyMove_ShouldHaveATooltipThatExplainsIt(MoveStatus status, string expected)
    {
        // Arrange
        ResourceDictionary resources = new() { Source = new Uri("/Frontend.WPF;component/Windows/Main/UserControls/DigiRadar/DataTemplates/EnemyMoveTemplate.xaml", UriKind.Relative) };
        ContentPresenter view = new() { Content = new EnemyMove("Dokunemon", "Poison Claw", status, 28), ContentTemplate = (DataTemplate)resources["EnemyMoveTemplate"]! };
        view.Measure(_viewSize);
        UiThread.ProcessQueue();

        // Act
        ToolTip tooltip = (ToolTip)((FrameworkElement)VisualTreeHelper.GetChild(view, 0)).ToolTip;
        tooltip.DataContext = view.Content;
        UiThread.ProcessQueue();

        // Assert
        (tooltip.ContentStringFormat == null ? tooltip.Content : string.Format(tooltip.ContentStringFormat, tooltip.Content)).ShouldBe(expected);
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

    [TestCase("Hp", 0, 9999)]
    [TestCase("Mp", 0, 9999)]
    [TestCase("Off", 0, 999)]
    [TestCase("Def", 0, 999)]
    [TestCase("Speed", 0, 999)]
    [TestCase("Brains", 0, 999)]
    [TestCase("CareMistakes", 0, 9999)]
    [TestCase("Weight", 0, 99)]
    [TestCase("Happiness", -100, 100)]
    [TestCase("Discipline", 0, 100)]
    [TestCase("Battles", 0, 9999)]
    [TestCase("Techniques", 0, 56)]
    public void CalculatorField_ShouldOnlyPassOnAValueInRangeWhenLeft_WhenTextIsTyped(string name, int minimum, int maximum)
    {
        // Arrange
        ContentControl view = Create(typeof(EvolutionCalculatorUserControl));
        EvolutionCalculatorViewModel viewModel = (EvolutionCalculatorViewModel)view.DataContext;
        TextBox field = (TextBox)view.FindName(name);
        view.Measure(_viewSize);
        UiThread.ProcessQueue();

        // Act & Assert
        Fill(minimum).ShouldBe(minimum.ToString());
        Fill(maximum).ShouldBe(maximum.ToString());
        Fill(minimum - 1).ShouldBe(maximum.ToString());
        Fill(maximum + 1).ShouldBe(maximum.ToString());
        viewModel.Dispose();

        string? Fill(int number)
        {
            string? before = Stored();
            field.RaiseEvent(new RoutedEventArgs(UIElement.GotFocusEvent, field));
            field.Text.ShouldBeEmpty();
            field.Text = number.ToString();
            Stored().ShouldBe(before);
            field.RaiseEvent(new RoutedEventArgs(UIElement.LostFocusEvent, field));
            field.Text.ShouldBe(Stored());

            return Stored();
        }

        string? Stored() => (string?)typeof(EvolutionCalculatorViewModel).GetProperty(name)!.GetValue(viewModel);
    }

    [Test]
    public void CalculatorField_ShouldPassOnTheTypedValue_WhenAButtonOrTheBackgroundIsPressed()
    {
        // Arrange
        MainWindow window = new();
        FrameworkElement root = (FrameworkElement)window.Content;
        object mainViewModel = window.DataContext;
        window.Content = null;
        root.DataContext = mainViewModel;
        Window host = new() { Content = root, WindowStyle = WindowStyle.None, AllowsTransparency = true, Opacity = 0, ShowInTaskbar = false, ShowActivated = false };
        host.Show();
        UiThread.ProcessQueue();
        ContentControl view = (ContentControl)((MainWindowViewModel)mainViewModel).CurrentSelectedMainWindowContent;
        EvolutionCalculatorViewModel viewModel = (EvolutionCalculatorViewModel)view.DataContext;
        TextBox field = (TextBox)view.FindName("Hp");
        Button button = ((Grid)((GroupBox)((Grid)field.Parent).Parent).Parent).Children.OfType<Button>().Single();

        // Act & Assert
        Fill("500");
        Press(button);
        viewModel.Hp.ShouldBe("500");

        Fill("600");
        Press(field);
        viewModel.Hp.ShouldBe("500");
        Press(root);
        viewModel.Hp.ShouldBe("600");
        host.Close();

        void Fill(string text)
        {
            field.Focus();
            Keyboard.FocusedElement.ShouldBe(field);
            field.Text.ShouldBeEmpty();
            field.Text = text;
        }

        static void Press(UIElement element) => element.RaiseEvent(new MouseButtonEventArgs(Mouse.PrimaryDevice, 0, MouseButton.Left) { RoutedEvent = UIElement.PreviewMouseDownEvent });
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