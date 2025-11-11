using System;
using System.Collections.Generic;
using System.Linq;

namespace CardStorm.Models.GameEngine
{
    // This class holds the result of a move, so we can tell the hub what to do
    public class PlayResult
    {
        public bool Success { get; set; }
        public string Message { get; set; }
        public bool GameOver { get; set; } = false;
        public string Winner { get; set; } = "";
    }

    public class Logic
    {
        private Deck deck;
        private List<Player> players;
        private List<Card> discardPile;
        private int currentPlayerIndex;
        private CardColor currentColor;
        private bool gameEnded;

        // --- NEW: For messaging ---
        public List<string> GameLog { get; } = new List<string>();

        public Logic(List<Player> initialPlayers)
        {
            deck = new Deck();
            players = initialPlayers;
            discardPile = new List<Card>();
            currentPlayerIndex = 0;
            gameEnded = false;

            DealInitialCards();
            StartFirstCard();
        }

        // --- Public properties to get game state ---
        public List<Player> Players => players;
        public Card TopCard => discardPile.Last();
        public CardColor CurrentColorInPlay => currentColor;
        public bool IsGameOver => gameEnded;
        public Player CurrentPlayer => players[currentPlayerIndex];

        private void DealInitialCards()
        {
            foreach (var player in players)
                for (int i = 0; i < 7; i++)
                    player.Hand.Add(deck.DrawCard());
        }

        private void StartFirstCard()
        {
            while (true)
            {
                var firstCard = deck.DrawCard();
                if (firstCard.Color != CardColor.Black && firstCard.Caption >= CardCaption.Zero && firstCard.Caption <= CardCaption.Nine)
                {
                    discardPile.Add(firstCard);
                    currentColor = firstCard.Color;
                    GameLog.Add("Starting card: " + firstCard.ImageName);
                    break;
                }
                else discardPile.Insert(0, firstCard); // Put non-number card back in deck (simplified)
            }
        }

        private bool IsCardPlayable(Card card)
        {
            var topCard = discardPile.Last();
            if (card.Color == CardColor.Black) return true;
            if (card.Color == currentColor) return true;
            if (card.Caption == topCard.Caption) return true;
            return false;
        }

        private void AdvanceTurn()
        {
            currentPlayerIndex = (currentPlayerIndex + 1) % players.Count;
        }

        // --- CONVERTED PlayCard Logic ---
        public PlayResult PlayCard(string playerId, string cardImageName, CardColor chosenColor = CardColor.None)
        {
            var player = players.FirstOrDefault(p => p.ConnectionId == playerId);
            if (player == null || player != CurrentPlayer)
                return new PlayResult { Success = false, Message = "It's not your turn!" };

            var card = player.Hand.FirstOrDefault(c => c.ImageName == cardImageName);
            if (card == null)
                return new PlayResult { Success = false, Message = "You don't have that card." };

            if (!IsCardPlayable(card))
                return new PlayResult { Success = false, Message = "You can't play that card now." };

            // --- Move is Legal ---
            player.Hand.Remove(card);
            var prevTopCard = discardPile.Last();
            discardPile.Add(card);

            // Set current color
            currentColor = (card.Color == CardColor.Black) ? chosenColor : card.Color;

            // --- Apply Effects (Simplified from your logic) ---
            var opponent = players.FirstOrDefault(p => p.ConnectionId != playerId);
            if (opponent == null) return new PlayResult { Success = false, Message = "Opponent not found." };

            switch (card.Caption)
            {
                case CardCaption.Skip:
                case CardCaption.Reverse: // Acts as Skip in 2-player
                    opponent.HP -= 1;
                    GameLog.Add($"{player.Name} played {card.ImageName}. {opponent.Name} loses 1 HP and is skipped.");
                    AdvanceTurn(); // Skips opponent, so advance twice
                    break;

                case CardCaption.Take2:
                    opponent.HP -= 4; // 2 cards * 2hp
                    opponent.Hand.Add(deck.DrawCard());
                    opponent.Hand.Add(deck.DrawCard());
                    GameLog.Add($"{player.Name} played {card.ImageName}. {opponent.Name} draws 2, loses 4 HP, and is skipped.");
                    AdvanceTurn();
                    break;

                case CardCaption.Take4:
                    opponent.HP -= 8; // 4 cards * 2hp
                    opponent.Hand.Add(deck.DrawCard());
                    opponent.Hand.Add(deck.DrawCard());
                    opponent.Hand.Add(deck.DrawCard());
                    opponent.Hand.Add(deck.DrawCard());
                    GameLog.Add($"{player.Name} played {card.ImageName}. {opponent.Name} draws 4, loses 8 HP, and is skipped.");
                    AdvanceTurn();
                    break;

                case CardCaption.WishColor:
                    opponent.HP -= 5;
                    GameLog.Add($"{player.Name} played {card.ImageName} (Wild). {opponent.Name} loses 5 HP.");
                    break;

                default: // Number cards
                    if (prevTopCard.Caption >= CardCaption.Zero && prevTopCard.Caption <= CardCaption.Nine)
                    {
                        int prevValue = (int)prevTopCard.Caption;
                        int currValue = (int)card.Caption;
                        int diff = Math.Abs(prevValue - currValue);
                        if (currValue < prevValue) { player.HP -= diff; GameLog.Add($"{player.Name} loses {diff} HP."); }
                        else if (currValue > prevValue) { opponent.HP -= diff; GameLog.Add($"{opponent.Name} loses {diff} HP."); }
                    }
                    break;
            }

            // Check for HP Win
            if (opponent.HP <= 0)
            {
                gameEnded = true;
                return new PlayResult { Success = true, GameOver = true, Winner = player.Name, Message = $"{opponent.Name} has 0 HP! {player.Name} wins!" };
            }

            // Check for Hand Win
            if (player.Hand.Count == 0)
            {
                gameEnded = true;
                return new PlayResult { Success = true, GameOver = true, Winner = player.Name, Message = $"{player.Name} has no cards! {player.Name} wins!" };
            }

            AdvanceTurn();
            return new PlayResult { Success = true, Message = $"{player.Name} played {card.ImageName}." };
        }

        // --- CONVERTED DrawCard Logic ---
        public PlayResult DrawCard(string playerId)
        {
            var player = players.FirstOrDefault(p => p.ConnectionId == playerId);
            if (player == null || player != CurrentPlayer)
                return new PlayResult { Success = false, Message = "It's not your turn!" };

            var newCard = deck.DrawCard();
            player.Hand.Add(newCard);
            GameLog.Add($"{player.Name} drew a card.");

            AdvanceTurn();
            return new PlayResult { Success = true, Message = $"{player.Name} drew a card." };
        }
    }
}