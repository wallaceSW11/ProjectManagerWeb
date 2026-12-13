namespace ProjectManagerWeb.src.Services.Monitoramento.Coletores;

public interface ICpuRamColetor
{
    string ObterSistemaOperacional();
    string? ObterCpuNome();
    double? ObterCpuFrequenciaMhz();
    double? ObterCpuTemperaturaCelsius();
    double? ObterDiscoTemperaturaCelsius();
    double? ObterCpuPercentual();
    string ObterMetricaCpu() => OperatingSystem.IsWindows() ? "utility" : "processor-time";
    double? ObterRamVelocidadeMhz();
    (long total, long disponivel) ObterMemoria();
    (long total, long usado) ObterSwap();
}
