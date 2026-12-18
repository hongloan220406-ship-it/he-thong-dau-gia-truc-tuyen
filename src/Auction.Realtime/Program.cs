using Auction.Contracts.Messaging;
using Auction.Realtime.Hubs;
using Auction.Realtime.Messaging;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddSignalR();

builder.Services.Configure<RabbitMqOptions>(
    builder.Configuration.GetSection(RabbitMqOptions.SectionName));

builder.Services.AddHostedService<AuctionEventConsumer>();

var app = builder.Build();

// Phục vụ trang thử trong thư mục wwwroot
app.UseDefaultFiles();
app.UseStaticFiles();

app.MapHub<AuctionHub>("/hubs/auction");
app.MapGet("/health", () => Results.Ok(new { trangThai = "ok" }));

app.Run();