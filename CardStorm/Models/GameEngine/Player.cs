using System.Collections.Generic;

namespace CardStorm.Models.GameEngine
{
    public class Player
    {
        public string ConnectionId { get; }
        public string Name { get; }
        public List<Card> Hand { get; }
        public int HP { get; set; }

        public Player(string connectionId, string name)
        {
            ConnectionId = connectionId;
            Name = name ?? "Player";
            Hand = new List<Card>();
            HP = 30; // Your initial HP
        }
    }
}