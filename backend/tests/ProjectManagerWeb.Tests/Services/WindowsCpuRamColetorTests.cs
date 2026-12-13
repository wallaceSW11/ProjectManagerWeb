using System.Runtime.Versioning;
using ProjectManagerWeb.src.Services.Monitoramento.Coletores;

namespace ProjectManagerWeb.Tests.Services;

[SupportedOSPlatform("windows")]
public class WindowsCpuRamColetorTests
{
    [SupportedOSPlatform("windows")]
    public class UsarTempoProcessadorParaBuild : WindowsCpuRamColetorTests
    {
        [Theory]
        [InlineData(19045, false)]
        [InlineData(22631, false)]
        [InlineData(26099, false)]
        [InlineData(26100, true)]
        [InlineData(26200, true)]
        public void Deve_usar_tempo_processador_apenas_a_partir_da_build_26100(int buildWindows, bool esperado)
        {
            var resultado = WindowsCpuRamColetor.UsarTempoProcessadorParaBuild(buildWindows);

            resultado.Should().Be(esperado);
        }
    }

    [SupportedOSPlatform("windows")]
    public class ObterNomeContadorCpu : WindowsCpuRamColetorTests
    {
        [Theory]
        [InlineData(19045, "% Processor Utility")]
        [InlineData(22631, "% Processor Utility")]
        [InlineData(26099, "% Processor Utility")]
        [InlineData(26100, "% Processor Time")]
        [InlineData(26200, "% Processor Time")]
        public void Deve_retornar_nome_do_contador_conforme_build_do_windows(int buildWindows, string esperado)
        {
            var resultado = WindowsCpuRamColetor.ObterNomeContadorCpu(buildWindows);

            resultado.Should().Be(esperado);
        }
    }

    [SupportedOSPlatform("windows")]
    public class ObterMetricaCpuPara : WindowsCpuRamColetorTests
    {
        [Theory]
        [InlineData(true, "processor-time")]
        [InlineData(false, "utility")]
        public void Deve_retornar_identificador_da_metrica_conforme_modo_de_coleta(bool usarTempoProcessador, string esperado)
        {
            var resultado = WindowsCpuRamColetor.ObterMetricaCpuPara(usarTempoProcessador);

            resultado.Should().Be(esperado);
        }
    }
}
