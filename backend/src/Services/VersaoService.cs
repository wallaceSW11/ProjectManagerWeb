using System.Diagnostics;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text.Json;
using ProjectManagerWeb.src.DTOs;
using ProjectManagerWeb.src.Utils;

namespace ProjectManagerWeb.src.Services;

public class VersaoService(HttpClient httpClient, ConfiguracaoService configuracaoService)
{
    private const string RepoUrl = "wallaceSW11/ProjectManagerWeb";
    private static readonly TimeSpan CacheDuration = TimeSpan.FromHours(1);
    private static readonly string[] VariaveisGraficas = ["DISPLAY", "XAUTHORITY", "WAYLAND_DISPLAY", "XDG_RUNTIME_DIR", "DBUS_SESSION_BUS_ADDRESS"];
    private static DateTime _ultimaConsulta = DateTime.MinValue;
    private static VersaoResponseDTO? _cache;

    public async Task<VersaoResponseDTO> ObterVersaoAsync()
    {
        var versaoAtual = ObterVersaoAtual();

        if (_cache is not null && DateTime.UtcNow - _ultimaConsulta < CacheDuration)
            return _cache with { VersaoAtual = versaoAtual };

        try
        {
            var request = new HttpRequestMessage(HttpMethod.Get,
                $"https://api.github.com/repos/{RepoUrl}/releases/latest");

            request.Headers.UserAgent.ParseAdd("PMW-Updater");

            using var response = await httpClient.SendAsync(request);
            if (!response.IsSuccessStatusCode)
                return new VersaoResponseDTO(versaoAtual, null, null, null);

            var json = await response.Content.ReadAsStringAsync();
            using var doc = JsonDocument.Parse(json);
            var root = doc.RootElement;

            var tagName = root.TryGetProperty("tag_name", out var tag) ? tag.GetString() : null;
            var htmlUrl = root.TryGetProperty("html_url", out var url) ? url.GetString() : null;

            string? downloadUrl = null;
            if (root.TryGetProperty("assets", out var assets))
            {
                var os = RuntimeInformation.IsOSPlatform(OSPlatform.Windows) ? "Windows" : "Linux";
                foreach (var asset in assets.EnumerateArray())
                {
                    var name = asset.TryGetProperty("name", out var n) ? n.GetString() : null;
                    if (name is not null && name.Contains($"PMW_{os}_", StringComparison.OrdinalIgnoreCase))
                    {
                        downloadUrl = asset.TryGetProperty("browser_download_url", out var d)
                            ? d.GetString()
                            : null;
                        break;
                    }
                }
            }

            var versaoNova = tagName?.TrimStart('v') ?? null;
            if (versaoNova is not null && CompararVersao(versaoNova, versaoAtual) <= 0)
                versaoNova = null;

            var resultado = new VersaoResponseDTO(versaoAtual, versaoNova, htmlUrl, downloadUrl);

            _cache = resultado;
            _ultimaConsulta = DateTime.UtcNow;

            return resultado;
        }
        catch
        {
            return new VersaoResponseDTO(versaoAtual, null, null, null);
        }
    }

    public async Task AtualizarAplicacaoAsync()
    {
        if (OperatingSystem.IsWindows())
        {
            ExecutarAtualizacaoWindows();
            return;
        }

        var config = await configuracaoService.ObterConfiguracaoEmCacheAsync();
        ExecutarAtualizacaoLinux(config.TerminalLinux);
    }

    private static void ExecutarAtualizacaoWindows()
    {
        var shell = LocalizarExecutavelNoPath("pwsh.exe") ?? "powershell.exe";
        var psi = new ProcessStartInfo
        {
            FileName = shell,
            Arguments = "-NoExit -ExecutionPolicy Bypass -Command \"pmw update\"",
            UseShellExecute = true,
            CreateNoWindow = false
        };

        var processo = Process.Start(psi);
        if (processo is null)
            throw new InvalidOperationException("Não foi possível iniciar o terminal de atualização no Windows.");
    }

