using System.Diagnostics;
using System.Text;
using System.Text.Json;
using ProjectManagerWeb.src.DTOs;
using ProjectManagerWeb.src.Utils;
using ProjectManagerWeb.src.Enuns;

namespace ProjectManagerWeb.src.Services;

public class ComandoService(RepositorioJsonService repositorioJsonService, IIDEJsonService ideJsonService, IShellExecutor shellExecutor)
{
    private const int LimiteRegistrosHistorico = 2000;
    private static readonly TimeSpan TimeoutComandoGit = TimeSpan.FromSeconds(30);

    public async Task<bool> ExecutarComando(PastaRequestDTO pasta)
    {
        var repositorio = await repositorioJsonService.GetByIdAsync(pasta.RepositorioId) ?? throw new Exception("Repositório não encontrado");
        var comandos = new List<(string Comando, string? Perfil, string? Complemento, bool SemInterface, string? GitHubToken)>();

        foreach (var projeto in pasta.Projetos)
            await AdicionarComandosProjetoAsync(pasta.Diretorio, repositorio, projeto, comandos);

        try
        {
            for (var i = 0; i < comandos.Count; i++)
            {
                var c = comandos[i];
                shellExecutor.ExecutarComando(c.Comando, c.Perfil, c.GitHubToken, c.Complemento, c.SemInterface);

                if (i < comandos.Count - 1)
                    await Task.Delay(150);
            }
        }
        catch
        {
            return false;
        }
        finally
        {
            comandos.Clear();
        }

        return true;
    }

    private async Task AdicionarComandosProjetoAsync(
        string diretorioRaizPasta,
        RepositorioRequestDTO repositorioPrincipal,
        ProjetoDisponivelDTO projeto,
        List<(string Comando, string? Perfil, string? Complemento, bool SemInterface, string? GitHubToken)> comandos)
    {
        var ehAgregado = projeto.IdentificadorRepositorioAgregado is not null;
        var repositorioAlvo = ehAgregado
            ? await repositorioJsonService.GetByIdAsync(projeto.IdentificadorRepositorioAgregado!.Value)
                ?? throw new Exception($"Repositório agregado não encontrado com o identificador {projeto.IdentificadorRepositorioAgregado}")
            : repositorioPrincipal;

        var mensagemErro = ehAgregado
            ? $"projeto agregado não encontrado com o identificador {projeto.Identificador}"
            : $"projeto não encontrado com o identificador {projeto.Identificador}";

        var projetoCadastrado = repositorioAlvo.Projetos.FirstOrDefault(p => p.Identificador.Equals(projeto.Identificador))
            ?? throw new Exception(mensagemErro);

        var diretorioRepo = Path.Combine(diretorioRaizPasta, repositorioAlvo.Nome);
        var pathProjeto = Path.Combine(diretorioRepo, projetoCadastrado.Subdiretorio ?? "");

        foreach (var comando in projeto.Comandos.OrderBy(ObterOrdemComando))
        {
            if (comando == ETipoComando.INICIAR)
            {
                var precisaInstalar = !string.IsNullOrEmpty(projetoCadastrado.Comandos.Instalar)
                    && !Directory.Exists(Path.Combine(pathProjeto, "node_modules"));
                var comandoIniciar = precisaInstalar
                    ? $"cd \"{pathProjeto}\"; {projetoCadastrado.Comandos.Instalar}; {projetoCadastrado.Comandos.Iniciar};"
                    : $"cd \"{pathProjeto}\"; {projetoCadastrado.Comandos.Iniciar}; ";
                comandos.Add((comandoIniciar, projetoCadastrado.PerfilTerminal, projetoCadastrado.ComplementoTerminal, false, repositorioAlvo.GitHubToken));
                continue;
            }

            if (comando == ETipoComando.INSTALAR)
            {
                comandos.Add(($"cd \"{pathProjeto}\"; {projetoCadastrado.Comandos.Instalar}; ", projetoCadastrado.PerfilTerminal, projetoCadastrado.ComplementoTerminal, false, repositorioAlvo.GitHubToken));
                continue;
            }

            if (comando == ETipoComando.BUILDAR)
            {
                comandos.Add(($"cd \"{pathProjeto}\"; {projetoCadastrado.Comandos.Buildar}; ", projetoCadastrado.PerfilTerminal, projetoCadastrado.ComplementoTerminal, false, repositorioAlvo.GitHubToken));
                continue;
            }

            if (comando == ETipoComando.ABRIR_NA_IDE && projetoCadastrado.Comandos.IDEIdentificador != null)
            {
                var ide = await ideJsonService.GetByIdAsync(projetoCadastrado.Comandos.IDEIdentificador.Value);
                if (ide is null) continue;

                var alvoJaIncluido = ide.ComandoParaExecutar.TrimEnd().EndsWith('.');
                var texto = alvoJaIncluido
                    ? ide.ComandoParaExecutar.TrimEnd()
                    : $"{ide.ComandoParaExecutar} .";

                if (ide.AceitaPerfilPersonalizado && !string.IsNullOrEmpty(projetoCadastrado.PerfilVSCode))
                    texto = alvoJaIncluido
                        ? $"{ide.ComandoParaExecutar.TrimEnd()} --profile \"{projetoCadastrado.PerfilVSCode}\""
                        : $"{ide.ComandoParaExecutar} --profile \"{projetoCadastrado.PerfilVSCode}\" .";

                comandos.Add(($"cd \"{pathProjeto}\"; {texto};", null, null, true, repositorioAlvo.GitHubToken));
            }
        }
    }

