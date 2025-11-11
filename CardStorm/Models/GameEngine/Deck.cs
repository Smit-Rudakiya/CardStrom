using System;
using System.Collections.Generic;
using System.Linq;

namespace CardStorm.Models.GameEngine
{
    public class Deck
    {
        private Stack<Card> cards;
        private static Random rng = new Random();

        public Deck()
        {
            var cardList = new List<Card>();
            foreach (var color in new[] { CardColor.Red, CardColor.Green, CardColor.Blue, CardColor.Yellow })
            {
                cardList.Add(new Card(color, CardCaption.Zero));
                for (int i = 0; i < 2; i++)
                {
                    for (CardCaption numCaption = CardCaption.One; numCaption <= CardCaption.Nine; numCaption++)
                        cardList.Add(new Card(color, numCaption));
                    cardList.Add(new Card(color, CardCaption.Take2));
                    cardList.Add(new Card(color, CardCaption.Reverse));
                    cardList.Add(new Card(color, CardCaption.Skip));
                }
            }
            for (int i = 0; i < 4; i++)
            {
                cardList.Add(new Card(CardColor.Black, CardCaption.WishColor));
                cardList.Add(new Card(CardColor.Black, CardCaption.Take4));
            }
            cards = new Stack<Card>(cardList.OrderBy(c => rng.Next()));
        }

        public Card DrawCard()
        {
            if (cards.Count == 0)
            {
                // TODO: Reshuffle discard pile. For now, just throw error.
                throw new InvalidOperationException("Deck is empty");
            }
            return cards.Pop();
        }

        public int Count => cards.Count;
    }
}