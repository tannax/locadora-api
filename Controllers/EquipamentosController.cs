using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace LocadoraApi.Controllers;

[ApiController, Route("equipamentos")]
public class EquipamentosController(Banco banco) : ControllerBase
{
    //lista com paginas//
    [HttpGet]
    public async Task<List<Equipamento>> Listar(int pagina = 1) =>
        await banco.Equipamentos.OrderBy(e => e.Id)
            .Skip((Math.Clamp(pagina, 1, 10000) - 1) * 20).Take(20).ToListAsync();

    [HttpGet("{id}")]
    public async Task<ActionResult<Equipamento>> Buscar(int id) =>
        await banco.Equipamentos.FindAsync(id) is { } e ? e : NotFound();

    //cadastro//
    [HttpPost, Authorize(Roles = "Administrador")]
    public async Task<ActionResult<Equipamento>> Criar(EquipamentoEntrada dados)
    {
        var item = new Equipamento();
        if (!await Salvar(item, dados)) return Conflict("Número de série já cadastrado");
        return CreatedAtAction(nameof(Buscar), new { id = item.Id }, item);
    }

    //edicao, o status so muda pelo aluguel ou pela os//
    [HttpPut("{id}"), Authorize(Roles = "Administrador")]
    public async Task<ActionResult<Equipamento>> Editar(int id, EquipamentoEntrada dados)
    {
        var item = await banco.Equipamentos.FindAsync(id);
        if (item is null) return NotFound();
        if (!await Salvar(item, dados)) return Conflict("Número de série já cadastrado");
        return item;
    }

    private async Task<bool> Salvar(Equipamento e, EquipamentoEntrada d)
    {
        var serie = d.NumeroSerie.Trim().ToUpperInvariant();
        if (await banco.Equipamentos.AnyAsync(x => x.NumeroSerie == serie && x.Id != e.Id)) return false;
        (e.Nome, e.NumeroSerie, e.ValorDiaria) = (d.Nome.Trim(), serie, d.ValorDiaria);
        if (e.Id == 0) banco.Add(e);
        await banco.SaveChangesAsync();
        return true;
    }
}
