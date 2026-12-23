using System.Text.RegularExpressions;

namespace ProjectManagerWeb.src.Utils;

public class ShellExecute
{
    private static readonly object _logLock = new();
    private static readonly TimeSpan TimeoutRegex = TimeSpan.FromMilliseconds(100);
    private static readonly Regex RegexTokenEnv = new(
        @"(?<prefixo>(?:\$env:|export\s+)?GH_TOKEN\s*=\s*[""']?)[^""'\s;]+",
        RegexOptions.Compiled | RegexOptions.IgnoreCase,
        TimeoutRegex);
    private static readonly Regex RegexBearer = new(
        @"(?<prefixo>Authorization\s*:\s*Bearer\s+)[^\s""']+",
        RegexOptions.Compiled | RegexOptions.IgnoreCase,
        TimeoutRegex);
    private static readonly Regex RegexCredencialUrl = new(
        @"(?<prefixo>x-access-token\s*:\s*)[^@\s]+",
        RegexOptions.Compiled | RegexOptions.IgnoreCase,
        TimeoutRegex);

    public static string CaminhoLog => Path.Combine(PathHelper.BancoPath, "comandos-executados.txt");

    private static IShellProvider _provider = null!;

    public static void Configure(IShellProvider provider) =>
        _provider = provider ?? throw new ArgumentNullException(nameof(provider));

    public static void ExecutarComando(string command, string? perfilTerminal = null, string? githubToken = null, string? complementoTerminal = null, bool semInterface = false)
    {
        if (string.IsNullOrWhiteSpace(command))
            throw new ArgumentException("O comando não pode ser nulo ou vazio.", nameof(command));

        var comandoFinal = InjetarToken(command, githubToken);

        if (semInterface || comandoFinal.Contains("Exit;", StringComparison.OrdinalIgnoreCase))
            ExecutarComandoSemInterface(comandoFinal);
        else
            ExecutarComandoComInterface(comandoFinal, perfilTerminal, complementoTerminal);
    }

    public static void ExecutarComandoComInterface(string command, string? perfilTerminal = null, string? complementoTerminal = null)
    {
        if (string.IsNullOrWhiteSpace(command))
            throw new ArgumentException("O comando não pode ser nulo ou vazio.", nameof(command));

        LogComando(command, "SOLICITADO", perfilTerminal);

        try
        {
            _provider.ExecutarComInterface(command, perfilTerminal, complementoTerminal);
        }
        catch (Exception ex)
        {
            LogComando(command, $"ERRO: {ex.Message}", perfilTerminal);
            throw new Exception($"Erro ao executar o comando: {ex.Message}", ex);
        }
    }

    public static void ExecutarComandoComoAdministrador(string command, string? perfilTerminal = null)
    {
        if (string.IsNullOrWhiteSpace(command))
            throw new ArgumentException("O comando não pode ser nulo ou vazio.", nameof(command));

        LogComando(command, "ADMIN SOLICITADO", perfilTerminal);

        try
        {
            _provider.ExecutarComoAdministrador(command, perfilTerminal);
        }
        catch (Exception ex)
        {
            LogComando(command, $"ADMIN ERRO: {ex.Message}", perfilTerminal);
            throw new Exception($"Erro ao executar o comando como administrador: {ex.Message}", ex);
        }
    }

    public static void ExecutarComandoSemInterface(string command)
    {
        if (string.IsNullOrWhiteSpace(command))
            throw new ArgumentException("O comando não pode ser nulo ou vazio.", nameof(command));

        LogComando(command, "SOLICITADO");

        try
        {
            _provider.ExecutarSemInterface(command);
        }
        catch (Exception ex)
        {
            LogComando(command, $"ERRO: {ex.Message}");
            throw new Exception($"Erro ao executar o comando: {ex.Message}", ex);
        }
    }

    public static void AbrirDiretorio(string caminho)
    {
        if (string.IsNullOrWhiteSpace(caminho))
            throw new ArgumentException("O diretório não pode ser nulo ou vazio.", nameof(caminho));

        LogComando($"abrir diretório: {caminho}", "SOLICITADO");

        try
        {
            _provider.AbrirDiretorio(caminho);
        }
        catch (Exception ex)
        {
            LogComando($"abrir diretório: {caminho}", $"ERRO: {ex.Message}");
            throw new Exception($"Erro ao abrir o diretório: {ex.Message}", ex);
        }
    }

    public static void AbrirArquivo(string caminho)
    {
        if (string.IsNullOrWhiteSpace(caminho))
            throw new ArgumentException("O arquivo não pode ser nulo ou vazio.", nameof(caminho));

        if (!File.Exists(caminho))
            throw new FileNotFoundException("Arquivo não encontrado.", caminho);

        LogComando($"abrir arquivo: {caminho}", "SOLICITADO");

        try
        {
            _provider.AbrirArquivo(caminho);
        }
        catch (Exception ex)
        {
            LogComando($"abrir arquivo: {caminho}", $"ERRO: {ex.Message}");
            throw new Exception($"Erro ao abrir o arquivo: {ex.Message}", ex);
        }
    }

    internal static string EscaparValorShell(string valor)
    {
        if (valor.IndexOfAny(['\0', '\r', '\n']) >= 0)
            throw new ArgumentException("Valor contém caracteres de controle inválidos.");

        return OperatingSystem.IsWindows()
            ? $"'{valor.Replace("'", "''")}'"
            : $"'{valor.Replace("'", "'\\''")}'";
    }

    private static string InjetarToken(string command, string? githubToken)
    {
        if (string.IsNullOrWhiteSpace(githubToken)) return command;

        var tokenEscapado = EscaparValorShell(githubToken);
        var prefix = OperatingSystem.IsWindows()
            ? $"$env:GH_TOKEN={tokenEscapado}; "
            : $"export GH_TOKEN={tokenEscapado}; ";

        return prefix + command;
    }

    public static void LogComando(string command, string status = "SOLICITADO", string? perfilTerminal = null)
    {
        try
        {
            var timestamp = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
            var perfil = !string.IsNullOrWhiteSpace(perfilTerminal) ? $" [Perfil: {perfilTerminal}]" : "";
            var comandoSanitizado = MascararSegredos(command);
            var logEntry = $"[{timestamp}] {status}{perfil} - {comandoSanitizado}{Environment.NewLine}";

            lock (_logLock)
            {
                File.AppendAllText(CaminhoLog, logEntry);
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Trace.TraceError($"Erro ao registrar comando no log: {ex.Message}");
        }
    }

    internal static string MascararSegredos(string texto)
    {
        if (string.IsNullOrEmpty(texto)) return texto;

        var mascarado = RegexTokenEnv.Replace(texto, "${prefixo}***");
        mascarado = RegexBearer.Replace(mascarado, "${prefixo}***");
        return RegexCredencialUrl.Replace(mascarado, "${prefixo}***");
    }
}
