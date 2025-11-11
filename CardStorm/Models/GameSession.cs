using System;
using System.ComponentModel.DataAnnotations;

namespace CardStorm.Models
{
    public class GameSession
    {
        public int Id { get; set; }
        public string RoomName { get; set; }
        public string HostUser { get; set; }
        public string Type { get; set; } 
        public string Status { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public string Password { get; set; }
        
    }
}
