using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace LocadoraApi.Controllers;

[Authorize(Roles = "Administrador,Atendente")]
[ApiController, Route("clientes")]
public class ClientesController(Banco banco) : ControllerBase
{
    //lista com paginas//
    [HttpGet]
    public async Task<List<Cliente>> Listar(int pagina = 1) =>
        await banco.Clientes.OrderBy(c => c.Id)
            .Skip((Math.Clamp(pagina, 1, 10000) - 1) * 20).Take(20).ToListAsync();

    [HttpGet("{id}")]
    public async Task<ActionResult<Cliente>> Buscar(int id) =>
        await banco.Clientes.FindAsync(id) is { } c ? c : NotFound();

    //cadastro//
    [HttpPost]
    public async Task<ActionResult<Cliente>> Criar(ClienteEntrada dados)
    {
        var cliente = new Cliente();
        if (!await Salvar(cliente, dados)) return Conflict("Email já cadastrado");
        return CreatedAtAction(nameof(Buscar), new { id = cliente.Id }, cliente);
    }

    //edicao//
    [HttpPut("{id}")]
    public async Task<ActionResult<Cliente>> Editar(int id, ClienteEntrada dados)
    {
        var cliente = await banco.Clientes.FindAsync(id);
        if (cliente is null) return NotFound();
        if (!await Salvar(cliente, dados)) return Conflict("Email já cadastrado");
        return cliente;
    }

    private async Task<bool> Salvar(Cliente c, ClienteEntrada d)
    {
        var email = d.Email.Trim().ToLowerInvariant();
        if (await banco.Clientes.AnyAsync(x => x.Email == email && x.Id != c.Id)) return false;
        (c.Nome, c.Email, c.Telefone) = (d.Nome.Trim(), email, d.Telefone.Trim());
        if (c.Id == 0) banco.Add(c);
        await banco.SaveChangesAsync();
        return true;
    }
}
