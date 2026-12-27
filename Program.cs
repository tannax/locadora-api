using System.Text.Json.Serialization;
using System.Threading.RateLimiting;
using LocadoraApi;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

//banco de dados//
builder.Services.AddDbContext<Banco>(o => o.UseSqlite("Data Source=locadora.db"));

//controllers e swagger//
builder.Services.AddControllers()
    .AddJsonOptions(o => o.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

//limite de requisicoes por ip//
builder.Services.AddRateLimiter(o =>
{
    o.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    o.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(ctx =>
        RateLimitPartition.GetFixedWindowLimiter(
            ctx.Connection.RemoteIpAddress?.ToString() ?? "sem-ip",
            _ => new FixedWindowRateLimiterOptions { PermitLimit = 60, Window = TimeSpan.FromMinutes(1) }));
});

var app = builder.Build();

//cria o banco na primeira vez//
using (var escopo = app.Services.CreateScope())
{
    escopo.ServiceProvider.GetRequiredService<Banco>().Database.EnsureCreated();
}

app.UseSwagger();
app.UseSwaggerUI();
app.UseRateLimiter();
app.MapControllers();
app.Run();
