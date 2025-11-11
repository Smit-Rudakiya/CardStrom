// === 1. Get Room ID from URL ===
const urlParams = new URLSearchParams(window.location.search);
const roomId = urlParams.get('roomId');

if (!roomId) {
    alert("No Room ID found! You will be redirected to the lobby.");
    window.location.href = "lobby.html";
}

// === 2. Establish SignalR Connection (with Room ID) ===
const connection = new signalR.HubConnectionBuilder()
    .withUrl(`/gameHub?roomId=${roomId}`) // Send roomId in the query
    .configureLogging(signalR.LogLevel.Information)
    .build();

// === 3. Get HTML Elements ===
const playerHandArea = document.getElementById("player-hand");
const opponentHandArea = document.getElementById("opponent-hand");
const discardPile = document.getElementById("discard-pile");
const drawPile = document.getElementById("draw-pile");
const playerHpDisplay = document.getElementById("player-hp");
const opponentHpDisplay = document.getElementById("opponent-hp");
const turnStatus = document.getElementById("turn-status");


// === 4. C# Hub "Listeners" (What the server tells us) ===

// Server sends us our hand (which is now an array of Card objects)
connection.on("ReceiveHand", (hand) => {
    console.log("Received hand:", hand);

    // HP Bug Fix: Only remove cards, not HP display
    playerHandArea.querySelectorAll('.card').forEach(card => card.remove());

    hand.forEach(card => {
        // Your new Card class sends the correct "imageName"
        const cardName = card.imageName;

        const cardImg = document.createElement("img");
        cardImg.src = `../Images/Cards/${cardName}.jpg`;
        cardImg.className = "card";
        cardImg.dataset.cardName = cardName; // Store the card name on the element
        playerHandArea.appendChild(cardImg);
    });
});

connection.on("ReceiveOpponentHand", (cardCount) => {
    console.log("Opponent has cards:", cardCount);
    opponentHandArea.querySelectorAll('.card').forEach(card => card.remove());

    for (let i = 0; i < cardCount; i++) {
        const cardImg = document.createElement("img");
        cardImg.src = "../Images/Cards/cardBack2.jpg";
        cardImg.className = "card";
        opponentHandArea.appendChild(cardImg);
    }
});

connection.on("ReceiveDiscardTopCard", (cardName) => {
    console.log("Discard pile:", cardName);
    discardPile.style.backgroundImage = `url(../Images/Cards/${cardName}.jpg)`;
});

connection.on("PlayError", (message) => {
    alert(message); // Show an error if the move was illegal
});

connection.on("UpdateHP", (hpValues) => {
    console.log("HP Updated:", hpValues);
    const myId = connection.connectionId;

    for (const playerId in hpValues) {
        if (playerId === myId) {
            playerHpDisplay.textContent = hpValues[playerId];
        } else {
            opponentHpDisplay.textContent = hpValues[playerId];
        }
    }
});

connection.on("UpdateTurn", (currentPlayerId) => {
    const myId = connection.connectionId;
    if (currentPlayerId === myId) {
        turnStatus.textContent = "It's YOUR turn!";
        turnStatus.style.color = "#00FF00"; // Green
    } else {
        turnStatus.textContent = "Waiting for Opponent...";
        turnStatus.style.color = "#FF0000"; // Red
    }
});

connection.on("UpdateStatus", (message) => {
    turnStatus.textContent = message;
    turnStatus.style.color = "#FFFF00"; // Yellow for status
});


// === 5. CLICK LISTENERS FOR GAMEPLAY ===

playerHandArea.addEventListener("click", (e) => {
    if (e.target.classList.contains("card")) {
        const cardName = e.target.dataset.cardName;
        console.log("Trying to play:", cardName);

        let chosenColor = null;

        if (cardName === "wild" || cardName === "plus4") {
            chosenColor = prompt("Choose a color: red, green, blue, or yellow");
            if (!chosenColor || (chosenColor !== "red" && chosenColor !== "green" && chosenColor !== "blue" && chosenColor !== "yellow")) {
                alert("You must choose a valid color.");
                return; // Stop
            }
        }

        // --- THIS IS THE FIXED INVOKE ---
        // It just sends the message. The C# code I pasted by mistake is GONE.
        connection.invoke("PlayCard", cardName, chosenColor)
            .catch(err => console.error(err.toString()));
    }
});

drawPile.addEventListener("click", () => {
    console.log("Trying to draw a card...");
    connection.invoke("DrawCard")
        .catch(err => console.error(err.toString()));
});


// === 6. Start the Connection ===
async function start() {
    try {
        await connection.start();
        console.log("SignalR Connected to Game Room.");
    } catch (err) {
        console.log(err);
        setTimeout(start, 5000);
    }
};

start();