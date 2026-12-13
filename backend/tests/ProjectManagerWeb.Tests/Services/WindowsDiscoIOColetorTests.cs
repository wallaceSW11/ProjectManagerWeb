using System.Runtime.Versioning;
using ProjectManagerWeb.src.Services.Monitoramento.Coletores;

namespace ProjectManagerWeb.Tests.Services;

[SupportedOSPlatform("windows")]
public class WindowsDiscoIOColetorTests
{
    [SupportedOSPlatform("windows")]
    public class CalcularAtividade : WindowsDiscoIOColetorTests
    {
        [Fact]
        public void Deve_retornar_zero_quando_nao_ha_io_mesmo_com_tempo_ocioso_zerado()
        {
            var atividade = WindowsDiscoIOColetor.CalcularAtividade(0, 0, 0, 0, 0, 1.0);

            atividade.Should().Be(0.0);
        }

        [Fact]
        public void Deve_calcular_atividade_pelo_tempo_ocioso_quando_maior_que_zero()
        {
            var atividade = WindowsDiscoIOColetor.CalcularAtividade(1024, 0, 1_000_000, 0, 5_000_000, 1.0);

            atividade.Should().BeApproximately(50.0, 0.001);
        }

        [Fact]
        public void Deve_limitar_em_zero_quando_tempo_ocioso_excede_o_intervalo()
        {
            var atividade = WindowsDiscoIOColetor.CalcularAtividade(1024, 0, 1_000_000, 0, 15_000_000, 1.0);

            atividade.Should().Be(0.0);
        }

        [Fact]
        public void Deve_calcular_por_tempo_de_leitura_e_escrita_quando_tempo_ocioso_eh_zero_e_houve_io()
        {
            var atividade = WindowsDiscoIOColetor.CalcularAtividade(1024, 512, 2_500_000, 2_500_000, 0, 1.0);

            atividade.Should().BeApproximately(50.0, 0.001);
        }

        [Fact]
        public void Deve_limitar_em_cem_quando_soma_de_leitura_e_escrita_excede_intervalo_e_tempo_ocioso_eh_zero()
        {
            var atividade = WindowsDiscoIOColetor.CalcularAtividade(1024, 512, 8_000_000, 7_000_000, 0, 1.0);

            atividade.Should().Be(100.0);
        }
    }
}