    private static int ObterOrdemComando(ETipoComando comando) => comando switch
    {
        ETipoComando.INSTALAR => 0,
        ETipoComando.INICIAR => 1,
        ETipoComando.BUILDAR => 2,
        ETipoComando.ABRIR_NA_IDE => 3,
        _ => 99
    };

    public void AbrirDiretorio(string diretorio) =>
        shellExecutor.AbrirDiretorio(diretorio);

    public void AbrirHistoricoComandos() =>
        shellExecutor.AbrirArquivo(ShellExecute.CaminhoLog);

    public List<HistoricoComandoResponseDTO> ObterHistoricoComandos()
    {
        if (!File.Exists(ShellExecute.CaminhoLog))
            return [];

        var janela = new Queue<HistoricoComandoResponseDTO>(LimiteRegistrosHistorico);

        using var fluxo = new FileStream(ShellExecute.CaminhoLog, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
        using var leitor = new StreamReader(fluxo, Encoding.UTF8);

        while (leitor.ReadLine() is { } linha)
        {
            if (string.IsNullOrWhiteSpace(linha))
                continue;

            var registro = ParsearLinhaHistorico(linha);

            if (janela.Count >= LimiteRegistrosHistorico)
                janela.Dequeue();

            janela.Enqueue(registro);
        }

        var registros = janela.ToList();
        registros.Reverse();
        return registros;
    }

    private static HistoricoComandoResponseDTO ParsearLinhaHistorico(string linha)
    {
        var linhaMascarada = ShellExecute.MascararSegredos(linha);

        if (!linhaMascarada.StartsWith('['))
            return new HistoricoComandoResponseDTO(string.Empty, string.Empty, linhaMascarada, linhaMascarada);

        var indiceFechaColchete = linhaMascarada.IndexOf(']');
        if (indiceFechaColchete <= 1)
            return new HistoricoComandoResponseDTO(string.Empty, string.Empty, linhaMascarada, linhaMascarada);

        var indiceSeparador = linhaMascarada.IndexOf(" - ", indiceFechaColchete + 1, StringComparison.Ordinal);
        if (indiceSeparador < 0)
            return new HistoricoComandoResponseDTO(string.Empty, string.Empty, linhaMascarada, linhaMascarada);

        var data = linhaMascarada[1..indiceFechaColchete].Trim();
        var status = linhaMascarada[(indiceFechaColchete + 1)..indiceSeparador].Trim();
        var descricao = linhaMascarada[(indiceSeparador + 3)..].Trim();

        if (string.IsNullOrEmpty(status))
            return new HistoricoComandoResponseDTO(string.Empty, string.Empty, linhaMascarada, linhaMascarada);

        return new HistoricoComandoResponseDTO(data, status, descricao, linhaMascarada);
    }

    public bool ExecutarComandoAvulso(string comando, string? perfilTerminal = null, string? githubToken = null, string? complementoTerminal = null)
    {
        try
        {
            shellExecutor.ExecutarComando(comando, perfilTerminal, githubToken, complementoTerminal);
        }
        catch
        {
            return false;
        }

        return true;
    }

    public async Task<bool> ExecutarComandoMenu(MenuRequestDTO menu)
    {
        var repositorio = await repositorioJsonService.GetByIdAsync(menu.RepositorioId) ?? throw new KeyNotFoundException("Repositório não encontrado");
        var menuRepositorio = repositorio.Menus?.FirstOrDefault(m => m.Identificador == menu.ComandoId) ?? throw new KeyNotFoundException("Comando não encontrado");

        menuRepositorio.Arquivos?.ForEach(a =>
        {
            try
            {
                var nomeArquivo = Path.GetFileName(a.Arquivo);

                var destinoRelativo = a.Destino?.TrimStart('\\', '/');

                if (!string.IsNullOrEmpty(destinoRelativo) && Path.IsPathRooted(destinoRelativo))
                {
                    ShellExecute.LogComando($"File.Copy \"{a.Arquivo}\" -> \"{a.Destino}\"", "ERRO: destino absoluto não permitido");
                    return;
                }

                var caminhoComDestino = string.IsNullOrEmpty(destinoRelativo)
                    ? string.Empty
                    : Path.Combine(menu.Diretorio, destinoRelativo);

                var destinoEhPastaExistente = !string.IsNullOrEmpty(caminhoComDestino)
                    && Directory.Exists(caminhoComDestino);

                var destinoTemNomeArquivo = !string.IsNullOrEmpty(destinoRelativo)
                    && !destinoEhPastaExistente
                    && Path.GetFileName(destinoRelativo).IndexOf('.') >= 0;

                var caminhoArquivoDestino = destinoTemNomeArquivo
                    ? caminhoComDestino
                    : Path.Combine(menu.Diretorio, destinoRelativo ?? "", nomeArquivo);

                if (!CaminhoDentroDoDiretorio(menu.Diretorio, caminhoArquivoDestino))
                {
                    ShellExecute.LogComando($"File.Copy \"{a.Arquivo}\" -> \"{a.Destino}\"", "ERRO: destino fora do diretório permitido");
                    return;
                }

                var diretorioDestino = Path.GetDirectoryName(caminhoArquivoDestino)!;

                if (!Directory.Exists(diretorioDestino))
                    Directory.CreateDirectory(diretorioDestino);

                File.Copy(a.Arquivo, caminhoArquivoDestino, overwrite: true);

                ShellExecute.LogComando($"File.Copy \"{a.Arquivo}\" -> \"{caminhoArquivoDestino}\"", "OK");

                if (a.IgnorarGit)
                    AplicarSkipWorktree(caminhoArquivoDestino);
            }
            catch (Exception ex)
            {
                ShellExecute.LogComando($"File.Copy \"{a.Arquivo}\" -> ...", $"ERRO: {ex.Message}");
            }
        });

        menuRepositorio.Pastas?.ForEach(p =>
        {
            try
            {
                var nomePastaOrigem = Path.GetFileName(p.Origem.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar));
                var caminhoDestinoCompleto = string.IsNullOrEmpty(p.Destino)
              ? Path.Combine(menu.Diretorio, nomePastaOrigem)
              : Path.Combine(menu.Diretorio, p.Destino);

                CopiarDiretorioRecursivo(p.Origem, caminhoDestinoCompleto);
                ShellExecute.LogComando($"CopyDir \"{p.Origem}\" -> \"{caminhoDestinoCompleto}\"", "OK");
            }
            catch (Exception ex)
            {
                ShellExecute.LogComando($"CopyDir \"{p.Origem}\" -> ...", $"ERRO: {ex.Message}");
            }
        });

        menuRepositorio.Comandos?.ForEach(c =>
        {
            try
            {
                shellExecutor.ExecutarComando($"cd \"{menu.Diretorio}\"; {c}", githubToken: repositorio.GitHubToken);
                ShellExecute.LogComando(c, "OK");
            }
            catch (Exception ex)
            {
                ShellExecute.LogComando(c, $"ERRO: {ex.Message}");
            }
        });

        return true;
    }

