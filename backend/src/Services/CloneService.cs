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
        var urlLimpa = url.Trim();
        var branchLimpa = branch.Trim();

        if (!EhUrlGitSegura(urlLimpa))
            return (false, "URL de repositório inválida");

        if (!EhRefGitSegura(branchLimpa))
            return (false, "Nome de branch inválido");

        if (!EhCaminhoChaveSSHSeguro(caminhoChaveSSH))
            return (false, "Caminho de chave SSH inválido");

        var resultado = await _gitRunner.RunAsync(["ls-remote", "--heads", "--", urlLimpa, branchLimpa], caminhoChaveSSH);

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
        var urlLimpa = url.Trim();
        if (!EhUrlGitSegura(urlLimpa) || !EhCaminhoChaveSSHSeguro(caminhoChaveSSH))
            return string.Empty;

        var resultado = await _gitRunner.RunAsync(["ls-remote", "--symref", "--", urlLimpa, "HEAD"], caminhoChaveSSH);

        if (resultado.ExitCode != 0) return string.Empty;

        var linha = resultado.Output
            .Split('\n')
            .FirstOrDefault(l => l.StartsWith("ref: refs/heads/"));

        if (linha is null) return string.Empty;

        var branch = linha.Replace("ref: refs/heads/", "").Split('\t')[0].Trim();
        return EhRefGitSegura(branch) ? branch : string.Empty;
    }

    public async Task<bool> Clonar(CloneRequestDTO clone)
    {
        var diretorioCompleto = MontarDiretorioClone(clone.DiretorioRaiz, clone.Codigo, clone.Descricao);

        if (!Directory.Exists(diretorioCompleto))
            Directory.CreateDirectory(diretorioCompleto);

        var gitPrincipal = await _repositorioJson.GetByIdAsync(clone.RepositorioId);

        if (gitPrincipal is null)
            return false;

        if (!EhUrlGitSegura(gitPrincipal.Url ?? string.Empty))
            throw new Exception("URL de repositório inválida.");

        if (!EhCaminhoChaveSSHSeguro(gitPrincipal.CaminhoChaveSSH))
            throw new Exception("Caminho de chave SSH inválido.");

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

        var sshExport = MontarExportSsh(gitPrincipal.CaminhoChaveSSH);

        var extrasPrincipal = ObterBranchesExtras(gitPrincipal.BranchBase, gitPrincipal.BranchesAdicionais);
        var scriptPrincipal = sshExport + MontarScript(diretorioCompleto, gitPrincipal.Url!, gitPrincipal.Nome, cloneNormalizado, branchPrincipal, extrasPrincipal, gitPrincipal.ComandoAposClone, branchOrigemExisteNoRemoto);
        ShellExecute.ExecutarComando(scriptPrincipal, githubToken: gitPrincipal.GitHubToken);

        if (clone.BaixarAgregados && gitPrincipal.Agregados is not null)
        {
            foreach (var identificadorAgregado in gitPrincipal.Agregados)
            {
                var agregado = await _repositorioJson.GetByIdAsync(identificadorAgregado);
                if (agregado is null) continue;

                if (!EhUrlGitSegura(agregado.Url ?? string.Empty) || !EhCaminhoChaveSSHSeguro(agregado.CaminhoChaveSSH))
                    continue;

                var sshExportAgregado = MontarExportSsh(agregado.CaminhoChaveSSH);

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
                var scriptAgregado = sshExportAgregado + MontarScript(diretorioCompleto, agregado.Url!, agregado.Nome, cloneAgregado, branchPrincipalAgregado, extrasAgregado, agregado.ComandoAposClone, branchOrigemExisteNoAgregado);
                ShellExecute.ExecutarComando(scriptAgregado, githubToken: agregado.GitHubToken);
            }
        }

        return true;
    }

    private static string MontarExportSsh(string? caminhoChaveSSH)
    {
        if (string.IsNullOrEmpty(caminhoChaveSSH)) return string.Empty;

        var valor = $"ssh -i {GitCommandRunner.EscaparPosix(caminhoChaveSSH)}";
        return $"export GIT_SSH_COMMAND={ShellExecute.EscaparValorShell(valor)}; ";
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
            .Append($"cd {ShellExecute.EscaparValorShell(diretorioCompleto)}; ")
            .Append($"git clone {filter}--branch {branchParaClone} -- {ShellExecute.EscaparValorShell(url)}; ")
            .Append($"cd {ShellExecute.EscaparValorShell(nomeRepo)}; ");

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

    internal static string MontarDiretorioClone(string diretorioRaiz, string codigo, string descricao)
    {
        if (string.IsNullOrWhiteSpace(diretorioRaiz) || string.IsNullOrWhiteSpace(codigo) || string.IsNullOrWhiteSpace(descricao))
            throw new ArgumentException("Diretório raiz, código e descrição são obrigatórios.");

        if (ContemSeparadorOuTraversal(codigo) || ContemSeparadorOuTraversal(descricao))
            throw new ArgumentException("Código ou descrição contém caracteres de caminho inválidos.");

        var raizCompleta = Path.GetFullPath(diretorioRaiz);
        var raizComSeparador = raizCompleta.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar) + Path.DirectorySeparatorChar;
        var nomePasta = $"{codigo.Trim()}_{descricao.Trim().Replace(" ", "_")}";
        var destinoCompleto = Path.GetFullPath(Path.Combine(raizCompleta, nomePasta));
        var comparacao = OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;

        if (!destinoCompleto.StartsWith(raizComSeparador, comparacao))
            throw new ArgumentException("Caminho de destino inválido.");

        return destinoCompleto;
    }

    private static bool ContemSeparadorOuTraversal(string valor) =>
        valor.IndexOfAny(['/', '\\', '\0', '\r', '\n']) >= 0
        || valor.Contains("..");

    internal static bool EhUrlGitSegura(string url)
    {
        if (string.IsNullOrWhiteSpace(url) || url.IndexOfAny(['\0', '\r', '\n']) >= 0) return false;

        var limpa = url.Trim();
        if (limpa.StartsWith('-')) return false;

        var esquemaHttpOuSsh = limpa.StartsWith("https://", StringComparison.OrdinalIgnoreCase)
            || limpa.StartsWith("http://", StringComparison.OrdinalIgnoreCase)
            || limpa.StartsWith("ssh://", StringComparison.OrdinalIgnoreCase)
            || limpa.StartsWith("git://", StringComparison.OrdinalIgnoreCase);

        if (esquemaHttpOuSsh) return Uri.TryCreate(limpa, UriKind.Absolute, out _);

        return Regex.IsMatch(limpa, @"\A[A-Za-z0-9._-]+@[A-Za-z0-9._-]+:[A-Za-z0-9._/\-]+\z");
    }

    internal static bool EhCaminhoChaveSSHSeguro(string? caminho)
    {
        if (string.IsNullOrEmpty(caminho)) return true;

        return !caminho.StartsWith('-')
            && caminho.IndexOfAny(['\0', '\r', '\n', '"', '\'', '`', '$', ';', '&', '|', '<', '>']) < 0;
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
