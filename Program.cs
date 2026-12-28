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
builder.Services.AddDbContext<Banco>(o => o.UseSqlite(builder.Configuration["BANCO"] ?? "Data Source=locadora.db"));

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
        ctx.Connection.RemoteIpAddress?.ToString() ?? "sem-ip",
        _ => new FixedWindowRateLimiterOptions { PermitLimit = 5, Window = TimeSpan.FromMinutes(1) }));
    o.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(ctx =>
        RateLimitPartition.GetFixedWindowLimiter(
            ctx.Connection.RemoteIpAddress?.ToString() ?? "sem-ip",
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

app.UseSwagger();
app.UseSwaggerUI();
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();
app.Run();
