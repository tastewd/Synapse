using Synapse;
using Xunit;

public class StarterDeckTests
{
    [Fact]
    public void MathAnswersSolveTheDisplayedProblems()
    {
        var random = new Random(42);
        foreach (var topic in StarterDeck.MathTopics)
        for (int i = 0; i < 30; i++)
        {
            var set = StarterDeck.MathPractice(topic, random);
            Assert.Equal(10, set.Cards.Length);
            Assert.Equal(10, set.Cards.DistinctBy(c => c.Front).Count());
            foreach (var card in set.Cards)
            {
                Assert.Equal(set.Deck.Id, card.Deck);
                Assert.NotEmpty(card.Hint);
                Assert.NotEmpty(card.Explanation);
                int answer = int.Parse(card.Back);
                var fields = card.Front.Split(' ', StringSplitOptions.RemoveEmptyEntries);
                switch (fields)
                {
                    case [var a, "×", var b, "=", "?"]:
                        Assert.Equal(int.Parse(a) * int.Parse(b), answer);
                        break;
                    case [var dividend, "÷", var divisor, "=", "?"]:
                        Assert.Equal(int.Parse(dividend), answer * int.Parse(divisor));
                        break;
                    case ["What", "is", var part, "of", var quantity]:
                        var fraction = part.Replace("%", "/100").Split('/');
                        Assert.Equal(int.Parse(quantity.TrimEnd('?')) * int.Parse(fraction[0]), answer * int.Parse(fraction[1]));
                        break;
                    case ["Solve", "for", "x.", var coefficient, var sign, var offset, "=", var result]:
                        Assert.Equal(int.Parse(result), int.Parse(coefficient.TrimEnd('x')) * answer +
                            (sign == "+" ? 1 : -1) * int.Parse(offset));
                        Assert.True(Learning.Match(card, $"x = {answer}"));
                        Assert.False(Learning.Match(card, $"x={answer + 1}"));
                        break;
                    default: Assert.Fail(card.Front); break;
                }
            }
        }
    }

    [Theory]
    [InlineData("Filipino", "libro", "aklat", "book")]
    [InlineData("Spanish", "amigo", "amiga", "friend")]
    [InlineData("French", "école", "l'école", "school")]
    public void VocabularyReversesPromptsAndKeepsAlternativesOnTheRightSide(string language, string word, string alias, string english)
    {
        var forward = StarterDeck.Vocabulary(language, false);
        var reverse = StarterDeck.Vocabulary(language, true);
        Assert.Contains(language, StarterDeck.StudyLanguages);
        Assert.Equal(10, forward.Cards.Length);
        Assert.Equal(10, reverse.Cards.Length);
        foreach (var card in forward.Cards)
        {
            Assert.Equal(language, card.Language);
            Assert.NotEmpty(card.Explanation);
            Assert.Single(Learning.Choices(card, forward.Cards), option => Learning.Match(card, option));
        }
        var question = forward.Cards.Single(c => c.Back == word);
        Assert.Contains(english, question.Front);
        Assert.True(Learning.Match(question, alias));
        var inverted = reverse.Cards.Single(c => c.Back == english);
        Assert.Contains(word, inverted.Front);
        Assert.False(Learning.Match(inverted, alias));
    }

    [Fact]
    public void NameConflictLeavesLibraryAloneAndBackupPreservesNewDeck()
    {
        var set = StarterDeck.MathPractice("Solve for x", new Random(1));
        var lib = new Library { Current = "mine", Decks = [new(" solve FOR   x ", "", "", "mine")] };
        Assert.Throws<ArgumentException>(() => lib.SaveDeck(set.Deck, set.Cards));
        Assert.Equal("mine", lib.Current);
        Assert.Empty(lib.Cards);
        Assert.Single(lib.Decks);
        lib.SaveDeck(set.Deck with { Name = "Algebra" }, set.Cards);
        var copy = Library.Read(Store.Export(lib));
        Assert.Equal(set.Deck.Id, copy.Current);
        Assert.Equal(set.Cards, copy.Cards);
        var exam = new Exam { Items = copy.Cards, Answers = { [0] = "x=" + set.Cards[0].Back } };
        Assert.Equal(1, exam.Score);
        Assert.False(copy.RemoveExamples());
    }
}
