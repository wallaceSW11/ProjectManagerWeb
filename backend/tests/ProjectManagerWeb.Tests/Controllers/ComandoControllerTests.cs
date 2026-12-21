using System.Text;
using Microsoft.AspNetCore.Mvc;
using ProjectManagerWeb.src.Controllers;
using ProjectManagerWeb.src.DTOs;
using ProjectManagerWeb.src.Services;
using ProjectManagerWeb.src.Utils;
using ProjectManagerWeb.Tests.Utils;

namespace ProjectManagerWeb.Tests.Controllers;

[Collection("PathHelper")]
public class ComandoControllerTests : IDisposable
{
    private readonly EscopoBancoTemporario _banco = new();
    private readonly ComandoController _sut;

    public ComandoControllerTests()
    {
        var service = new ComandoService(
            Substitute.For<RepositorioJsonService>(),
            Substitute.For<IIDEJsonService>(),
            Substitute.For<IShellExecutor>());

        _sut = new ComandoController(service);
    }

    public void Dispose() => _banco.Dispose();

    [Collection("PathHelper")]
    public class ObterHistoricoComandos : ComandoControllerTests
    {
        [Fact]
        public void Deve_retornar_ok_com_lista_vazia_quando_arquivo_de_log_nao_existe()
        {
            var resultado = _sut.ObterHistoricoComandos();

            var ok = resultado.Should().BeOfType<OkObjectResult>().Subject;
            var historico = ok.Value.Should().BeAssignableTo<List<HistoricoComandoResponseDTO>>().Subject;
            historico.Should().BeEmpty();
        }

        [Fact]
        public void Deve_retornar_ok_com_registros_em_ordem_reversa_quando_log_possui_entradas()
        {
            File.WriteAllLines(_banco.CaminhoLog,
            [
                "[2026-12-21 10:00:00] OK - primeiro comando",
                "[2026-12-21 10:05:00] ERRO (1): falha - segundo comando"
            ], Encoding.UTF8);

            var resultado = _sut.ObterHistoricoComandos();

            var ok = resultado.Should().BeOfType<OkObjectResult>().Subject;
            var historico = ok.Value.Should().BeAssignableTo<List<HistoricoComandoResponseDTO>>().Subject;
            historico.Should().HaveCount(2);
            historico[0].Descricao.Should().Be("segundo comando");
            historico[1].Descricao.Should().Be("primeiro comando");
        }

        [Fact]
        public void Deve_retornar_erro_interno_generico_quando_ocorrer_erro_ao_ler_arquivo_de_log()
        {
            using var bloqueio = new FileStream(_banco.CaminhoLog, FileMode.Create, FileAccess.Write, FileShare.None);

            var resultado = _sut.ObterHistoricoComandos();

            var erro = resultado.Should().BeOfType<ObjectResult>().Subject;
            erro.StatusCode.Should().Be(500);
            erro.Value.Should().Be("Falha ao carregar o histórico de comandos.");
        }
    }
}
