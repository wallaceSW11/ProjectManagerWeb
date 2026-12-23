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
        var branchOrigemExisteNoRemoto = true;
        var branchLimpa = clone.Branch.Trim();
        var cloneNormalizado = clone with { Branch = branchLimpa };
        if (!EhBranchBase(branchLimpa))
        {
            if (!EhRefGitSegura(branchLimpa))
                throw new Exception($"Nome de branch inválido: '{clone.Branch}'.");

            var (existe, erro) = await VerificarBranchExisteAsync(gitPrincipal.Url!, branchLimpa, gitPrincipal.CaminhoChaveSSH);
            branchOrigemExisteNoRemoto = existe;

            if (!existe && !clone.CriarBranchRemoto)
            {
                var mensagem = erro is not null
                    ? $"Branch '{clone.Branch}' não encontrada no remote. {erro}"
                    : $"Branch '{clone.Branch}' não encontrada no remote.";
                throw new Exception(mensagem);
            }

            branchPrincipal = await ResolverBranchPrincipalAsync(gitPrincipal);
            if (!existe && string.IsNullOrWhiteSpace(branchPrincipal))
                throw new Exception($"Não foi possível detectar a branch principal do repositório para criar a branch '{clone.Branch}'.");
        }

        var tokenExport = string.IsNullOrEmpty(gitPrincipal.GitHubToken)
            ? string.Empty
            : $"export GH_TOKEN=\"{gitPrincipal.GitHubToken}\"; ";

        var sshExport = string.IsNullOrEmpty(gitPrincipal.CaminhoChaveSSH)
            ? string.Empty
            : $"export GIT_SSH_COMMAND=\"ssh -i {gitPrincipal.CaminhoChaveSSH}\"; ";

        var extrasPrincipal = ObterBranchesExtras(gitPrincipal.BranchBase, gitPrincipal.BranchesAdicionais);
        var scriptPrincipal = tokenExport + sshExport + MontarScript(diretorioCompleto, gitPrincipal.Url!, gitPrincipal.Nome, cloneNormalizado, branchPrincipal, extrasPrincipal, gitPrincipal.ComandoAposClone, branchOrigemExisteNoRemoto);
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
                var branchOrigemExisteNoAgregado = true;
                var cloneAgregado = cloneNormalizado;

                if (!EhBranchBase(branchLimpa))
                {
                    var (existeNoAgregado, _) = await VerificarBranchExisteAsync(agregado.Url!, branchLimpa, agregado.CaminhoChaveSSH);
                    var principalAgregado = await ResolverBranchPrincipalAsync(agregado);

                    if (!existeNoAgregado && string.IsNullOrWhiteSpace(principalAgregado))
                        continue;

                    branchPrincipalAgregado = existeNoAgregado || clone.CriarBranchRemoto
                        ? principalAgregado
                        : string.Empty;
                    branchOrigemExisteNoAgregado = existeNoAgregado;

                    if (!existeNoAgregado && !clone.CriarBranchRemoto)
                        cloneAgregado = cloneNormalizado with { Branch = principalAgregado, CriarBranchRemoto = false };
                }

                var extrasAgregado = ObterBranchesExtras(agregado.BranchBase, agregado.BranchesAdicionais);
                var scriptAgregado = tokenExportAgregado + sshExportAgregado + MontarScript(diretorioCompleto, agregado.Url!, agregado.Nome, cloneAgregado, branchPrincipalAgregado, extrasAgregado, agregado.ComandoAposClone, branchOrigemExisteNoAgregado);
                ShellExecute.ExecutarComando(scriptAgregado, githubToken: agregado.GitHubToken);
            }
        }

        return true;
    }

    private static readonly HashSet<string> TiposBranchPermitidos = new(StringComparer.OrdinalIgnoreCase)
    {
        "nenhum",
        "feature",
        "bugfix",
        "hotfix"
    };

    private async Task<string> ResolverBranchPrincipalAsync(RepositorioRequestDTO repo)
    {
        var branchPrincipal = await DetectarBranchPrincipalAsync(repo.Url!, repo.CaminhoChaveSSH);
        var candidata = string.IsNullOrWhiteSpace(branchPrincipal)
            ? repo.BranchBase?.Trim() ?? string.Empty
            : branchPrincipal.Trim();
        return EhRefGitSegura(candidata) ? candidata : string.Empty;
    }

    internal static string MontarScript(string diretorioCompleto, string url, string nomeRepo, CloneRequestDTO clone, string branchPrincipal = "", List<string>? branchesAdicionais = null, string? comandoAposClone = null, bool branchOrigemExisteNoRemoto = true)
    {
        var branchLimpa = clone.Branch.Trim();
        var ehNaoBase = !string.IsNullOrEmpty(branchPrincipal);
        var branchParaClone = ehNaoBase ? branchPrincipal : branchLimpa;
        var filter = clone.HistoricoCompleto ? string.Empty : "--filter=blob:none --single-branch ";

        StringBuilder script = new();

        script
            .Append($"cd \"{diretorioCompleto}\"; ")
            .Append($"git clone {filter}--branch {branchParaClone} \"{url}\"; ")
            .Append($"cd \"{nomeRepo}\"; ");

        if (ehNaoBase && branchOrigemExisteNoRemoto && !string.IsNullOrEmpty(branchLimpa))
        {
            script.Append($"git fetch origin {branchLimpa}; ");
            script.Append($"git checkout -b {branchLimpa} FETCH_HEAD; ");
        }

        if (clone.CriarBranchRemoto)
        {
            var tipoNormalizado = clone.Tipo.Trim().ToLowerInvariant();
            if (!TiposBranchPermitidos.Contains(tipoNormalizado))
                throw new ArgumentException($"Tipo de branch inválido: '{clone.Tipo}'.");

            var usarBranchInformada = ehNaoBase && !branchOrigemExisteNoRemoto && !string.IsNullOrWhiteSpace(branchLimpa);
            var nomeBase = usarBranchInformada ? branchLimpa : clone.Codigo.Trim();
            if (!EhRefGitSegura(nomeBase))
                throw new ArgumentException($"Nome de branch inválido: '{nomeBase}'.");

            var nomeBranchRemoto = tipoNormalizado == "nenhum" || nomeBase.StartsWith($"{tipoNormalizado}/", StringComparison.OrdinalIgnoreCase)
                ? nomeBase
                : $"{tipoNormalizado}/{nomeBase}";

            script.Append($"git checkout -b {nomeBranchRemoto}; ");
        }

        if (branchesAdicionais is not null)
            foreach (var extra in branchesAdicionais
                .Select(b => b?.Trim() ?? string.Empty)
                .Where(b => !string.IsNullOrWhiteSpace(b) && EhRefGitSegura(b) && b != branchLimpa && b != branchParaClone)
                .Distinct())
            {
                if (!clone.HistoricoCompleto)
                {
                    script.Append($"git remote set-branches --add origin {extra}; ");
                    script.Append($"git fetch origin refs/heads/{extra}:refs/remotes/origin/{extra}; ");
                }
                script.Append($"git branch --track {extra} origin/{extra}; ");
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
        !string.IsNullOrWhiteSpace(branch)
        && !branch.StartsWith('-')
        && !branch.StartsWith('/')
        && !branch.EndsWith('/')
        && !branch.Contains("..")
        && !branch.Contains("//")
        && !branch.EndsWith(".lock", StringComparison.OrdinalIgnoreCase)
        && Regex.IsMatch(branch, @"\A[A-Za-z0-9._/\-]+\z");

    internal static bool EhBranchBase(string branch) =>
        branch is "develop" or "dev" or "main" or "master";
}
