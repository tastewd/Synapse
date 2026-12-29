namespace Synapse;

public record StarterDeck(Deck Deck, Card[] Cards)
{
    const string Products = "Multiplication & division", Fractions = "Fractions & percentages", Equations = "Solve for x";
    public static readonly string[] MathTopics = [Products, Fractions, Equations];
    public static readonly string[] Languages = ["Filipino", "Spanish", "French"];
    public static IEnumerable<string> StudyLanguages => Languages.Prepend("English");
    static readonly (int Numerator, int Denominator)[] Parts = [(1, 2), (1, 4), (3, 4), (2, 5), (3, 5), (1, 5)];

    public static StarterDeck MathPractice(string topic, Random random)
    {
        var deck = new Deck(topic, "Math", "", Library.Id());
        // Use a different factor, base quantity or solution for each question.
        var numbers = Enumerable.Range(2, 11).ToArray();
        random.Shuffle(numbers);
        var cards = new Card[10];
        for (int i = 0; i < cards.Length; i++)
        {
            int x = numbers[i], a = random.Next(2, 13), product = a * x;
            Card Problem(string front, int answer, string hint, string steps) =>
                new(Library.Id(), deck.Id, front, answer.ToString(), steps, Form: "Math", Origin: "Starter",
                    Tags: topic, Hint: hint);
            bool first = i % 2 == 0;
            switch (topic)
            {
                case Products:
                    cards[i] = first
                        ? Problem($"{a} × {x} = ?", product, $"Split {x} into {x - 1} and 1.",
                            $"{a} × {x - 1} = {a * (x - 1)}. Add one more group of {a} to get {product}.")
                        : Problem($"{product} ÷ {a} = ?", x, $"What number times {a} gives {product}?",
                            $"{a} × {x} = {product}, so {product} ÷ {a} = {x}.");
                    break;
                case Fractions:
                    var (n, d) = Parts[random.Next(Parts.Length)];
                    int whole = x * d;
                    string part = first ? $"{n}/{d}" : $"{100 * n / d}%";
                    cards[i] = Problem($"What is {part} of {whole}?", n * x,
                        first ? "Divide by the denominator, then multiply by the numerator." : "Write the percentage as a fraction of 100 and simplify.",
                        (first ? "" : $"{part} = {n}/{d}. ") + $"One part is {whole} ÷ {d} = {x}. Then {n} × {x} = {n * x}.");
                    break;
                case Equations:
                    int b = random.Next(1, 16);
                    string operation = first ? "Subtract" : "Add";
                    cards[i] = Problem($"Solve for x.   {a}x {(first ? "+" : "−")} {b} = {product + (first ? b : -b)}", x,
                        $"{operation} {b} on both sides first.",
                        $"{operation} {b} on both sides to get {a}x = {product}. Divide by {a} to get x = {x}.")
                        with { Alternatives = $"x={x}|x = {x}|x= {x}|x ={x}" };
                    break;
                default: throw new ArgumentOutOfRangeException(nameof(topic));
            }
        }
        return new(deck, cards);
    }

    record Word(string English, string Translation, string Example, string Meaning, string Alternatives = "");

    static Word[] Words(string language) => language switch
    {
        "Filipino" =>
        [
            new("water", "tubig", "Malamig ang tubig.", "The water is cold."),
            new("book", "libro", "Nasaan ang libro ko?", "Where is my book?", "aklat"),
            new("house", "bahay", "Malaki ang bahay.", "The house is big."),
            new("school", "paaralan", "Malapit ang paaralan.", "The school is nearby.", "eskuwelahan|eskwelahan"),
            new("bread", "tinapay", "Bumili ako ng tinapay.", "I bought bread."),
            new("friend", "kaibigan", "Kaibigan ko si Ana.", "Ana is my friend."),
            new("sun", "araw", "Sumisikat ang araw.", "The sun is rising."),
            new("dog", "aso", "Natutulog ang aso.", "The dog is sleeping."),
            new("cat", "pusa", "Puti ang pusa.", "The cat is white."),
            new("flower", "bulaklak", "Mabango ang bulaklak.", "The flower smells good.")
        ],
        "Spanish" =>
        [
            new("water", "agua", "El agua está fría.", "The water is cold.", "el agua"),
            new("book", "libro", "¿Dónde está mi libro?", "Where is my book?", "el libro"),
            new("house", "casa", "La casa es grande.", "The house is big.", "la casa"),
            new("school", "escuela", "La escuela está cerca.", "The school is nearby.", "la escuela|colegio|el colegio"),
            new("bread", "pan", "Compré pan.", "I bought bread.", "el pan"),
            new("friend", "amigo", "José es mi amigo.", "José is my friend.", "amiga|el amigo|la amiga"),
            new("sun", "sol", "Sale el sol.", "The sun is rising.", "el sol"),
            new("dog", "perro", "El perro duerme.", "The dog is sleeping.", "el perro|perra|la perra"),
            new("cat", "gato", "El gato es blanco.", "The cat is white.", "el gato|gata|la gata"),
            new("flower", "flor", "La flor huele bien.", "The flower smells good.", "la flor")
        ],
        "French" =>
        [
            new("water", "eau", "L’eau est froide.", "The water is cold.", "l'eau|l’eau"),
            new("book", "livre", "Où est mon livre ?", "Where is my book?", "le livre"),
            new("house", "maison", "La maison est grande.", "The house is big.", "la maison"),
            new("school", "école", "L’école est proche.", "The school is nearby.", "l'école|l’école"),
            new("bread", "pain", "J’ai acheté du pain.", "I bought bread.", "le pain"),
            new("friend", "ami", "Paul est mon ami.", "Paul is my friend.", "amie|l'ami|l’ami|l'amie|l’amie"),
            new("sun", "soleil", "Le soleil se lève.", "The sun is rising.", "le soleil"),
            new("dog", "chien", "Le chien dort.", "The dog is sleeping.", "le chien|chienne|la chienne"),
            new("cat", "chat", "Le chat est blanc.", "The cat is white.", "le chat|chatte|la chatte"),
            new("flower", "fleur", "La fleur sent bon.", "The flower smells good.", "la fleur")
        ],
        _ => throw new ArgumentOutOfRangeException(nameof(language))
    };

    public static StarterDeck Vocabulary(string language, bool reverse)
    {
        string direction = reverse ? $"{language} → English" : $"English → {language}";
        var deck = new Deck(direction, "Languages", "Everyday words", Library.Id());
        var cards = Words(language).Select(word => new Card(Library.Id(), deck.Id,
            reverse ? $"What does “{word.Translation}” mean in English here?\n{word.Example}" : $"Translate “{word.English}” into {language}.",
            reverse ? word.English : word.Translation, $"{word.Example}  —  {word.Meaning}",
            Form: "Vocabulary", Language: language, Origin: "Starter",
            Alternatives: reverse ? "" : word.Alternatives, Tags: $"{language} everyday words")).ToArray();
        return new(deck, cards);
    }
}
