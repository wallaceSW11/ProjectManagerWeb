using System.Text;
using System.Text.RegularExpressions;
using ProjectManagerWeb.src.DTOs;
using ProjectManagerWeb.src.Utils;

namespace ProjectManagerWeb.src.Services;

public class CloneService
{
    private readonly RepositorioJsonService _repositorioJson;
    private readonly IGitCommandRunner _gitRunner;

    public CloneService(RepositorioJsonService repositorioJson, IGitCommandRunner gitRunner)
    {
        if (!Directory.Exists(PathHelper.BancoPath))
            Directory.CreateDirectory(PathHelper.BancoPath);

        _repositorioJson = repositorioJson;
        _gitRunner = gitRunner;
    }

    public async Task<(bool Existe, string? Erro)> VerificarBranchExisteAsync(string url, string branch, string? caminhoChaveSSH = null)
    {
        var resultado = await _gitRunner.RunAsync($"git ls-remote --heads \"{url}\" \"{branch}\"", caminhoChaveSSH);

        if (resultado.ExitCode != 0)
        {
            var erro = string.IsNullOrWhiteSpace(resultado.Error)
                ? "Falha ao consultar repositório remoto"
                : resultado.Error.Trim();
            return (false, erro);
        }

        return (!string.IsNullOrWhiteSpace(resultado.Output), null);
    }

    public async Task<string> DetectarBranchPrincipalAsync(string url, string? caminhoChaveSSH = null)
    {
        var resultado = await _gitRunner.RunAsync($"git ls-remote --symref \"{url}\" HEAD", caminhoChaveSSH);

        if (resultado.ExitCode != 0) return string.Empty;

        var linha = resultado.Output
            .Split('\n')
            .FirstOrDefault(l => l.StartsWith("ref: refs/heads/"));

        if (linha is null) return string.Empty;

        return linha.Replace("ref: refs/heads/", "").Split('\t')[0].Trim();
    }

    public async Task<bool> Clonar(CloneRequestDTO clone)
    {
        var nomePasta = $"{clone.Codigo}_{clone.Descricao.Replace(" ", "_")}";
        var diretorioCompleto = Path.Combine(clone.DiretorioRaiz, nomePasta);

        if (!Directory.Exists(diretorioCompleto))
            Directory.CreateDirectory(diretorioCompleto);

        var gitPrincipal = await _repositorioJson.GetByIdAsync(clone.RepositorioId);

        if (gitPrincipal is null)
            return false;

        var branchPrincipal = string.Empty;
        if (!EhBranchBase(clone.Branch))
        {
            var (existe, erro) = await VerificarBranchExisteAsync(gitPrincipal.Url!, clone.Branch, gitPrincipal.CaminhoChaveSSH);
            if (!existe)
            {
                var mensagem = erro is not null
                    ? $"Branch '{clone.Branch}' não encontrada no remote. {erro}"
                    : $"Branch '{clone.Branch}' não encontrada no remote.";
                throw new Exception(mensagem);
            }

            branchPrincipal = await DetectarBranchPrincipalAsync(gitPrincipal.Url!, gitPrincipal.CaminhoChaveSSH);
            if (string.IsNullOrWhiteSpace(branchPrincipal) && !string.IsNullOrWhiteSpace(gitPrincipal.BranchBase))
                branchPrincipal = gitPrincipal.BranchBase.Trim();
        }

        var tokenExport = string.IsNullOrEmpty(gitPrincipal.GitHubToken)
            ? string.Empty
            : $"export GH_TOKEN=\"{gitPrincipal.GitHubToken}\"; ";

        var sshExport = string.IsNullOrEmpty(gitPrincipal.CaminhoChaveSSH)
            ? string.Empty
            : $"export GIT_SSH_COMMAND=\"ssh -i {gitPrincipal.CaminhoChaveSSH}\"; ";

        var extrasPrincipal = ObterBranchesExtras(gitPrincipal.BranchBase, gitPrincipal.BranchesAdicionais);
        var scriptPrincipal = tokenExport + sshExport + MontarScript(diretorioCompleto, gitPrincipal.Url!, gitPrincipal.Nome, clone, branchPrincipal, extrasPrincipal, gitPrincipal.ComandoAposClone);
        ShellExecute.ExecutarComando(scriptPrincipal, githubToken: gitPrincipal.GitHubToken);

        if (clone.BaixarAgregados && gitPrincipal.Agregados is not null)
        {
            foreach (var identificadorAgregado in gitPrincipal.Agregados)
            {
                var agregado = await _repositorioJson.GetByIdAsync(identificadorAgregado);
                if (agregado is null) continue;

                var tokenExportAgregado = string.IsNullOrEmpty(agregado.GitHubToken)
                    ? string.Empty
                    : $"export GH_TOKEN=\"{agregado.GitHubToken}\"; ";

                var sshExportAgregado = string.IsNullOrEmpty(agregado.CaminhoChaveSSH)
                    ? string.Empty
                    : $"export GIT_SSH_COMMAND=\"ssh -i {agregado.CaminhoChaveSSH}\"; ";

                var branchPrincipalAgregado = string.Empty;
                var branchNaoBaseAgregado = string.Empty;
                var branchBaseAgregado = string.Empty;

                if (!EhBranchBase(clone.Branch))
                {
                    var (existeNoAgregado, _) = await VerificarBranchExisteAsync(agregado.Url!, clone.Branch, agregado.CaminhoChaveSSH);
                    var principalAgregado = await DetectarBranchPrincipalAsync(agregado.Url!, agregado.CaminhoChaveSSH);
                    if (string.IsNullOrWhiteSpace(principalAgregado) && !string.IsNullOrWhiteSpace(agregado.BranchBase))
                        principalAgregado = agregado.BranchBase.Trim();

                    branchPrincipalAgregado = existeNoAgregado ? principalAgregado : string.Empty;
                    branchNaoBaseAgregado = existeNoAgregado ? clone.Branch : string.Empty;
                    branchBaseAgregado = existeNoAgregado ? string.Empty : principalAgregado;
                }

                var cloneAgregado = !string.IsNullOrEmpty(branchNaoBaseAgregado)
                    ? clone with { Branch = branchNaoBaseAgregado }
                    : !string.IsNullOrEmpty(branchBaseAgregado)
                        ? clone with { Branch = branchBaseAgregado, CriarBranchRemoto = false }
                        : clone;

                var extrasAgregado = ObterBranchesExtras(agregado.BranchBase, agregado.BranchesAdicionais);
                var scriptAgregado = tokenExportAgregado + sshExportAgregado + MontarScript(diretorioCompleto, agregado.Url!, agregado.Nome, cloneAgregado, branchPrincipalAgregado, extrasAgregado, agregado.ComandoAposClone);
                ShellExecute.ExecutarComando(scriptAgregado, githubToken: agregado.GitHubToken);
            }
        }

        return true;
    }

