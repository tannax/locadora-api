using Microsoft.AspNetCore.Authorization;
using System.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace LocadoraApi.Controllers;

[Authorize(Roles = "Administrador,Atendente")]
[ApiController, Route("alugueis")]
public class AlugueisController(Banco banco) : ControllerBase
{
    //data de hoje no horario de brasilia//
    private static DateOnly Hoje => DateOnly.FromDateTime(DateTime.UtcNow.AddHours(-3));

    [HttpGet]
    public async Task<List<Aluguel>> Listar(int pagina = 1) =>
        await banco.Alugueis.OrderByDescending(a => a.Id)
            .Skip((Math.Clamp(pagina, 1, 10000) - 1) * 20).Take(20).ToListAsync();

    [HttpGet("{id}")]
    public async Task<ActionResult<Aluguel>> Buscar(int id) =>
        await banco.Alugueis.FindAsync(id) is { } a ? a : NotFound();

    //reserva//
    [HttpPost]
    public async Task<ActionResult<Aluguel>> Reservar(AluguelEntrada d)
    {
        if (d.Inicio < Hoje || d.FimPrevisto < d.Inicio || d.FimPrevisto.DayNumber - d.Inicio.DayNumber >= 90)
            return BadRequest("Período inválido (de hoje em diante, até 90 dias)");

        //transacao trava o banco para duas reservas nao passarem juntas//
        await using var t = await banco.Database.BeginTransactionAsync(IsolationLevel.Serializable);

        var item = await banco.Equipamentos.FindAsync(d.EquipamentoId);
        if (item is null || !await banco.Clientes.AnyAsync(c => c.Id == d.ClienteId))
            return NotFound("Cliente ou equipamento não encontrado");
        if (item.Status == Status.EmManutencao) return Conflict("Equipamento em manutenção");

        //bloqueio de datas sobrepostas//
        var ocupado = await banco.Alugueis.AnyAsync(a =>
            a.EquipamentoId == d.EquipamentoId && !a.Cancelado && a.DevolvidoEm == null &&
            a.Inicio <= d.FimPrevisto && a.FimPrevisto >= d.Inicio);
        if (ocupado) return Conflict("Equipamento já reservado nesse período");

        var aluguel = new Aluguel
        {
            ClienteId = d.ClienteId, EquipamentoId = d.EquipamentoId,
            Inicio = d.Inicio, FimPrevisto = d.FimPrevisto, ValorDiaria = item.ValorDiaria
        };
        banco.Add(aluguel);
        await banco.SaveChangesAsync();
        await t.CommitAsync();
        return CreatedAtAction(nameof(Buscar), new { id = aluguel.Id }, aluguel);
    }

    //retirada//
    [HttpPost("{id}/retirada")]
    public async Task<ActionResult<Aluguel>> Retirar(int id)
    {
        await using var t = await banco.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var a = await banco.Alugueis.FindAsync(id);
        if (a is null) return NotFound();
        if (a.Cancelado || a.RetiradoEm != null || Hoje < a.Inicio || Hoje > a.FimPrevisto)
            return Conflict("Retirada não permitida");

        var item = await banco.Equipamentos.FindAsync(a.EquipamentoId);
        if (item!.Status != Status.Disponivel) return Conflict("Equipamento indisponível");

        (a.RetiradoEm, item.Status) = (Hoje, Status.Alugado);
        await banco.SaveChangesAsync();
        await t.CommitAsync();
        return a;
    }

    //devolucao com vistoria//
    [HttpPost("{id}/devolucao")]
    public async Task<ActionResult<Aluguel>> Devolver(int id, bool comDefeito = false)
    {
        await using var t = await banco.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var a = await banco.Alugueis.FindAsync(id);
        if (a is null) return NotFound();
        if (a.RetiradoEm == null || a.DevolvidoEm != null) return Conflict("Devolução não permitida");

        var item = await banco.Equipamentos.FindAsync(a.EquipamentoId);
        item!.Status = comDefeito ? Status.EmManutencao : Status.Disponivel;

        //defeito na vistoria abre a os sozinho//
        if (comDefeito)
            banco.Add(new OrdemServico
            {
                EquipamentoId = a.EquipamentoId, AluguelId = a.Id,
                Defeito = "Defeito na vistoria de devolução", AbertaEm = Hoje
            });

        //diarias contratadas mais atraso com 50% de multa//
        var dias = a.FimPrevisto.DayNumber - a.Inicio.DayNumber + 1;
        var atraso = Math.Max(0, Hoje.DayNumber - a.FimPrevisto.DayNumber);
        (a.DevolvidoEm, a.Total) = (Hoje, a.ValorDiaria * (dias + atraso * 1.5m));

        await banco.SaveChangesAsync();
        await t.CommitAsync();
        return a;
    }

    //cancelamento, so antes da retirada//
    [HttpPost("{id}/cancelamento")]
    public async Task<ActionResult<Aluguel>> Cancelar(int id)
    {
        await using var t = await banco.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var a = await banco.Alugueis.FindAsync(id);
        if (a is null) return NotFound();
        if (a.Cancelado || a.RetiradoEm != null) return Conflict("Cancelamento não permitido");
        a.Cancelado = true;
        await banco.SaveChangesAsync();
        await t.CommitAsync();
        return a;
    }
}
