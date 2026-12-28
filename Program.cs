using System.Text.Json.Serialization;
using System.Threading.RateLimiting;
using LocadoraApi;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

//banco de dados//
builder.Services.AddDbContext<Banco>(o =>
{
    //sem BANCO usa o sqlite local, com BANCO usa o postgres//
    var conexao = builder.Configuration["BANCO"] ?? "Data Source=locadora.db";
    if (conexao.StartsWith("Data Source")) o.UseSqlite(conexao);
    else o.UseNpgsql(conexao);
});

//libera o painel em react//
builder.Services.AddCors(o => o.AddDefaultPolicy(p => p
    .WithOrigins(builder.Configuration["ORIGEM"] ?? "http://localhost:5173")
    .AllowAnyHeader().AllowAnyMethod()));

//controllers e swagger//
builder.Services.AddControllers()
    .AddJsonOptions(o => o.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(o =>
{
    o.AddSecurityDefinition("bearer", new OpenApiSecurityScheme
    {
        Type = SecuritySchemeType.Http, Scheme = "bearer", BearerFormat = "JWT"
    });
    o.AddSecurityRequirement(doc => new OpenApiSecurityRequirement
    {
        [new OpenApiSecuritySchemeReference("bearer", doc)] = []
    });
});

//chave do token, nunca vai para o github//
var texto = builder.Configuration["JWT_CHAVE"];
if (string.IsNullOrEmpty(texto) && !builder.Environment.IsDevelopment())
    throw new InvalidOperationException("Defina JWT_CHAVE");
var chave = new SymmetricSecurityKey(string.IsNullOrEmpty(texto)
    ? System.Security.Cryptography.RandomNumberGenerator.GetBytes(32)
    : System.Text.Encoding.UTF8.GetBytes(texto));
builder.Services.AddSingleton(chave);

//login e permissoes, tudo fechado por padrao//
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(o => o.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuer = false, ValidateAudience = false, IssuerSigningKey = chave
    });
builder.Services.AddAuthorization(o =>
    o.FallbackPolicy = new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build());

//limite de requisicoes por ip//
builder.Services.AddRateLimiter(o =>
{
    o.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    //login tem limite menor contra chute de senha//
    o.AddPolicy("login", ctx => RateLimitPartition.GetFixedWindowLimiter(
        Ip(ctx),
        _ => new FixedWindowRateLimiterOptions { PermitLimit = 5, Window = TimeSpan.FromMinutes(1) }));
    o.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(ctx =>
        RateLimitPartition.GetFixedWindowLimiter(
            Ip(ctx),
            _ => new FixedWindowRateLimiterOptions { PermitLimit = 60, Window = TimeSpan.FromMinutes(1) }));
});

var app = builder.Build();

//cria o banco na primeira vez//
using (var escopo = app.Services.CreateScope())
{
    var banco = escopo.ServiceProvider.GetRequiredService<Banco>();
    banco.Database.EnsureCreated();

    //cria um usuario de cada perfil//
    if (!banco.Usuarios.Any())
    {
        var senha = builder.Configuration["SENHA_INICIAL"];
        if (senha is null || senha.Length < 8)
            throw new InvalidOperationException("Defina SENHA_INICIAL com 8 caracteres ou mais");
        foreach (var perfil in new[] { "Administrador", "Atendente", "Tecnico" })
        {
            var u = new Usuario { Login = perfil.ToLowerInvariant(), Perfil = perfil };
            u.SenhaHash = new PasswordHasher<Usuario>().HashPassword(u, senha);
            banco.Add(u);
        }
        banco.SaveChanges();
    }
}

app.UseCors();

//duas gravacoes ao mesmo tempo viram 409 em vez de 500//
app.Use(async (ctx, proximo) =>
{
    try { await proximo(ctx); }
    catch (Exception erro) when (Conflito(erro))
    {
        ctx.Response.StatusCode = StatusCodes.Status409Conflict;
        await ctx.Response.WriteAsJsonAsync("Outra pessoa alterou os dados, tente de novo");
    }
});

app.UseSwagger();
app.UseSwaggerUI();
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();
app.Run();

//no render o ip do visitante vem no cabecalho da cloudflare//
static string Ip(HttpContext ctx) =>
    ctx.Request.Headers["CF-Connecting-IP"].FirstOrDefault()
    ?? ctx.Connection.RemoteIpAddress?.ToString() ?? "sem-ip";

//40001 e transacao concorrente, 23505 e valor repetido//
static bool Conflito(Exception? e)
{
    for (; e != null; e = e.InnerException)
        if (e is Npgsql.PostgresException { SqlState: "40001" or "23505" }) return true;
    return false;
}