    internal static string MontarScript(string diretorioCompleto, string url, string nomeRepo, CloneRequestDTO clone, string branchPrincipal = "", List<string>? branchesAdicionais = null, string? comandoAposClone = null)
    {
        var ehNaoBase = !string.IsNullOrEmpty(branchPrincipal);
        var branchParaClone = ehNaoBase ? branchPrincipal : clone.Branch;
        var filter = clone.HistoricoCompleto ? string.Empty : "--filter=blob:none --single-branch ";

        StringBuilder script = new();

        script
            .Append($"cd \"{diretorioCompleto}\"; ")
            .Append($"git clone {filter}--branch {branchParaClone} \"{url}\"; ")
            .Append($"cd \"{nomeRepo}\"; ");

        if (ehNaoBase && !string.IsNullOrEmpty(clone.Branch))
        {
            script.Append($"git fetch origin {clone.Branch}; ");
            script.Append($"git checkout -b {clone.Branch} FETCH_HEAD; ");
        }

        if (clone.CriarBranchRemoto)
        {
            var nomeBranchRemoto = clone.Tipo == "nenhum" ? clone.Codigo : $"{clone.Tipo}/{clone.Codigo}";
            script.Append($"git checkout -b {nomeBranchRemoto};");
        }

        if (branchesAdicionais is not null)
            foreach (var extra in branchesAdicionais
                .Where(b => !string.IsNullOrWhiteSpace(b) && EhRefGitSegura(b.Trim()) && b != clone.Branch && b != branchParaClone)
                .Distinct())
            {
                if (!clone.HistoricoCompleto)
                    script.Append($"git fetch origin refs/heads/{extra}:refs/remotes/origin/{extra}; ");
                script.Append($"git branch {extra} origin/{extra}; ");
            }

        if (!string.IsNullOrWhiteSpace(comandoAposClone))
            script.Append($"{comandoAposClone.Trim()}; ");

        return script.ToString();
    }

    internal static List<string> ObterBranchesExtras(string? branchBase, List<string>? branchesAdicionais)
    {
        var extras = new List<string>();
        if (!string.IsNullOrWhiteSpace(branchBase) && EhRefGitSegura(branchBase.Trim())) extras.Add(branchBase.Trim());
        if (branchesAdicionais is not null)
            extras.AddRange(branchesAdicionais
                .Where(b => !string.IsNullOrWhiteSpace(b) && EhRefGitSegura(b.Trim()))
                .Select(b => b.Trim()));
        return extras.Distinct().ToList();
    }

    internal static bool EhRefGitSegura(string branch) =>
        !branch.StartsWith('-')
        && !branch.Contains("..")
        && Regex.IsMatch(branch, @"^[A-Za-z0-9._/\-]+$");

    internal static bool EhBranchBase(string branch) =>
        branch is "develop" or "dev" or "main" or "master";
}
