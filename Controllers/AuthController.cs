using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;

namespace LocadoraApi.Controllers;

[ApiController, Route("login")]
public class AuthController(Banco banco, SymmetricSecurityKey chave) : ControllerBase
{
    //entrada no sistema//
    [HttpPost, AllowAnonymous, EnableRateLimiting("login")]
    public async Task<IActionResult> Entrar(LoginEntrada d)
    {
        var u = await banco.Usuarios.FirstOrDefaultAsync(x => x.Login == d.Login.Trim().ToLower());
        if (u is null || new PasswordHasher<Usuario>().VerifyHashedPassword(u, u.SenhaHash, d.Senha)
                == PasswordVerificationResult.Failed)
            return Unauthorized("Login ou senha inválidos");

        var token = new JwtSecurityToken(
            claims: [new Claim(ClaimTypes.Name, u.Login), new Claim(ClaimTypes.Role, u.Perfil)],
            expires: DateTime.UtcNow.AddHours(2),
            signingCredentials: new SigningCredentials(chave, SecurityAlgorithms.HmacSha256));

        return Ok(new { token = new JwtSecurityTokenHandler().WriteToken(token), perfil = u.Perfil });
    }
}
