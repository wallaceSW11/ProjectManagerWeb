namespace ProjectManagerWeb.src.Services;

public interface IGitCommandRunner
{
    Task<ComandoResultado> RunAsync(IReadOnlyList<string> args, string? sshKey = null);
}

public sealed record ComandoResultado(string Output, string Error, int ExitCode);
