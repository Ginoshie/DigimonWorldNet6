using System.Reflection;
using System.Windows.Input;
using DigimonWorld.Frontend.Common.Constants;
using DigimonWorld.Frontend.WPF;
using DigimonWorld.Frontend.WPF.Windows.Main.UserControls.DigiWiki;
using DigimonWorld.Frontend.WPF.Windows.Main.UserControls.DigiWiki.UserControls;
using NUnit.Framework;
using Shouldly;

namespace Frontend.WPF.Tests.DigiWiki;

[TestFixture]
[Apartment(ApartmentState.STA)]
public sealed class DigiWikiViewModelTests
{
    private DigiWikiViewModel _sut = null!;

    private static IEnumerable<string> TopicCommands => CommandNames(typeof(DigiWikiViewModel)).Where(name => name.EndsWith("TopicCommand"));

    private static IEnumerable<Type> Topics => typeof(App).Assembly.GetTypes().Where(type => type.IsSubclassOf(typeof(TopicViewModelBase)));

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
    public void TopicSpeakCommands_ShouldEachShowADifferentText_WhenExecuted(Type topicType)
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
    public void Topic_ShouldOpenWithItsOwnText_WhenCreated(Type topicType)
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

    private static TopicViewModelBase CreateTopic(Type topicType)
    {
        Action<string, Action<string>> speak = (text, update) => update(text);

        return (TopicViewModelBase)Activator.CreateInstance(topicType, speak, speak, () => { })!;
    }

    private static IEnumerable<string> CommandNames(Type type) => type.GetProperties().Where(property => property.PropertyType == typeof(ICommand)).Select(property => property.Name);

    private static void Execute(object viewModel, string commandName) => ((ICommand)viewModel.GetType().GetProperty(commandName)!.GetValue(viewModel)!).Execute(null);
}