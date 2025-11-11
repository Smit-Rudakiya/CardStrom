// === 1. Establish SignalR Connection ===
const connection = new signalR.HubConnectionBuilder()
    .withUrl("/gameHub")
    .configureLogging(signalR.LogLevel.Information)
    .build();

// === 2. Get HTML Elements ===
const roomListBody = document.getElementById("room-list-body");
const createRoomBtn = document.getElementById("create-room-btn");
const roomNameInput = document.getElementById("room-name");
const roomPasswordInput = document.getElementById("room-password");
const passwordGroup = document.getElementById("password-group");

// --- Password Popup Elements ---
const passwordPopup = document.getElementById("password-popup");
const popupRoomId = document.getElementById("popup-room-id");
const popupPasswordInput = document.getElementById("popup-password");
const popupJoinBtn = document.getElementById("popup-join-btn");
const popupCancelBtn = document.getElementById("popup-cancel-btn");


// === 3. C# Hub "Listeners" (What the server tells us) ===

connection.on("ReceiveLobbyList", (rooms) => {
    console.log("Received room list:", rooms);
    roomListBody.innerHTML = "";

    if (rooms.length === 0) {
        roomListBody.innerHTML = '<tr><td colspan="5">No rooms available. Create one!</td></tr>';
        return;
    }

    rooms.forEach(room => {
        const row = document.createElement("tr");
        // Added data-type attribute to the join button
        row.innerHTML = `
            <td>${room.roomName}</td>
            <td>${room.hostUser}</td>
            <td>${room.type}</td>
            <td>Open</td>
            <td><button class="btn join-btn" data-roomid="${room.id}" data-type="${room.type}">Join</button></td>
        `;
        roomListBody.appendChild(row);
    });
});

connection.on("GoToRoom", (roomId) => {
    window.location.href = `game.html?roomId=${roomId}`;
});

// This is new! Listen for an error from the server
connection.on("JoinError", (message) => {
    alert("Error joining room: " + message);
});


// === 4. JavaScript "Invokers" (What we tell the server) ===

createRoomBtn.addEventListener("click", () => {
    const roomName = roomNameInput.value;
    const roomType = document.querySelector('input[name="room-type"]:checked').value;
    const password = roomPasswordInput.value;

    if (!roomName) {
        alert("Please enter a room name.");
        return;
    }
    if (roomType === "Private" && !password) {
        alert("Please enter a password for your private room.");
        return;
    }

    connection.invoke("CreateRoom", roomName, roomType, password)
        .catch(err => console.error(err.toString()));
});

// This is new! Handle clicking the "Join" button in the list
roomListBody.addEventListener("click", (e) => {
    // Check if the clicked element is a join button
    if (e.target.classList.contains("join-btn")) {
        const roomId = e.target.dataset.roomid;
        const roomType = e.target.dataset.type;

        if (roomType === "Public") {
            // Join public room directly
            connection.invoke("JoinRoom", parseInt(roomId), null) // null for password
                .catch(err => console.error(err.toString()));
        } else {
            // Show password popup for private room
            popupRoomId.value = roomId; // Store the room ID
            passwordPopup.style.display = "flex";
        }
    }
});

// === 5. Popup UI Helpers ===

// Handle "Join" button on the popup
popupJoinBtn.addEventListener("click", () => {
    const roomId = parseInt(popupRoomId.value);
    const password = popupPasswordInput.value;

    if (!password) {
        alert("Please enter a password.");
        return;
    }

    // Call the C# Hub with the room ID and password
    connection.invoke("JoinRoom", roomId, password)
        .catch(err => console.error(err.toString()));
});

// Handle "Cancel" button on the popup
popupCancelBtn.addEventListener("click", () => {
    passwordPopup.style.display = "none";
    popupPasswordInput.value = ""; // Clear password
});

// Show/Hide password field for creating a room
document.querySelectorAll('input[name="room-type"]').forEach(radio => {
    radio.addEventListener("change", (e) => {
        if (e.target.value === "Private") {
            passwordGroup.style.display = "block";
        } else {
            passwordGroup.style.display = "none";
        }
    });
});

// === 6. Start the Connection ===
async function start() {
    try {
        await connection.start();
        console.log("SignalR Connected to Lobby.");
    } catch (err) {
        console.log(err);
        setTimeout(start, 5000); // Retry connection
    }
};

start();