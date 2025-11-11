namespace CardStorm.Models.GameEngine
{
    // Your exact CardColor and CardCaption
    public enum CardColor { None, Red, Green, Blue, Yellow, Black }
    public enum CardCaption { None, Zero, One, Two, Three, Four, Five, Six, Seven, Eight, Nine, Take2, Reverse, Skip, WishColor, Take4 }

    public class Card
    {
        public CardColor Color { get; }
        public CardCaption Caption { get; }

        // We need a simple way to get the card's filename
        public string ImageName { get; }

        public Card(CardColor color, CardCaption caption)
        {
            Color = color;
            Caption = caption;
            ImageName = GetImageName(); // Set the image name on creation
        }

        // This helper converts our enums into your filenames (e.g., "red-+2.jpg")
        private string GetImageName()
        {
            string color = Color.ToString().ToLower();
            string caption = Caption.ToString().ToLower();

            switch (Caption)
            {
                case CardCaption.Take2: return $"{color}-+2";
                case CardCaption.Take4: return "plus4";
                case CardCaption.WishColor: return "wild";
                case CardCaption.Zero: return $"{color}-0";
                case CardCaption.One: return $"{color}-1";
                case CardCaption.Two: return $"{color}-2";
                case CardCaption.Three: return $"{color}-3";
                case CardCaption.Four: return $"{color}-4";
                case CardCaption.Five: return $"{color}-5";
                case CardCaption.Six: return $"{color}-6";
                case CardCaption.Seven: return $"{color}-7";
                case CardCaption.Eight: return $"{color}-8";
                case CardCaption.Nine: return $"{color}-9";
                default: return $"{color}-{caption}"; // for skip, reverse
            }
        }
        public override string ToString() => ImageName;
    }
}