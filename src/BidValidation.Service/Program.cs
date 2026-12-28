using BidValidation.Service.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddGrpc();
builder.Services.AddSingleton(TimeProvider.System);

var app = builder.Build();

app.MapGrpcService<BidValidatorService>();
app.MapGet("/", () => "BidValidation.Service: chỉ nhận gọi qua gRPC client.");

app.Run();