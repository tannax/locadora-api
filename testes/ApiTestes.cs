using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Xunit;

public class ApiTestes : IDisposable
{
    private const string Senha = "senha-de-teste";
    private readonly string arquivo = Path.Combine(Path.GetTempPath(), $"teste-{Guid.NewGuid()}.db");
    private readonly WebApplicationFactory<Program> app;
    private readonly HttpClient api;

    //cada teste usa um banco novo, o seu nao e tocado//
    public ApiTestes()
    {
        app = new WebApplicationFactory<Program>().WithWebHostBuilder(b =>
        {
            b.UseSetting("BANCO", $"Data Source={arquivo};Pooling=False");
            b.UseSetting("SENHA_INICIAL", Senha);
        });
        api = app.CreateClient();
    }

    public void Dispose()
    {
        app.Dispose();
        File.Delete(arquivo);
    }

    //ajudantes//
    private static string Dia(int mais) =>
        DateOnly.FromDateTime(DateTime.UtcNow.AddHours(-3)).AddDays(mais).ToString("yyyy-MM-dd");

    private async Task Entrar(string login)
    {
        var r = await api.PostAsJsonAsync("/login", new { login, senha = Senha });
        var json = await r.Content.ReadFromJsonAsync<JsonElement>();
        api.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", json.GetProperty("token").GetString());
    }

    private async Task<JsonElement> Enviar(string rota, object? dados, HttpStatusCode esperado)
    {
        var r = await api.PostAsJsonAsync(rota, dados);
        Assert.Equal(esperado, r.StatusCode);
        var texto = await r.Content.ReadAsStringAsync();
        return texto.StartsWith('{') ? JsonDocument.Parse(texto).RootElement : default;
    }

    private async Task Preparar()
    {
        await Entrar("administrador");
        await Enviar("/clientes", new { nome = "João", email = "joao@exemplo.com", telefone = "21999990000" }, HttpStatusCode.Created);
        await Enviar("/equipamentos", new { nome = "Câmera", numeroSerie = "CAM-001", valorDiaria = 80 }, HttpStatusCode.Created);
    }

    private object Reserva(int inicio, int fim) =>
        new { clienteId = 1, equipamentoId = 1, inicio = Dia(inicio), fimPrevisto = Dia(fim) };

    //permissoes//
    [Fact]
    public async Task Sem_login_e_sem_perfil_nao_entra()
    {
        Assert.Equal(HttpStatusCode.Unauthorized, (await api.GetAsync("/clientes")).StatusCode);
        await Entrar("tecnico");
        Assert.Equal(HttpStatusCode.Forbidden, (await api.GetAsync("/clientes")).StatusCode);
    }

    //datas sobrepostas//
    [Fact]
    public async Task Nao_reserva_datas_sobrepostas()
    {
        await Preparar();
        await Enviar("/alugueis", Reserva(0, 3), HttpStatusCode.Created);
        await Enviar("/alugueis", Reserva(3, 5), HttpStatusCode.Conflict);
        await Enviar("/alugueis", Reserva(4, 5), HttpStatusCode.Created);
    }

    //ciclo completo//
    [Fact]
    public async Task Defeito_abre_os_e_conclusao_libera()
    {
        await Preparar();
        await Enviar("/alugueis", Reserva(0, 3), HttpStatusCode.Created);
        await Enviar("/alugueis/1/retirada", null, HttpStatusCode.OK);
        var volta = await Enviar("/alugueis/1/devolucao?comDefeito=true", null, HttpStatusCode.OK);
        Assert.Equal(320, volta.GetProperty("total").GetDecimal());

        await Enviar("/ordens-servico/1/conclusao", null, HttpStatusCode.Conflict);
        await Enviar("/ordens-servico/1/orcamento", new { custo = 150 }, HttpStatusCode.OK);
        await Enviar("/ordens-servico/1/conclusao", null, HttpStatusCode.OK);

        var item = await api.GetFromJsonAsync<JsonElement>("/equipamentos/1");
        Assert.Equal("Disponivel", item.GetProperty("status").GetString());
    }
}
