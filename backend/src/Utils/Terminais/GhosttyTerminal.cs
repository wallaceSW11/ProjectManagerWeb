using System.Diagnostics;

namespace ProjectManagerWeb.src.Utils.Terminais;

public class GhosttyTerminal : ITerminalEmulator
{
    public void Executar(string command, string shell, string? perfilTerminal = null, string? workingDirectory = null, string? complementoTerminal = null)
    {
        var psi = new ProcessStartInfo
        {
            FileName = "ghostty",
            UseShellExecute = false
        };

        ScriptTerminalPosix.AdicionarComplemento(psi, complementoTerminal);
        psi.ArgumentList.Add("-e");
        ScriptTerminalPosix.AdicionarShell(psi, shell, command, workingDirectory);

        using var processo = Process.Start(psi);
        processo?.WaitForExit(200);
    }

    public List<string> ObterPerfis()
    {
        return [];
    }
}
