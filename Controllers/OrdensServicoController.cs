using Microsoft.AspNetCore.Authorization;
using System.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace LocadoraApi.Controllers;

[Authorize(Roles = "Administrador,Tecnico")]
[ApiController, Route("ordens-servico")]
public class OrdensServicoController(Banco banco) : ControllerBase
{
    //data de hoje no horario de brasilia//
    private static DateOnly Hoje => DateOnly.FromDateTime(DateTime.UtcNow.AddHours(-3));

    [HttpGet]
    public async Task<List<OrdemServico>> Listar(int pagina = 1) =>
        await banco.OrdensServico.OrderByDescending(o => o.Id)
            .Skip((Math.Clamp(pagina, 1, 10000) - 1) * 20).Take(20).ToListAsync();

    [HttpGet("{id}")]
    public async Task<ActionResult<OrdemServico>> Buscar(int id) =>
        await banco.OrdensServico.FindAsync(id) is { } o ? o : NotFound();

    //abertura manual, para defeito achado fora de um aluguel//
    [HttpPost]
    public async Task<ActionResult<OrdemServico>> Abrir(OsEntrada d)
    {
        await using var t = await banco.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var item = await banco.Equipamentos.FindAsync(d.EquipamentoId);
        if (item is null) return NotFound("Equipamento não encontrado");
        if (item.Status != Status.Disponivel) return Conflict("Equipamento alugado ou já em manutenção");

        var os = new OrdemServico { EquipamentoId = item.Id, Defeito = d.Defeito.Trim(), AbertaEm = Hoje };
        item.Status = Status.EmManutencao;
        banco.Add(os);
        await banco.SaveChangesAsync();
        await t.CommitAsync();
        return CreatedAtAction(nameof(Buscar), new { id = os.Id }, os);
    }

    //orcamento//
    [HttpPost("{id}/orcamento")]
    public async Task<ActionResult<OrdemServico>> Orcar(int id, OrcamentoEntrada d)
    {
        var os = await banco.OrdensServico.FindAsync(id);
        if (os is null) return NotFound();
        if (os.Status == StatusOs.Concluida) return Conflict("OS já concluída");
        (os.Custo, os.Status) = (d.Custo, StatusOs.Orcada);
        await banco.SaveChangesAsync();
        return os;
    }

    //conclusao libera o equipamento//
    [HttpPost("{id}/conclusao")]
    public async Task<ActionResult<OrdemServico>> Concluir(int id)
    {
        await using var t = await banco.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var os = await banco.OrdensServico.FindAsync(id);
        if (os is null) return NotFound();
        if (os.Status != StatusOs.Orcada) return Conflict("Faça o orçamento antes de concluir");

        var item = await banco.Equipamentos.FindAsync(os.EquipamentoId);
        item!.Status = Status.Disponivel;
        (os.Status, os.ConcluidaEm) = (StatusOs.Concluida, Hoje);
        await banco.SaveChangesAsync();
        await t.CommitAsync();
        return os;
    }
}
