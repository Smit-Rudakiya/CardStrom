using Microsoft.EntityFrameworkCore;
using CardStorm.Hubs;
using CardStorm.Data;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.

builder.Services.AddControllers();

var connectionString = "server=localhost;database=cardstorm_db;user=root;password=";

builder.Services.AddDbContext<ApplicationDbContext>(options =>
    // Tell it to use MySql, using the Pomelo driver
    options.UseMySql(connectionString, ServerVersion.AutoDetect(connectionString))
);

builder.Services.AddSignalR(); //SignalR plugs in

// Learn more about configuring Swagger/OpenAPI at https://aka.ms/aspnetcore/swashbuckle
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();

app.UseAuthorization();

app.MapControllers();

// This tells the app to serve files from wwwroot (like index.html)
app.UseDefaultFiles();
app.UseStaticFiles();

// This creates the "address" for your nerve center.
// Your javascript will connect to "yourwebsite.com/gameHub"
app.MapHub<GameHub>("/gameHub");

app.Run();