    private static void CopiarDiretorioRecursivo(string origem, string destino)
    {
        Directory.CreateDirectory(destino);

        foreach (var arquivo in Directory.GetFiles(origem))
            File.Copy(arquivo, Path.Combine(destino, Path.GetFileName(arquivo)), true);

        foreach (var subDir in Directory.GetDirectories(origem))
            CopiarDiretorioRecursivo(subDir, Path.Combine(destino, Path.GetFileName(subDir)));
    }

    private static bool CaminhoDentroDoDiretorio(string diretorioBase, string caminhoAlvo)
    {
        var baseCompleto = Path.GetFullPath(diretorioBase)
            .TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar) + Path.DirectorySeparatorChar;
        var alvoCompleto = Path.GetFullPath(caminhoAlvo);
        var comparacao = OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;

        return alvoCompleto.StartsWith(baseCompleto, comparacao);
    }

    private sealed record ResultadoGit(bool Iniciado, int ExitCode, string Saida, string Erro);

    private static ResultadoGit ExecutarGit(params string[] argumentos)
    {
        var inicio = new ProcessStartInfo
        {
            FileName = "git",
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            StandardOutputEncoding = Encoding.UTF8,
            StandardErrorEncoding = Encoding.UTF8,
            UseShellExecute = false,
            CreateNoWindow = true
        };

        inicio.ArgumentList.Add("-c");
        inicio.ArgumentList.Add("core.quotepath=false");

        foreach (var argumento in argumentos)
            inicio.ArgumentList.Add(argumento);

        using var processo = Process.Start(inicio);
        if (processo is null)
            return new ResultadoGit(false, -1, string.Empty, "Não foi possível iniciar o processo git");

        var saida = new StringBuilder();
        var erro = new StringBuilder();

        processo.OutputDataReceived += (_, e) =>
        {
            if (e.Data is not null)
                saida.AppendLine(e.Data);
        };

        processo.ErrorDataReceived += (_, e) =>
        {
            if (e.Data is not null)
                erro.AppendLine(e.Data);
        };

        processo.BeginOutputReadLine();
        processo.BeginErrorReadLine();

        if (!processo.WaitForExit((int)TimeoutComandoGit.TotalMilliseconds))
        {
            processo.Kill(entireProcessTree: true);
            return new ResultadoGit(false, -1, string.Empty, "Tempo limite excedido ao executar comando git");
        }

        processo.WaitForExit();
        return new ResultadoGit(true, processo.ExitCode, saida.ToString().Trim(), erro.ToString().Trim());
    }

    private static void AplicarSkipWorktree(string caminhoArquivo)
    {
        try
        {
            var diretorioArquivo = Path.GetDirectoryName(caminhoArquivo);
            if (string.IsNullOrEmpty(diretorioArquivo))
            {
                ShellExecute.LogComando($"skip-worktree \"{caminhoArquivo}\"", "ERRO: diretório do arquivo inválido");
                return;
            }

            var resultadoRaiz = ExecutarGit("-C", diretorioArquivo, "rev-parse", "--show-toplevel");
            if (!resultadoRaiz.Iniciado || resultadoRaiz.ExitCode != 0 || string.IsNullOrEmpty(resultadoRaiz.Saida))
            {
                ShellExecute.LogComando(
                    $"git -C \"{diretorioArquivo}\" rev-parse --show-toplevel",
                    $"ERRO ({resultadoRaiz.ExitCode}): {resultadoRaiz.Erro}");
                return;
            }

            var raizGit = resultadoRaiz.Saida;
            var caminhoRelativo = Path.GetRelativePath(raizGit, caminhoArquivo)
                .Replace('\\', '/')
                .TrimEnd('/');

            if (Path.IsPathRooted(caminhoRelativo) || caminhoRelativo == ".." || caminhoRelativo.StartsWith("../", StringComparison.Ordinal))
            {
                ShellExecute.LogComando($"skip-worktree \"{caminhoArquivo}\"", "ERRO: arquivo fora da raiz do repositório git");
                return;
            }

            var resultadoVerifica = ExecutarGit("-C", raizGit, "ls-files", "--", $":(icase,literal){caminhoRelativo}");
            if (!resultadoVerifica.Iniciado || resultadoVerifica.ExitCode != 0)
            {
                ShellExecute.LogComando(
                    $"git -C \"{raizGit}\" ls-files -- \":(icase,literal){caminhoRelativo}\"",
                    $"ERRO ({resultadoVerifica.ExitCode}): {resultadoVerifica.Erro}");
                return;
            }

            if (string.IsNullOrEmpty(resultadoVerifica.Saida))
            {
                ShellExecute.LogComando(
                    $"skip-worktree \"{caminhoRelativo}\" em \"{raizGit}\"",
                    "IGNORADO: arquivo não rastreado pelo git");
                return;
            }

            var caminhosEncontrados = resultadoVerifica.Saida
                .Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

            var caminhoNoIndice = caminhosEncontrados
                .FirstOrDefault(c => string.Equals(c, caminhoRelativo, StringComparison.Ordinal))
                ?? caminhosEncontrados[0];

            var comandoSkip = $"git -C \"{raizGit}\" update-index --skip-worktree -- \"{caminhoNoIndice}\"";
            var resultadoSkip = ExecutarGit("-C", raizGit, "update-index", "--skip-worktree", "--", caminhoNoIndice);

            ShellExecute.LogComando(
                comandoSkip,
                resultadoSkip.Iniciado && resultadoSkip.ExitCode == 0
                    ? "OK"
                    : $"ERRO ({resultadoSkip.ExitCode}): {resultadoSkip.Erro}");
        }
        catch (Exception ex)
        {
            ShellExecute.LogComando($"skip-worktree \"{caminhoArquivo}\"", $"ERRO: {ex.Message}");
        }
    }

    public static List<string> RemoverSkipWorktree(string diretorio)
    {
        var resultados = new List<string>();

        try
        {
            var resultadoRaiz = ExecutarGit("-C", diretorio, "rev-parse", "--show-toplevel");
            if (!resultadoRaiz.Iniciado)
                return [resultadoRaiz.Erro];

            if (resultadoRaiz.ExitCode != 0 || string.IsNullOrEmpty(resultadoRaiz.Saida))
            {
                resultados.Add($"Diretório não é um repositório git: {resultadoRaiz.Erro}");
                return resultados;
            }

            var raizGit = resultadoRaiz.Saida;
            var resultadoListar = ExecutarGit("-C", raizGit, "ls-files", "-v", "-z");
            if (!resultadoListar.Iniciado || resultadoListar.ExitCode != 0)
            {
                resultados.Add($"Erro ao listar arquivos: {resultadoListar.Erro}");
                return resultados;
            }

            var arquivosComSkip = resultadoListar.Saida
                .Split('\0', StringSplitOptions.RemoveEmptyEntries)
                .Where(l => l.StartsWith("S ", StringComparison.Ordinal))
                .Select(l => l[2..])
                .Where(l => !string.IsNullOrEmpty(l))
                .ToList();

            if (arquivosComSkip.Count == 0)
            {
                resultados.Add("Nenhum arquivo com skip-worktree encontrado");
                return resultados;
            }

            foreach (var arquivo in arquivosComSkip)
            {
                var comandoReverter = $"git -C \"{raizGit}\" update-index --no-skip-worktree -- \"{arquivo}\"";
                var resultadoRemover = ExecutarGit("-C", raizGit, "update-index", "--no-skip-worktree", "--", arquivo);

                if (!resultadoRemover.Iniciado)
                {
                    resultados.Add($"{arquivo}: erro ao iniciar processo");
                    ShellExecute.LogComando(comandoReverter, "ERRO: não foi possível iniciar o processo");
                    continue;
                }

                var sucesso = resultadoRemover.ExitCode == 0;
                resultados.Add($"{arquivo}: {(sucesso ? "OK" : $"FALHOU: {resultadoRemover.Erro}")}");
                ShellExecute.LogComando(comandoReverter, sucesso ? "OK" : $"ERRO ({resultadoRemover.ExitCode}): {resultadoRemover.Erro}");
            }

            ShellExecute.LogComando($"ReverterSkipWorktree em {raizGit}: {arquivosComSkip.Count} arquivo(s) processado(s)", "RESUMO");
        }
        catch (Exception ex)
        {
            resultados.Add($"Erro: {ex.Message}");
        }

        return resultados;
    }

    public static List<string> RemoverSkipWorktreeDaPasta(ReverterSkipWorktreeRequestDTO request)
    {
        if (!Directory.Exists(request.Diretorio))
            return [$"Diretório não encontrado: {request.Diretorio}"];

        var repositorios = DescobrirRepositorios(request.Diretorio);

        if (repositorios.Count == 0)
            return [$"Nenhum repositório git encontrado em {request.Diretorio}"];

        var resultados = new List<string>();

        foreach (var repositorio in repositorios)
            resultados.AddRange(RemoverSkipWorktree(repositorio));

        return resultados;
    }

    internal static List<string> DescobrirRepositorios(string raiz, int profundidade = 2)
    {
        var repositorios = new List<string>();
        if (!Directory.Exists(raiz)) return repositorios;

        if (TemRepositorioGit(raiz))
            repositorios.Add(raiz);

        ColetarRepositorios(raiz, profundidade, repositorios);
        return repositorios;
    }

    private static void ColetarRepositorios(string diretorio, int profundidadeRestante, List<string> repositorios)
    {
        if (profundidadeRestante <= 0) return;

        foreach (var subdiretorio in EnumerarSubdiretorios(diretorio))
        {
            if (TemRepositorioGit(subdiretorio))
            {
                repositorios.Add(subdiretorio);
                continue;
            }

            ColetarRepositorios(subdiretorio, profundidadeRestante - 1, repositorios);
        }
    }

    private static IEnumerable<string> EnumerarSubdiretorios(string diretorio)
    {
        try
        {
            return Directory.EnumerateDirectories(diretorio).Where(subdiretorio => !DeveIgnorar(subdiretorio)).ToList();
        }
        catch (Exception ex) when (ex is UnauthorizedAccessException or IOException)
        {
            return [];
        }
    }

    private static bool TemRepositorioGit(string diretorio) =>
        Directory.Exists(Path.Combine(diretorio, ".git")) || File.Exists(Path.Combine(diretorio, ".git"));

    private static bool DeveIgnorar(string diretorio)
    {
        var nome = Path.GetFileName(diretorio);

        return nome.StartsWith('.')
            || nome is "node_modules" or "bin" or "obj" or "dist" or "vendor" or "venv";
    }

    public async Task<bool> AbrirPastaIDE(AbrirPastaIDERequestDTO request)
    {
        var ide = await ideJsonService.GetByIdAsync(request.IDEIdentificador) ?? throw new Exception("IDE não encontrada");

        var alvo = ObterAlvoIDE(request.Diretorio, request.AbrirWorkspace);
        var comandoBase = alvo == "." ? ide.ComandoParaExecutar : ide.ComandoParaExecutar.TrimEnd(' ', '.');

        var alvoJaIncluido = alvo == "." && comandoBase.TrimEnd().EndsWith('.');
        var texto = alvoJaIncluido
            ? comandoBase.TrimEnd()
            : $"{comandoBase} {alvo}";

        if (ide.AceitaPerfilPersonalizado && !string.IsNullOrEmpty(request.PerfilVSCode))
            texto = alvoJaIncluido
                ? $"{comandoBase.TrimEnd()} --profile \"{request.PerfilVSCode}\""
                : $"{comandoBase} --profile \"{request.PerfilVSCode}\" {alvo}";

        var comando = $"cd \"{request.Diretorio}\"; {texto};";

        try
        {
            shellExecutor.ExecutarComandoSemInterface(comando);
            await Task.Delay(150);
        }
        catch
        {
            return false;
        }

        return true;
    }

    internal static string ObterAlvoIDE(string diretorio, bool abrirWorkspace)
    {
        if (abrirWorkspace && Directory.Exists(diretorio))
        {
            var workspace = Directory.GetFiles(diretorio, "*.code-workspace").FirstOrDefault();
            if (workspace != null)
                return $"\"{workspace}\"";
        }

        return ".";
    }
}
