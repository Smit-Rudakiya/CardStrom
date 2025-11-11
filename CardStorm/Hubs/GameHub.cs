using CardStorm.Data; // Re-added for the lobby
using CardStorm.Models; // Re-added for the lobby
using CardStorm.Models.GameEngine; // Using your new game engine
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore; // Re-added for the lobby
using Microsoft.Extensions.DependencyInjection;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace CardStorm.Hubs
{
    public class GameHub : Hub
    {
        private readonly IServiceProvider _serviceProvider;

        // --- NEW GAME MANAGEMENT ---
        private static readonly Dictionary<int, Logic> _activeGames = new Dictionary<int, Logic>();
        private static readonly Dictionary<int, List<Player>> _waitingRooms = new Dictionary<int, List<Player>>();

        public GameHub(IServiceProvider serviceProvider)
        {
            _serviceProvider = serviceProvider;
        }

        // --- THIS OnConnectedAsync NOW HANDLES BOTH LOBBY AND GAME ---
        public override async Task OnConnectedAsync()
        {
            var httpContext = Context.GetHttpContext();
            var roomIdStr = httpContext.Request.Query["roomId"];

            if (string.IsNullOrEmpty(roomIdStr))
            {
                // No roomId, this is a LOBBY connection
                await OnLobbyConnected();
            }
            else
            {
                // A roomId is in the URL, this is a GAME connection
                int roomId = int.Parse(roomIdStr);
                // TODO: Get player name from login
                string playerName = "Player_" + new Random().Next(10, 99);
                await OnGameConnected(roomId, playerName);
            }
        }

        // --- ALL YOUR LOBBY FUNCTIONS ARE BACK ---
        private async Task OnLobbyConnected()
        {
            using (var scope = _serviceProvider.CreateScope())
            {
                var _context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
                var oldRooms = _context.GameSessions.Where(r => r.CreatedAt < System.DateTime.UtcNow.AddHours(-1));
                if (await oldRooms.AnyAsync())
                {
                    _context.GameSessions.RemoveRange(oldRooms);
                    await _context.SaveChangesAsync();
                }
                await SendLobbyListToAll();
            }
        }

        public async Task SendLobbyListToAll()
        {
            using (var scope = _serviceProvider.CreateScope())
            {
                var _context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
                var rooms = await _context.GameSessions
                                    .Where(r => r.Status == "Open")
                                    .Select(r => new { r.Id, r.RoomName, r.HostUser, r.Type })
                                    .ToListAsync();
                await Clients.All.SendAsync("ReceiveLobbyList", rooms);
            }
        }

        public async Task CreateRoom(string roomName, string roomType, string password)
        {
            using (var scope = _serviceProvider.CreateScope())
            {
                var _context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
                string hostUser = "Host";
                string plainPassword = (roomType == "Private") ? password : null;
                var newRoom = new GameSession
                {
                    RoomName = roomName,
                    HostUser = hostUser,
                    Type = roomType,
                    Password = plainPassword,
                    Status = "Open",
                    CreatedAt = DateTime.UtcNow
                };
                _context.GameSessions.Add(newRoom);
                await _context.SaveChangesAsync();
                await SendLobbyListToAll();
                await Clients.Caller.SendAsync("GoToRoom", newRoom.Id);
            }
        }

        public async Task JoinRoom(int roomId, string password)
        {
            using (var scope = _serviceProvider.CreateScope())
            {
                var _context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
                var room = await _context.GameSessions.FindAsync(roomId);
                if (room == null) { await Clients.Caller.SendAsync("JoinError", "This room no longer exists."); return; }
                if (room.Type == "Private" && room.Password != password) { await Clients.Caller.SendAsync("JoinError", "Incorrect password."); return; }

                // Don't create the game here, just send the user to the game.html page.
                // OnGameConnected will handle the rest.
                await Clients.Caller.SendAsync("GoToRoom", room.Id);
            }
        }

        // === THIS IS THE NEW, REAL 2-PLAYER GAME LOGIC ===
        private async Task OnGameConnected(int roomId, string playerName)
        {
            await Groups.AddToGroupAsync(Context.ConnectionId, $"Room-{roomId}");
            var player = new Player(Context.ConnectionId, playerName);

            // Is this the first player (Host)?
            if (!_waitingRooms.ContainsKey(roomId))
            {
                _waitingRooms.Add(roomId, new List<Player> { player });
                await Clients.Caller.SendAsync("UpdateStatus", "Waiting for opponent...");
            }
            else
            {
                // This is the second player (P2)
                var playerList = _waitingRooms[roomId];
                if (playerList.Count >= 2)
                {
                    await Clients.Caller.SendAsync("PlayError", "This room is full.");
                    return;
                }

                playerList.Add(player);

                // We have 2 players! Create the game.
                var game = new Logic(playerList);
                _activeGames.Add(roomId, game);
                _waitingRooms.Remove(roomId); // Game is no longer waiting

                // --- Send the initial game state to everyone ---
                await Clients.Group($"Room-{roomId}").SendAsync("ReceiveDiscardTopCard", game.TopCard.ImageName);

                // Send personalized state to each player
                foreach (var p in game.Players)
                {
                    var opponent = game.Players.First(op => op.ConnectionId != p.ConnectionId);

                    await Clients.Client(p.ConnectionId).SendAsync("ReceiveHand", p.Hand);
                    await Clients.Client(p.ConnectionId).SendAsync("ReceiveOpponentHand", opponent.Hand.Count);
                    await Clients.Client(p.ConnectionId).SendAsync("UpdateHP", new Dictionary<string, int> {
                        { p.ConnectionId, p.HP },
                        { opponent.ConnectionId, opponent.HP }
                    });
                }

                await Clients.Group($"Room-{roomId}").SendAsync("UpdateTurn", game.CurrentPlayer.ConnectionId);
                await Clients.Group($"Room-{roomId}").SendAsync("UpdateStatus", $"{game.CurrentPlayer.Name}'s turn!");
            }
        }

        public async Task PlayCard(string cardName, string chosenColorStr)
        {
            string playerId = Context.ConnectionId;
            int roomId = _activeGames.FirstOrDefault(g => g.Value.Players.Any(p => p.ConnectionId == playerId)).Key;
            if (roomId == 0) { await Clients.Caller.SendAsync("PlayError", "Game not found."); return; }

            var game = _activeGames[roomId];

            CardColor chosenColor = CardColor.None;
            if (cardName == "wild" || cardName == "plus4")
            {
                if (!Enum.TryParse(chosenColorStr, true, out chosenColor) || chosenColor == CardColor.None || chosenColor == CardColor.Black)
                {
                    await Clients.Caller.SendAsync("PlayError", "You must choose a valid color."); return;
                }
            }

            PlayResult result = game.PlayCard(playerId, cardName, chosenColor);

            if (!result.Success)
            {
                await Clients.Caller.SendAsync("PlayError", result.Message);
                return;
            }

            await UpdateAllClients(roomId, game);
        }

        public async Task DrawCard()
        {
            string playerId = Context.ConnectionId;
            int roomId = _activeGames.FirstOrDefault(g => g.Value.Players.Any(p => p.ConnectionId == playerId)).Key;
            if (roomId == 0) { await Clients.Caller.SendAsync("PlayError", "Game not found."); return; }

            var game = _activeGames[roomId];
            PlayResult result = game.DrawCard(playerId);

            if (!result.Success)
            {
                await Clients.Caller.SendAsync("PlayError", result.Message);
                return;
            }

            await UpdateAllClients(roomId, game);
        }

        private async Task UpdateAllClients(int roomId, Logic game)
        {
            if (game.IsGameOver)
            {
                var winner = game.Players.First(p => p.HP > 0 || p.Hand.Count == 0);
                await Clients.Group($"Room-{roomId}").SendAsync("UpdateStatus", $"GAME OVER! {winner.Name} wins!");
                return;
            }

            await Clients.Group($"Room-{roomId}").SendAsync("ReceiveDiscardTopCard", game.TopCard.ImageName);
            await Clients.Group($"Room-{roomId}").SendAsync("UpdateTurn", game.CurrentPlayer.ConnectionId);
            await Clients.Group($"Room-{roomId}").SendAsync("UpdateStatus", $"{game.CurrentPlayer.Name}'s turn!");

            foreach (var p in game.Players)
            {
                var opponent = game.Players.First(op => op.ConnectionId != p.ConnectionId);

                await Clients.Client(p.ConnectionId).SendAsync("ReceiveHand", p.Hand);
                await Clients.Client(p.ConnectionId).SendAsync("ReceiveOpponentHand", opponent.Hand.Count);
                await Clients.Client(p.ConnectionId).SendAsync("UpdateHP", new Dictionary<string, int> {
                    { p.ConnectionId, p.HP },
                    { opponent.ConnectionId, opponent.HP }
                });
            }
        }
    }
}