    private static void ExecutarAtualizacaoLinux(string? terminalPreferido)
    {
        if (LocalizarExecutavelNoPath("systemd-run") is null)
            throw new InvalidOperationException("systemd-run não encontrado. Execute 'pmw update' em um terminal próprio.");

        var comandoPmw = File.Exists("/usr/local/bin/pmw") ? "/usr/local/bin/pmw" : "pmw";
        var prepararLog = "LOG_DIR=\"${XDG_STATE_HOME:-$HOME/.local/state}/pmw\"; mkdir -p \"$LOG_DIR\"; LOG_FILE=\"$LOG_DIR/update.log\"";
        var scriptAtualizacao = $"{prepararLog}; {comandoPmw} update 2>&1 | tee \"$LOG_FILE\"; codigo=${{PIPESTATUS[0]}}; echo ''; echo \"Finalizado (código $codigo). Pressione Enter para fechar...\"; read -r _";
        var scriptHeadless = $"{prepararLog}; {comandoPmw} update > \"$LOG_FILE\" 2>&1";

        var comandoTerminal = ResolverComandoTerminalLinux(terminalPreferido, scriptAtualizacao);
        var comandoExecucao = comandoTerminal ?? ["bash", "-c", scriptHeadless];
        var psi = CriarProcessoSystemdRun(comandoExecucao);

        var processo = Process.Start(psi);
        if (processo is null)
            throw new InvalidOperationException("Não foi possível iniciar o processo de atualização no Linux.");
    }

    private static ProcessStartInfo CriarProcessoSystemdRun(List<string> comandoExecucao)
    {
        var psi = new ProcessStartInfo
        {
            FileName = "systemd-run",
            UseShellExecute = false,
            CreateNoWindow = true
        };

        AmbienteGrafico.Aplicar(psi);

        psi.ArgumentList.Add("--user");
        psi.ArgumentList.Add("--collect");
        psi.ArgumentList.Add("--no-block");
        psi.ArgumentList.Add($"--unit=pmw-update-{DateTime.UtcNow:yyyyMMddHHmmssfff}");

        AdicionarVariaveisGraficasSystemdRun(psi);

        foreach (var argumento in comandoExecucao)
            psi.ArgumentList.Add(argumento);

        return psi;
    }

    private static void AdicionarVariaveisGraficasSystemdRun(ProcessStartInfo psi)
    {
        foreach (var variavel in VariaveisGraficas)
        {
            if (psi.Environment.TryGetValue(variavel, out var valor) && !string.IsNullOrWhiteSpace(valor))
                psi.ArgumentList.Add($"--setenv={variavel}={valor}");
        }
    }

    private static List<string>? ResolverComandoTerminalLinux(string? preferido, string script)
    {
        var candidatos = new[] { preferido?.ToLowerInvariant(), "ptyxis", "ghostty", "gnome-terminal", "konsole", "xfce4-terminal", "xterm" }
            .Where(t => !string.IsNullOrWhiteSpace(t))
            .Distinct()
            .ToList();

        foreach (var terminal in candidatos)
        {
            var executavel = LocalizarExecutavelNoPath(terminal!);
            if (executavel is null) continue;

            return terminal switch
            {
                "ptyxis" => [executavel, "--new-window", "--", "bash", "-c", script],
                "ghostty" => [executavel, "-e", "bash", "-c", script],
                "gnome-terminal" => [executavel, "--", "bash", "-c", script],
                "konsole" => [executavel, "-e", "bash", "-c", script],
                "xfce4-terminal" => [executavel, "-x", "bash", "-c", script],
                _ => [executavel, "-e", "bash", "-c", script]
            };
        }

        return null;
    }

    private static string? LocalizarExecutavelNoPath(string nome)
    {
        var path = Environment.GetEnvironmentVariable("PATH");
        if (string.IsNullOrWhiteSpace(path)) return null;

        foreach (var diretorio in path.Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries))
        {
            var caminho = Path.Combine(diretorio, nome);
            if (File.Exists(caminho)) return caminho;
        }

        return null;
    }

    private static string ObterVersaoAtual()
    {
        var assembly = Assembly.GetExecutingAssembly();
        var infoVersion = assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion;
        if (infoVersion is not null)
        {
            var match = System.Text.RegularExpressions.Regex.Match(infoVersion, @"\d+\.\d+\.\d+");
            if (match.Success) return match.Value;
        }
        var version = assembly.GetName().Version;
        return version is null ? "0.0.0" : $"{version.Major}.{version.Minor}.{version.Build}";
    }

    internal static int CompararVersao(string a, string b)
    {
        var partesA = a.Split('.');
        var partesB = b.Split('.');

        for (int i = 0; i < Math.Max(partesA.Length, partesB.Length); i++)
        {
            int numA = i < partesA.Length && int.TryParse(partesA[i], out var x) ? x : 0;
            int numB = i < partesB.Length && int.TryParse(partesB[i], out var y) ? y : 0;

            if (numA != numB)
                return numA.CompareTo(numB);
        }

        return 0;
    }
}
