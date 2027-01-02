using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;
using DigimonWorld.Frontend.Common.Constants;
using DigimonWorld.Frontend.WPF;
using DigimonWorld.Frontend.WPF.Windows.Main.UserControls.DigiWiki;
using DigimonWorld.Frontend.WPF.Windows.Main.UserControls.DigiWiki.UserControls;
using NUnit.Framework;
using Shared.Enums;
using Shared.Services;
using Shouldly;

namespace Frontend.WPF.Tests.DigiWiki;

[TestFixture]
[Apartment(ApartmentState.STA)]
public sealed class DigiWikiViewModelTests
{
    private DigiWikiViewModel _sut = null!;

    private static IEnumerable<string> TopicCommands => CommandNames(typeof(DigiWikiViewModel)).Where(name => name.EndsWith("TopicCommand"));

    private static IEnumerable<System.Type> Topics => typeof(App).Assembly.GetTypes().Where(type => type.IsSubclassOf(typeof(TopicViewModelBase)));

    [SetUp]
    public void SetUp()
    {
        UiThread.Initialize();
        _sut = new DigiWikiViewModel();
    }

    [TearDown]
    public void TearDown()
    {
        _sut.Dispose();
        SynchronizationContext.SetSynchronizationContext(null);
    }

    [TestCaseSource(nameof(TopicCommands))]
    public void TopicCommand_ShouldShowAndHighlightItsTopic_WhenExecuted(string commandName)
    {
        // Act
        Execute(_sut, commandName);

        // Assert - the highlight name is the topic's name, which the menu buttons compare with
        _sut.CurrentSelectedDigiWikiContent.GetType().Name.ShouldBe($"{_sut.ActiveTopic}TopicUserControl");
        commandName.ShouldStartWith($"Open{_sut.ActiveTopic.Replace("Injured", "Injury")}");
    }

    [TestCase(nameof(DigiWikiViewModel.OpenTamerMechanicChapterCommand), "TamerMechanicTopicsMenuNavigation")]
    [TestCase(nameof(DigiWikiViewModel.OpenConditionsChapterCommand), "ConditionTopicsMenuNavigation")]
    [TestCase(nameof(DigiWikiViewModel.OpenChaptersCommand), "ChapterMenuNavigation")]
    [TestCase(nameof(DigiWikiViewModel.OpenCombatChapterCommand), "CombatTopicsMenuNavigation")]
    public void ChapterCommand_ShouldShowItsMenuAndClearHighlight_WhenExecuted(string commandName, string expectedMenu)
    {
        // Arrange
        _sut.OpenFinisherTopicCommand.Execute(null);

        // Act
        Execute(_sut, commandName);

        // Assert
        _sut.CurrentSelectedMenuNavigation.GetType().Name.ShouldBe(expectedMenu);
        _sut.ActiveTopic.ShouldBeEmpty();
    }

    [TestCaseSource(nameof(Topics))]
    public void TopicSpeakCommands_ShouldEachShowADifferentText_WhenExecuted(System.Type topicType)
    {
        // Arrange
        TopicViewModelBase topic = CreateTopic(topicType);
        List<string> texts = [];

        // Act
        foreach (string commandName in CommandNames(topicType).Where(name => name.StartsWith("Speak") && name != nameof(TopicViewModelBase.SpeakShellFactCommand)))
        {
            Execute(topic, commandName);
            texts.Add(topic.ShellmonText);
        }

        // Assert
        texts.ShouldAllBe(text => !string.IsNullOrWhiteSpace(text));
        texts.ShouldBeUnique();
    }

    [TestCaseSource(nameof(Topics))]
    public void Topic_ShouldOpenWithItsOwnText_WhenCreated(System.Type topicType)
    {
        // Arrange
        TopicViewModelBase topic = CreateTopic(topicType);
        string openingText = topic.ShellmonText;

        // Act
        topic.SpeakWikiTextCommand.Execute(null);

        // Assert
        openingText.ShouldBe(topic.ShellmonText);

        topic.SpeakShellFactCommand.Execute(null);
        topic.ShellmonText.ShouldNotBeNullOrWhiteSpace();
    }

    [TestCaseSource(nameof(TopicCommands))]
    public void Texts_ShouldFitInTheTextBox_ForEveryTopic(string commandName)
    {
        // Arrange
        NarratorMode originalMode = UserConfigurationManager.SpeakingSimulatorConfig.NarratorMode;
        UserConfigurationManager.SetNarratorMode(NarratorMode.Instant);
        DigiWikiUserControl page = new();
        DigiWikiViewModel wiki = (DigiWikiViewModel)page.DataContext;

        try
        {
            Execute(wiki, commandName);
            Size size = new(1093, 565);
            page.Measure(size);
            page.Arrange(new Rect(size));
            UserControl content = wiki.CurrentSelectedDigiWikiContent;
            TopicViewModelBase topic = (TopicViewModelBase)content.DataContext;

            foreach (string speakCommand in CommandNames(topic.GetType()).Where(name => name.StartsWith("Speak")))
            {
                // Act
                Execute(topic, speakCommand);
                page.UpdateLayout();
                UiThread.ProcessQueue();
                page.UpdateLayout();

                // Assert
                TextBlock text = FindTexts(content).Single(block => BindingOperations.GetBinding(block, TextBlock.TextProperty)?.Path.Path == nameof(TopicViewModelBase.ShellmonText));
                text.Text.ShouldBe(topic.ShellmonText);
                FrameworkElement box = (FrameworkElement)VisualTreeHelper.GetParent(VisualTreeHelper.GetParent(text));
                text.TranslatePoint(new Point(0, text.ActualHeight), box).Y.ShouldBeLessThanOrEqualTo(box.ActualHeight, $"{speakCommand}: {topic.ShellmonText}");
            }
        } finally
        {
            wiki.Dispose();
            UserConfigurationManager.SetNarratorMode(originalMode);
        }
    }

    [Test]
    public void Links_ShouldAllBeSecureWebAddresses()
    {
        // Act & Assert
        foreach (FieldInfo field in typeof(Url).GetFields(BindingFlags.Public | BindingFlags.Static))
        {
            string url = (string)field.GetValue(null)!;
            string fullUrl = url.StartsWith("www.") ? $"https://{url}" : url;
            Uri.TryCreate(fullUrl, UriKind.Absolute, out Uri? uri).ShouldBeTrue(field.Name);
            uri.Scheme.ShouldBe(Uri.UriSchemeHttps, field.Name);
        }
    }

    private static IEnumerable<TextBlock> FindTexts(DependencyObject parent)
    {
        for (int i = 0; i < VisualTreeHelper.GetChildrenCount(parent); i++)
        {
            DependencyObject child = VisualTreeHelper.GetChild(parent, i);

            if (child is TextBlock text)
            {
                yield return text;
            }

            foreach (TextBlock descendant in FindTexts(child))
            {
                yield return descendant;
            }
        }
    }

    private static TopicViewModelBase CreateTopic(System.Type topicType)
    {
        Action<string, Action<string>> speak = (text, update) => update(text);

        return (TopicViewModelBase)Activator.CreateInstance(topicType, speak, speak, () => { })!;
    }

    private static IEnumerable<string> CommandNames(System.Type type) => type.GetProperties().Where(property => property.PropertyType == typeof(ICommand)).Select(property => property.Name);

    private static void Execute(object viewModel, string commandName) => ((ICommand)viewModel.GetType().GetProperty(commandName)!.GetValue(viewModel)!).Execute(null);
}