using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;

namespace LocadoraApi;

//situacao do equipamento//
public enum Status { Disponivel, Reservado, Alugado, EmManutencao }

//tabelas//
public class Cliente
{
    public int Id { get; set; }
    public string Nome { get; set; } = "";
    public string Email { get; set; } = "";
    public string Telefone { get; set; } = "";
}

public class Equipamento
{
    public int Id { get; set; }
    public string Nome { get; set; } = "";
    public string NumeroSerie { get; set; } = "";
    public decimal ValorDiaria { get; set; }
    public Status Status { get; set; } = Status.Disponivel;
}

//aluguel, um equipamento por vez//
public class Aluguel
{
    public int Id { get; set; }
    public int ClienteId { get; set; }
    public int EquipamentoId { get; set; }
    public DateOnly Inicio { get; set; }
    public DateOnly FimPrevisto { get; set; }
    public DateOnly? RetiradoEm { get; set; }
    public DateOnly? DevolvidoEm { get; set; }
    public bool Cancelado { get; set; }
    public decimal ValorDiaria { get; set; }
    public decimal? Total { get; set; }
}

public record AluguelEntrada(int ClienteId, int EquipamentoId, DateOnly Inicio, DateOnly FimPrevisto);

//ordem de servico//
public enum StatusOs { Aberta, Orcada, Concluida }

public class OrdemServico
{
    public int Id { get; set; }
    public int EquipamentoId { get; set; }
    public int? AluguelId { get; set; }
    public string Defeito { get; set; } = "";
    public StatusOs Status { get; set; } = StatusOs.Aberta;
    public decimal? Custo { get; set; }
    public DateOnly AbertaEm { get; set; }
    public DateOnly? ConcluidaEm { get; set; }
}

public record OsEntrada(int EquipamentoId, [Required, StringLength(500)] string Defeito);

public record OrcamentoEntrada([Range(0, 100000)] decimal Custo);

//usuarios do sistema//
public class Usuario
{
    public int Id { get; set; }
    public string Login { get; set; } = "";
    public string SenhaHash { get; set; } = "";
    public string Perfil { get; set; } = "";
}

public record LoginEntrada(
    [Required, StringLength(50)] string Login,
    [Required, StringLength(100)] string Senha);

//validacao do que chega na api//
public record ClienteEntrada(
    [Required, StringLength(100)] string Nome,
    [Required, EmailAddress, StringLength(150)] string Email,
    [Required, RegularExpression(@"^[0-9()+\-\s]{8,20}$", ErrorMessage = "Utilize um número real")] string Telefone);

public record EquipamentoEntrada(
    [Required, StringLength(100)] string Nome,
    [Required, StringLength(50)] string NumeroSerie,
    [Range(1, 100000)] decimal ValorDiaria);

public class Banco(DbContextOptions<Banco> opcoes) : DbContext(opcoes)
{
    public DbSet<Cliente> Clientes => Set<Cliente>();
    public DbSet<Equipamento> Equipamentos => Set<Equipamento>();

    public DbSet<Aluguel> Alugueis => Set<Aluguel>();

    public DbSet<OrdemServico> OrdensServico => Set<OrdemServico>();

    public DbSet<Usuario> Usuarios => Set<Usuario>();

    //nao deixa repetir email nem numero de serie//
    protected override void OnModelCreating(ModelBuilder m)
    {
        m.Entity<Cliente>().HasIndex(c => c.Email).IsUnique();
        m.Entity<Usuario>().HasIndex(u => u.Login).IsUnique();
        m.Entity<Equipamento>().HasIndex(e => e.NumeroSerie).IsUnique();
        m.Entity<Aluguel>().HasOne<Cliente>().WithMany().HasForeignKey(a => a.ClienteId);
        m.Entity<Aluguel>().HasOne<Equipamento>().WithMany().HasForeignKey(a => a.EquipamentoId);
        m.Entity<OrdemServico>().HasOne<Equipamento>().WithMany().HasForeignKey(o => o.EquipamentoId);
        m.Entity<OrdemServico>().HasOne<Aluguel>().WithMany().HasForeignKey(o => o.AluguelId);
    }
}
