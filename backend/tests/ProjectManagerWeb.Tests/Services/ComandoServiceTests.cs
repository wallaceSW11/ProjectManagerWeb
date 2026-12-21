using System.Diagnostics;
using System.Text;
using ProjectManagerWeb.src.DTOs;
using ProjectManagerWeb.src.Enuns;
using ProjectManagerWeb.src.Services;
using ProjectManagerWeb.src.Utils;
using ProjectManagerWeb.Tests.Utils;

namespace ProjectManagerWeb.Tests.Services;

public class ComandoServiceTests
{
    private readonly RepositorioJsonService _repositorioJson = Substitute.For<RepositorioJsonService>();
    private readonly IIDEJsonService _ideJson = Substitute.For<IIDEJsonService>();
    private readonly IShellExecutor _shell = Substitute.For<IShellExecutor>();
    private readonly ComandoService _sut;

    public ComandoServiceTests()
    {
        _sut = new ComandoService(_repositorioJson, _ideJson, _shell);
    }

    public class ExecutarComando : ComandoServiceTests, IDisposable
    {
        private readonly Guid _repositorioId = Guid.NewGuid();
        private readonly Guid _ideId = Guid.NewGuid();
        private readonly string _diretorioPasta = Path.Combine(Path.GetTempPath(), "pmw-tests-" + Guid.NewGuid());

        public ExecutarComando()
        {
            Directory.CreateDirectory(_diretorioPasta);
        }

        public void Dispose()
        {
            if (Directory.Exists(_diretorioPasta))
                Directory.Delete(_diretorioPasta, true);
        }

        private RepositorioRequestDTO CriarRepositorio(Guid id, string nome, List<ProjetoDTO> projetos, string? token = null) =>
            new(id, $"https://github.com/org/{nome}.git", nome, nome, null, "main", projetos, null, null, null, GitHubToken: token);

        private ProjetoDTO CriarProjeto(
            Guid id,
            string? subdiretorio = null,
            string? instalar = "npm install",
            string? iniciar = "npm run dev",
            string? buildar = "npm run build",
            Guid? ideId = null,
            string? perfilVSCode = null,
            string? perfilTerminal = null,
            string? complementoTerminal = null) =>
            new(id, "Projeto", subdiretorio, perfilVSCode, new ComandoDTO(instalar, iniciar, buildar, ideId), null, false, perfilTerminal, 0, complementoTerminal);

        private List<(string Comando, string? Perfil, string? Token, string? Complemento, bool SemInterface)> CapturarChamadasShell()
        {
            var chamadas = new List<(string Comando, string? Perfil, string? Token, string? Complemento, bool SemInterface)>();
            _shell.When(s => s.ExecutarComando(
                    Arg.Any<string>(),
                    Arg.Any<string?>(),
                    Arg.Any<string?>(),
                    Arg.Any<string?>(),
                    Arg.Any<bool>()))
                .Do(call => chamadas.Add((
                    call.ArgAt<string>(0),
                    call.ArgAt<string?>(1),
                    call.ArgAt<string?>(2),
                    call.ArgAt<string?>(3),
                    call.ArgAt<bool>(4))));
            return chamadas;
        }

        [Fact]
        public async Task Deve_lancar_excecao_quando_repositorio_nao_encontrado()
        {
            _repositorioJson.GetByIdAsync(_repositorioId).Returns((RepositorioRequestDTO?)null);
            var request = new PastaRequestDTO(_diretorioPasta, _repositorioId, []);

            var act = () => _sut.ExecutarComando(request);

            await act.Should().ThrowAsync<Exception>().WithMessage("Repositório não encontrado");
        }

        [Fact]
        public async Task Deve_lancar_excecao_quando_projeto_nao_encontrado_no_repositorio()
        {
            var projetoInexistenteId = Guid.NewGuid();
            var repo = CriarRepositorio(_repositorioId, "repo", []);
            _repositorioJson.GetByIdAsync(_repositorioId).Returns(repo);
            var request = new PastaRequestDTO(_diretorioPasta, _repositorioId, [
                new ProjetoDisponivelDTO(projetoInexistenteId, "Api", "repo", [ETipoComando.INICIAR])
            ]);

            var act = () => _sut.ExecutarComando(request);

            await act.Should().ThrowAsync<Exception>()
                .WithMessage($"projeto não encontrado com o identificador {projetoInexistenteId}");
        }

        [Fact]
        public async Task Deve_lancar_excecao_quando_repositorio_agregado_nao_encontrado()
        {
            var agregadoId = Guid.NewGuid();
            var projetoId = Guid.NewGuid();
            var repo = CriarRepositorio(_repositorioId, "repo", []);
            _repositorioJson.GetByIdAsync(_repositorioId).Returns(repo);
            _repositorioJson.GetByIdAsync(agregadoId).Returns((RepositorioRequestDTO?)null);
            var request = new PastaRequestDTO(_diretorioPasta, _repositorioId, [
                new ProjetoDisponivelDTO(projetoId, "Web", "agregado", [ETipoComando.INICIAR], agregadoId)
            ]);

            var act = () => _sut.ExecutarComando(request);

            await act.Should().ThrowAsync<Exception>()
                .WithMessage($"Repositório agregado não encontrado com o identificador {agregadoId}");
        }

        [Fact]
        public async Task Deve_lancar_excecao_quando_projeto_nao_encontrado_no_repositorio_agregado()
        {
            var agregadoId = Guid.NewGuid();
            var projetoInexistenteId = Guid.NewGuid();
            var repo = CriarRepositorio(_repositorioId, "repo", []);
            var repoAgregado = CriarRepositorio(agregadoId, "agregado", []);
            _repositorioJson.GetByIdAsync(_repositorioId).Returns(repo);
            _repositorioJson.GetByIdAsync(agregadoId).Returns(repoAgregado);
            var request = new PastaRequestDTO(_diretorioPasta, _repositorioId, [
                new ProjetoDisponivelDTO(projetoInexistenteId, "Web", "agregado", [ETipoComando.INICIAR], agregadoId)
            ]);

            var act = () => _sut.ExecutarComando(request);

            await act.Should().ThrowAsync<Exception>()
                .WithMessage($"projeto agregado não encontrado com o identificador {projetoInexistenteId}");
        }

        [Fact]
        public async Task Deve_retornar_true_sem_chamar_shell_quando_lista_de_projetos_vazia()
        {
            var repo = CriarRepositorio(_repositorioId, "repo", []);
            _repositorioJson.GetByIdAsync(_repositorioId).Returns(repo);
            var request = new PastaRequestDTO(_diretorioPasta, _repositorioId, []);

            var resultado = await _sut.ExecutarComando(request);

            resultado.Should().BeTrue();
            _shell.DidNotReceiveWithAnyArgs().ExecutarComando(default!, default, default, default, default);
        }

        [Fact]
        public async Task Deve_ordenar_comandos_do_projeto_na_ordem_padrao_independente_da_ordem_recebida()
        {
            var projetoId = Guid.NewGuid();
            var pathProjeto = Path.Combine(_diretorioPasta, "repo", "api");
            Directory.CreateDirectory(Path.Combine(pathProjeto, "node_modules"));
            var projeto = CriarProjeto(projetoId, "api", "npm install", "npm run dev", "npm run build", _ideId);
            var repo = CriarRepositorio(_repositorioId, "repo", [projeto]);
            _repositorioJson.GetByIdAsync(_repositorioId).Returns(repo);
            _ideJson.GetByIdAsync(_ideId).Returns(new IDEDTO(_ideId, "VS Code", "code", true));
            var chamadas = CapturarChamadasShell();

            var request = new PastaRequestDTO(_diretorioPasta, _repositorioId, [
                new ProjetoDisponivelDTO(projetoId, "Api", "repo", [
                    ETipoComando.ABRIR_NA_IDE,
                    ETipoComando.BUILDAR,
                    ETipoComando.INICIAR,
                    ETipoComando.INSTALAR
                ])
            ]);

            var resultado = await _sut.ExecutarComando(request);

            resultado.Should().BeTrue();
            chamadas.Should().HaveCount(4);
            chamadas[0].Comando.Should().Be($"cd \"{pathProjeto}\"; npm install; ");
            chamadas[1].Comando.Should().Be($"cd \"{pathProjeto}\"; npm run dev; ");
            chamadas[2].Comando.Should().Be($"cd \"{pathProjeto}\"; npm run build; ");
            chamadas[3].Comando.Should().Be($"cd \"{pathProjeto}\"; code .;");
            chamadas[3].SemInterface.Should().BeTrue();
        }

        [Fact]
        public async Task Deve_preservar_ordem_dos_projetos_ao_executar_multiplos_projetos()
        {
            var projetoAId = Guid.NewGuid();
            var projetoBId = Guid.NewGuid();
            Directory.CreateDirectory(Path.Combine(_diretorioPasta, "repo", "projA", "node_modules"));
            Directory.CreateDirectory(Path.Combine(_diretorioPasta, "repo", "projB", "node_modules"));
            var projetoA = CriarProjeto(projetoAId, "projA", "instA", "iniA", "bldA");
            var projetoB = CriarProjeto(projetoBId, "projB", "instB", "iniB", "bldB");
            var repo = CriarRepositorio(_repositorioId, "repo", [projetoA, projetoB]);
            _repositorioJson.GetByIdAsync(_repositorioId).Returns(repo);
            var chamadas = CapturarChamadasShell();

            var request = new PastaRequestDTO(_diretorioPasta, _repositorioId, [
                new ProjetoDisponivelDTO(projetoBId, "B", "repo", [ETipoComando.BUILDAR, ETipoComando.INICIAR]),
                new ProjetoDisponivelDTO(projetoAId, "A", "repo", [ETipoComando.INICIAR, ETipoComando.INSTALAR])
            ]);

            var resultado = await _sut.ExecutarComando(request);

            resultado.Should().BeTrue();
            chamadas.Select(c => c.Comando).Should().Equal(
                $"cd \"{Path.Combine(_diretorioPasta, "repo", "projB")}\"; iniB; ",
                $"cd \"{Path.Combine(_diretorioPasta, "repo", "projB")}\"; bldB; ",
                $"cd \"{Path.Combine(_diretorioPasta, "repo", "projA")}\"; instA; ",
                $"cd \"{Path.Combine(_diretorioPasta, "repo", "projA")}\"; iniA; ");
        }

        [Fact]
        public async Task Deve_incluir_instalar_antes_de_iniciar_quando_node_modules_nao_existe_e_instalar_configurado()
        {
            var projetoId = Guid.NewGuid();
            var pathProjeto = Path.Combine(_diretorioPasta, "repo", "web");
            Directory.CreateDirectory(pathProjeto);
            var projeto = CriarProjeto(projetoId, "web", "pnpm install", "pnpm dev", null);
            var repo = CriarRepositorio(_repositorioId, "repo", [projeto]);
            _repositorioJson.GetByIdAsync(_repositorioId).Returns(repo);
            var chamadas = CapturarChamadasShell();

            var request = new PastaRequestDTO(_diretorioPasta, _repositorioId, [
                new ProjetoDisponivelDTO(projetoId, "Web", "repo", [ETipoComando.INICIAR])
            ]);

            await _sut.ExecutarComando(request);

            chamadas.Should().ContainSingle();
            chamadas[0].Comando.Should().Be($"cd \"{pathProjeto}\"; pnpm install; pnpm dev;");
        }

        [Fact]
        public async Task Nao_deve_incluir_instalar_antes_de_iniciar_quando_node_modules_existe()
        {
            var projetoId = Guid.NewGuid();
            var pathProjeto = Path.Combine(_diretorioPasta, "repo", "web");
            Directory.CreateDirectory(Path.Combine(pathProjeto, "node_modules"));
            var projeto = CriarProjeto(projetoId, "web", "pnpm install", "pnpm dev", null);
            var repo = CriarRepositorio(_repositorioId, "repo", [projeto]);
            _repositorioJson.GetByIdAsync(_repositorioId).Returns(repo);
            var chamadas = CapturarChamadasShell();

            var request = new PastaRequestDTO(_diretorioPasta, _repositorioId, [
                new ProjetoDisponivelDTO(projetoId, "Web", "repo", [ETipoComando.INICIAR])
            ]);

            await _sut.ExecutarComando(request);

            chamadas.Should().ContainSingle();
            chamadas[0].Comando.Should().Be($"cd \"{pathProjeto}\"; pnpm dev; ");
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        public async Task Nao_deve_incluir_instalar_antes_de_iniciar_quando_comando_instalar_vazio_ou_nulo(string? comandoInstalar)
        {
            var projetoId = Guid.NewGuid();
            var pathProjeto = Path.Combine(_diretorioPasta, "repo", "api");
            Directory.CreateDirectory(pathProjeto);
            var projeto = CriarProjeto(projetoId, "api", comandoInstalar, "dotnet run", null);
            var repo = CriarRepositorio(_repositorioId, "repo", [projeto]);
            _repositorioJson.GetByIdAsync(_repositorioId).Returns(repo);
            var chamadas = CapturarChamadasShell();

            var request = new PastaRequestDTO(_diretorioPasta, _repositorioId, [
                new ProjetoDisponivelDTO(projetoId, "Api", "repo", [ETipoComando.INICIAR])
            ]);

            await _sut.ExecutarComando(request);

            chamadas.Should().ContainSingle();
            chamadas[0].Comando.Should().Be($"cd \"{pathProjeto}\"; dotnet run; ");
        }

        [Fact]
        public async Task Deve_usar_repositorio_e_subdiretorio_do_agregado_quando_identificador_agregado_informado()
        {
            var agregadoId = Guid.NewGuid();
            var projetoAgregadoId = Guid.NewGuid();
            var pathProjetoAgregado = Path.Combine(_diretorioPasta, "repo-agregado", "frontend");
            Directory.CreateDirectory(Path.Combine(pathProjetoAgregado, "node_modules"));
            var repoPrincipal = CriarRepositorio(_repositorioId, "repo-principal", [], "ghp_principal");
            var projetoAgregado = CriarProjeto(projetoAgregadoId, "frontend", "npm i", "npm start", null, null, null, "perfil-front", "comp-front");
            var repoAgregado = CriarRepositorio(agregadoId, "repo-agregado", [projetoAgregado], "ghp_agregado");
            _repositorioJson.GetByIdAsync(_repositorioId).Returns(repoPrincipal);
            _repositorioJson.GetByIdAsync(agregadoId).Returns(repoAgregado);
            var chamadas = CapturarChamadasShell();

            var request = new PastaRequestDTO(_diretorioPasta, _repositorioId, [
                new ProjetoDisponivelDTO(projetoAgregadoId, "Front", "repo-agregado", [ETipoComando.INICIAR], agregadoId)
            ]);

            var resultado = await _sut.ExecutarComando(request);

            resultado.Should().BeTrue();
            chamadas.Should().ContainSingle();
            chamadas[0].Comando.Should().Be($"cd \"{pathProjetoAgregado}\"; npm start; ");
            chamadas[0].Perfil.Should().Be("perfil-front");
            chamadas[0].Token.Should().Be("ghp_agregado");
            chamadas[0].Complemento.Should().Be("comp-front");
            chamadas[0].SemInterface.Should().BeFalse();
        }

        [Fact]
        public async Task Nao_deve_vazar_token_do_principal_quando_agregado_nao_possui_token()
        {
            var agregadoId = Guid.NewGuid();
            var projetoAgregadoId = Guid.NewGuid();
            var pathProjetoAgregado = Path.Combine(_diretorioPasta, "repo-agregado", "frontend");
            Directory.CreateDirectory(Path.Combine(pathProjetoAgregado, "node_modules"));
            var repoPrincipal = CriarRepositorio(_repositorioId, "repo-principal", [], "ghp_principal");
            var projetoAgregado = CriarProjeto(projetoAgregadoId, "frontend", "npm i", "npm start", null);
            var repoAgregado = CriarRepositorio(agregadoId, "repo-agregado", [projetoAgregado]);
            _repositorioJson.GetByIdAsync(_repositorioId).Returns(repoPrincipal);
            _repositorioJson.GetByIdAsync(agregadoId).Returns(repoAgregado);
            var chamadas = CapturarChamadasShell();

            var request = new PastaRequestDTO(_diretorioPasta, _repositorioId, [
                new ProjetoDisponivelDTO(projetoAgregadoId, "Front", "repo-agregado", [ETipoComando.INICIAR], agregadoId)
            ]);

            await _sut.ExecutarComando(request);

            chamadas.Should().ContainSingle();
            chamadas[0].Token.Should().BeNull();
        }

        [Theory]
        [InlineData("code", "code --profile \"Web\" .")]
        [InlineData("code .", "code . --profile \"Web\"")]
        public async Task Deve_abrir_ide_com_profile_e_sem_interface_quando_aceita_perfil_personalizado(string comandoIDE, string comandoEsperado)
        {
            var projetoId = Guid.NewGuid();
            var pathProjeto = Path.Combine(_diretorioPasta, "repo");
            var projeto = CriarProjeto(projetoId, null, null, null, null, _ideId, "Web", "perfil-term", "comp-term");
            var repo = CriarRepositorio(_repositorioId, "repo", [projeto], "ghp_token");
            _repositorioJson.GetByIdAsync(_repositorioId).Returns(repo);
            _ideJson.GetByIdAsync(_ideId).Returns(new IDEDTO(_ideId, "VS Code", comandoIDE, true));
            var chamadas = CapturarChamadasShell();

            var request = new PastaRequestDTO(_diretorioPasta, _repositorioId, [
                new ProjetoDisponivelDTO(projetoId, "Root", "repo", [ETipoComando.ABRIR_NA_IDE])
            ]);

            var resultado = await _sut.ExecutarComando(request);

            resultado.Should().BeTrue();
            chamadas.Should().ContainSingle();
            chamadas[0].Comando.Should().Be($"cd \"{pathProjeto}\"; {comandoEsperado};");
            chamadas[0].Perfil.Should().BeNull();
            chamadas[0].Token.Should().Be("ghp_token");
            chamadas[0].Complemento.Should().BeNull();
            chamadas[0].SemInterface.Should().BeTrue();
        }

        [Fact]
        public async Task Nao_deve_executar_comando_ide_quando_ide_nao_configurada_ou_inexistente()
        {
            var projetoSemIdeId = Guid.NewGuid();
            var projetoIdeInexistenteId = Guid.NewGuid();
            var ideInexistenteId = Guid.NewGuid();
            var repo = CriarRepositorio(_repositorioId, "repo", [
                CriarProjeto(projetoSemIdeId, "a", ideId: null),
                CriarProjeto(projetoIdeInexistenteId, "b", ideId: ideInexistenteId)
            ]);
            _repositorioJson.GetByIdAsync(_repositorioId).Returns(repo);
            _ideJson.GetByIdAsync(ideInexistenteId).Returns((IDEDTO?)null);

            var request = new PastaRequestDTO(_diretorioPasta, _repositorioId, [
                new ProjetoDisponivelDTO(projetoSemIdeId, "A", "repo", [ETipoComando.ABRIR_NA_IDE]),
                new ProjetoDisponivelDTO(projetoIdeInexistenteId, "B", "repo", [ETipoComando.ABRIR_NA_IDE])
            ]);

            var resultado = await _sut.ExecutarComando(request);

            resultado.Should().BeTrue();
            _shell.DidNotReceiveWithAnyArgs().ExecutarComando(default!, default, default, default, default);
        }

        [Fact]
        public async Task Deve_repassar_perfil_terminal_complemento_e_token_para_comandos_de_terminal()
        {
            var projetoId = Guid.NewGuid();
            var projeto = CriarProjeto(projetoId, "srv", "dotnet restore", "dotnet run", "dotnet build", null, null, "PowerShell", "--no-exit");
            var repo = CriarRepositorio(_repositorioId, "repo", [projeto], "ghp_secret");
            _repositorioJson.GetByIdAsync(_repositorioId).Returns(repo);
            var chamadas = CapturarChamadasShell();

            var request = new PastaRequestDTO(_diretorioPasta, _repositorioId, [
                new ProjetoDisponivelDTO(projetoId, "Srv", "repo", [ETipoComando.BUILDAR])
            ]);

            await _sut.ExecutarComando(request);

            chamadas.Should().ContainSingle();
            chamadas[0].Perfil.Should().Be("PowerShell");
            chamadas[0].Token.Should().Be("ghp_secret");
            chamadas[0].Complemento.Should().Be("--no-exit");
            chamadas[0].SemInterface.Should().BeFalse();
        }

        [Fact]
        public async Task Deve_retornar_false_quando_shell_lanca_excecao()
        {
            var projetoId = Guid.NewGuid();
            var projeto = CriarProjeto(projetoId, "srv", "npm i", "npm start", null);
            var repo = CriarRepositorio(_repositorioId, "repo", [projeto]);
            _repositorioJson.GetByIdAsync(_repositorioId).Returns(repo);
            _shell.When(s => s.ExecutarComando(
                    Arg.Any<string>(),
                    Arg.Any<string?>(),
                    Arg.Any<string?>(),
                    Arg.Any<string?>(),
                    Arg.Any<bool>()))
                .Do(_ => throw new Exception("falha no shell"));

            var request = new PastaRequestDTO(_diretorioPasta, _repositorioId, [
                new ProjetoDisponivelDTO(projetoId, "Srv", "repo", [ETipoComando.INSTALAR])
            ]);

            var resultado = await _sut.ExecutarComando(request);

            resultado.Should().BeFalse();
        }
    }

    public class ObterAlvoIDE : ComandoServiceTests
    {
        [Fact]
        public void Deve_retornar_ponto_quando_workspace_desabilitado()
        {
            var alvo = ComandoService.ObterAlvoIDE("/tmp/dir", false);

            alvo.Should().Be(".");
        }

        [Fact]
        public void Deve_retornar_ponto_quando_diretorio_nao_existe()
        {
            var alvo = ComandoService.ObterAlvoIDE("/tmp/dir_inexistente", true);

            alvo.Should().Be(".");
        }

        [Fact]
        public void Deve_retornar_ponto_quando_diretorio_existe_mas_sem_workspace()
        {
            var alvo = ComandoService.ObterAlvoIDE(Path.GetTempPath(), true);

            alvo.Should().Be(".");
        }

        [Fact]
        public void Deve_retornar_caminho_do_workspace_quando_existe_arquivo_code_workspace()
        {
            var dir = Path.Combine(Path.GetTempPath(), "test-workspace-" + Guid.NewGuid());
            Directory.CreateDirectory(dir);
            var workspacePath = Path.Combine(dir, "projeto.code-workspace");
            File.WriteAllText(workspacePath, "{}");

            var alvo = ComandoService.ObterAlvoIDE(dir, true);

            alvo.Should().Be($"\"{workspacePath}\"");

            Directory.Delete(dir, true);
        }
    }

    public class ExecutarComandoAvulso : ComandoServiceTests
    {
        [Fact]
        public void Deve_retornar_true_quando_comando_executa_com_sucesso()
        {
            var resultado = _sut.ExecutarComandoAvulso("echo hello");

            resultado.Should().BeTrue();
            _shell.Received(1).ExecutarComando("echo hello", null, null);
        }

        [Fact]
        public void Deve_retornar_false_quando_shell_lanca_excecao()
        {
            _shell.When(x => x.ExecutarComando(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<string>()))
                .Do(_ => throw new Exception("erro simulado"));

            var resultado = _sut.ExecutarComandoAvulso("comando que falha");

            resultado.Should().BeFalse();
        }

        [Fact]
        public void Deve_passar_token_e_perfil_para_o_shell()
        {
            _sut.ExecutarComandoAvulso("echo hello", "perfil-x", "token-abc");

            _shell.Received(1).ExecutarComando("echo hello", "perfil-x", "token-abc");
        }
    }

    public class AbrirPastaIDE : ComandoServiceTests
    {
        private readonly Guid _ideId = Guid.NewGuid();

        [Fact]
        public async Task Deve_lancar_excecao_quando_ide_nao_encontrada()
        {
            _ideJson.GetByIdAsync(_ideId).Returns((IDEDTO?)null);

            var request = new AbrirPastaIDERequestDTO("/tmp/dir", _ideId);
            var act = () => _sut.AbrirPastaIDE(request);

            await act.Should().ThrowAsync<Exception>().WithMessage("IDE não encontrada");
        }

        [Fact]
        public async Task Deve_chamar_executar_comando_sem_interface_quando_ide_existe()
        {
            var ide = new IDEDTO(_ideId, "VS Code", "code", true);
            _ideJson.GetByIdAsync(_ideId).Returns(ide);

            var request = new AbrirPastaIDERequestDTO("/tmp/dir", _ideId);
            var resultado = await _sut.AbrirPastaIDE(request);

            resultado.Should().BeTrue();
            _shell.Received(1).ExecutarComandoSemInterface(Arg.Is<string>(c =>
                c.Contains("cd \"/tmp/dir\"") && c.Contains("code .")));
        }

        [Fact]
        public async Task Deve_incluir_perfil_vscode_quando_ide_aceita_e_perfil_informado()
        {
            var ide = new IDEDTO(_ideId, "VS Code", "code", true);
            _ideJson.GetByIdAsync(_ideId).Returns(ide);

            var request = new AbrirPastaIDERequestDTO("/tmp/dir", _ideId, "perfil-web");
            var resultado = await _sut.AbrirPastaIDE(request);

            resultado.Should().BeTrue();
            _shell.Received(1).ExecutarComandoSemInterface(Arg.Is<string>(c =>
                c.Contains("--profile \"perfil-web\"") && c.Contains("code")));
        }

        [Fact]
        public async Task Nao_deve_incluir_perfil_quando_ide_nao_aceita_perfil()
        {
            var ide = new IDEDTO(_ideId, "Kiro", "kiro", false);
            _ideJson.GetByIdAsync(_ideId).Returns(ide);

            var request = new AbrirPastaIDERequestDTO("/tmp/dir", _ideId, "perfil-web");
            var resultado = await _sut.AbrirPastaIDE(request);

            resultado.Should().BeTrue();
            _shell.Received(1).ExecutarComandoSemInterface(Arg.Is<string>(c =>
                c.Contains("kiro .") && !c.Contains("--profile")));
        }

        [Fact]
        public async Task Deve_retornar_false_quando_shell_lanca_excecao()
        {
            var ide = new IDEDTO(_ideId, "VS Code", "code", true);
            _ideJson.GetByIdAsync(_ideId).Returns(ide);
            _shell.When(x => x.ExecutarComandoSemInterface(Arg.Any<string>()))
                .Do(_ => throw new Exception("erro simulado"));

            var request = new AbrirPastaIDERequestDTO("/tmp/dir", _ideId);
            var resultado = await _sut.AbrirPastaIDE(request);

            resultado.Should().BeFalse();
        }
    }

    [Collection("PathHelper")]
    public class ExecutarComandoMenu : ComandoServiceTests, IDisposable
    {
        private readonly EscopoBancoTemporario _banco = new();
        private readonly Guid _repositorioId = Guid.NewGuid();
        private readonly Guid _comandoId = Guid.NewGuid();
        private readonly string _destinoDir = Path.Combine(Path.GetTempPath(), "pmw-test-menu-" + Guid.NewGuid());

        public void Dispose()
        {
            _banco.Dispose();
            if (Directory.Exists(_destinoDir))
                Directory.Delete(_destinoDir, true);
        }

        private RepositorioRequestDTO CriarRepositorio(List<MenuDTO> menus) =>
            new(_repositorioId, "https://github.com/test/repo", "test-repo",
                "Test Repo", null, "main", new List<ProjetoDTO>(),
                null, menus, null);

        private MenuRequestDTO CriarMenu() =>
            new(_repositorioId, _comandoId, _destinoDir);

        [Fact]
        public async Task Deve_lancar_key_not_found_quando_repositorio_nao_encontrado()
        {
            _repositorioJson.GetByIdAsync(Arg.Any<Guid>()).Returns((RepositorioRequestDTO?)null);

            var act = () => _sut.ExecutarComandoMenu(CriarMenu());

            await act.Should().ThrowAsync<KeyNotFoundException>().WithMessage("Repositório não encontrado");
        }

        [Fact]
        public async Task Deve_lancar_key_not_found_quando_comando_nao_encontrado_no_repositorio()
        {
            var repo = CriarRepositorio(new List<MenuDTO>());
            _repositorioJson.GetByIdAsync(_repositorioId).Returns(repo);

            var act = () => _sut.ExecutarComandoMenu(CriarMenu());

            await act.Should().ThrowAsync<KeyNotFoundException>().WithMessage("Comando não encontrado");
        }

        [Fact]
        public async Task Deve_executar_comandos_via_shell_quando_menu_possui_comandos()
        {
            var comandos = new List<string> { "echo hello" };
            var menuDto = new MenuDTO(_comandoId, "Test", "comando", null, null, comandos);
            var repo = CriarRepositorio(new List<MenuDTO> { menuDto });
            _repositorioJson.GetByIdAsync(_repositorioId).Returns(repo);

            var resultado = await _sut.ExecutarComandoMenu(CriarMenu());

            resultado.Should().BeTrue();
            _shell.Received(1).ExecutarComando(
                Arg.Is<string>(c => c.Contains("echo hello")),
                Arg.Any<string?>(),
                Arg.Any<string?>());
        }

        [Fact]
        public async Task Deve_passar_github_token_para_comandos_do_shell_quando_repositorio_possui_token()
        {
            var token = "ghp_token123";
            var comandos = new List<string> { "git pull" };
            var menuDto = new MenuDTO(_comandoId, "Test", "comando", null, null, comandos);
            var repo = CriarRepositorio(new List<MenuDTO> { menuDto }) with { GitHubToken = token };
            _repositorioJson.GetByIdAsync(_repositorioId).Returns(repo);

            var resultado = await _sut.ExecutarComandoMenu(CriarMenu());

            resultado.Should().BeTrue();
            _shell.Received(1).ExecutarComando(
                Arg.Is<string>(c => c.Contains("git pull")),
                Arg.Any<string?>(),
                Arg.Is<string?>(t => t == token));
        }

        [Fact]
        public async Task Deve_copiar_arquivo_para_destino_quando_ignorar_git_true_e_arquivo_origem_existe()
        {
            var dirTeste = Path.Combine(Path.GetTempPath(), "pmw-test-menu-src-" + Guid.NewGuid());
            Directory.CreateDirectory(dirTeste);
            var arquivoOrigem = Path.Combine(dirTeste, "web.config");
            File.WriteAllText(arquivoOrigem, "<configuration></configuration>");

            try
            {
                var arquivos = new List<ArquivosDTO>
                {
                    new(arquivoOrigem, "subpasta", true)
                };
                var menuDto = new MenuDTO(_comandoId, "Test", "arquivo", arquivos, null, null);
                var repo = CriarRepositorio(new List<MenuDTO> { menuDto });
                _repositorioJson.GetByIdAsync(_repositorioId).Returns(repo);

                var resultado = await _sut.ExecutarComandoMenu(CriarMenu());

                resultado.Should().BeTrue();

                var destinoEsperado = Path.Combine(_destinoDir, "subpasta", "web.config");
                File.Exists(destinoEsperado).Should().BeTrue();
                var conteudoDestino = await File.ReadAllTextAsync(destinoEsperado);
                conteudoDestino.Should().Be("<configuration></configuration>");
            }
            finally
            {
                if (Directory.Exists(dirTeste))
                    Directory.Delete(dirTeste, true);
            }
        }

        [Fact]
        public async Task Deve_copiar_arquivo_para_destino_quando_ignorar_git_false_e_arquivo_origem_existe()
        {
            var dirTeste = Path.Combine(Path.GetTempPath(), "pmw-test-menu-src-" + Guid.NewGuid());
            Directory.CreateDirectory(dirTeste);
            var arquivoOrigem = Path.Combine(dirTeste, "appsettings.json");
            File.WriteAllText(arquivoOrigem, "{}");

            try
            {
                var arquivos = new List<ArquivosDTO>
                {
                    new(arquivoOrigem, "config", false)
                };
                var menuDto = new MenuDTO(_comandoId, "Test", "arquivo", arquivos, null, null);
                var repo = CriarRepositorio(new List<MenuDTO> { menuDto });
                _repositorioJson.GetByIdAsync(_repositorioId).Returns(repo);

                var resultado = await _sut.ExecutarComandoMenu(CriarMenu());

                resultado.Should().BeTrue();

                var destinoEsperado = Path.Combine(_destinoDir, "config", "appsettings.json");
                File.Exists(destinoEsperado).Should().BeTrue();
            }
            finally
            {
                if (Directory.Exists(dirTeste))
                    Directory.Delete(dirTeste, true);
            }
        }

        [Fact]
        public async Task Deve_usar_destino_como_nome_completo_quando_destino_tem_extensao()
        {
            var dirTeste = Path.Combine(Path.GetTempPath(), "pmw-test-menu-src-" + Guid.NewGuid());
            Directory.CreateDirectory(dirTeste);
            var arquivoOrigem = Path.Combine(dirTeste, "original.txt");
            File.WriteAllText(arquivoOrigem, "conteudo");

            try
            {
                var arquivos = new List<ArquivosDTO>
                {
                    new(arquivoOrigem, "renomeado.txt", false)
                };
                var menuDto = new MenuDTO(_comandoId, "Test", "arquivo", arquivos, null, null);
                var repo = CriarRepositorio(new List<MenuDTO> { menuDto });
                _repositorioJson.GetByIdAsync(_repositorioId).Returns(repo);

                var resultado = await _sut.ExecutarComandoMenu(CriarMenu());

                resultado.Should().BeTrue();

                var destinoEsperado = Path.Combine(_destinoDir, "renomeado.txt");
                File.Exists(destinoEsperado).Should().BeTrue();
            }
            finally
            {
                if (Directory.Exists(dirTeste))
                    Directory.Delete(dirTeste, true);
            }
        }

        [Fact]
        public async Task Nao_deve_lancar_excecao_quando_arquivo_origem_inexistente()
        {
            var arquivos = new List<ArquivosDTO>
            {
                new("/caminho/inexistente/arquivo.exe", "sub", false)
            };
            var menuDto = new MenuDTO(_comandoId, "Test", "arquivo", arquivos, null, null);
            var repo = CriarRepositorio(new List<MenuDTO> { menuDto });
            _repositorioJson.GetByIdAsync(_repositorioId).Returns(repo);

            var resultado = await _sut.ExecutarComandoMenu(CriarMenu());

            resultado.Should().BeTrue();
        }

        [Fact]
        public async Task Deve_criar_diretorio_destino_quando_nao_existe()
        {
            var dirTeste = Path.Combine(Path.GetTempPath(), "pmw-test-menu-src-" + Guid.NewGuid());
            Directory.CreateDirectory(dirTeste);
            var arquivoOrigem = Path.Combine(dirTeste, "index.html");
            File.WriteAllText(arquivoOrigem, "<html></html>");

            var destinoSubdir = "nova_pasta_criada";

            try
            {
                var arquivos = new List<ArquivosDTO>
                {
                    new(arquivoOrigem, destinoSubdir, false)
                };
                var menuDto = new MenuDTO(_comandoId, "Test", "arquivo", arquivos, null, null);
                var repo = CriarRepositorio(new List<MenuDTO> { menuDto });
                _repositorioJson.GetByIdAsync(_repositorioId).Returns(repo);

                var resultado = await _sut.ExecutarComandoMenu(CriarMenu());

                resultado.Should().BeTrue();

                var destinoEsperado = Path.Combine(_destinoDir, destinoSubdir, "index.html");
                File.Exists(destinoEsperado).Should().BeTrue();
            }
            finally
            {
                if (Directory.Exists(dirTeste))
                    Directory.Delete(dirTeste, true);
            }
        }

        [Fact]
        public async Task Deve_copiar_pasta_recursivamente_quando_origem_existe()
        {
            var dirOrigem = Path.Combine(Path.GetTempPath(), "pmw-test-pasta-src-" + Guid.NewGuid());
            var subDir = Path.Combine(dirOrigem, "sub");
            Directory.CreateDirectory(subDir);
            File.WriteAllText(Path.Combine(dirOrigem, "root.txt"), "root");
            File.WriteAllText(Path.Combine(subDir, "sub.txt"), "sub");

            try
            {
                var pastas = new List<PastaDTO>
                {
                    new(dirOrigem, "destino_pasta")
                };
                var menuDto = new MenuDTO(_comandoId, "Test", "pasta", null, pastas, null);
                var repo = CriarRepositorio(new List<MenuDTO> { menuDto });
                _repositorioJson.GetByIdAsync(_repositorioId).Returns(repo);

                var resultado = await _sut.ExecutarComandoMenu(CriarMenu());

                resultado.Should().BeTrue();

                var dirDestino = Path.Combine(_destinoDir, "destino_pasta");
                Directory.Exists(dirDestino).Should().BeTrue();
                File.Exists(Path.Combine(dirDestino, "root.txt")).Should().BeTrue();
                File.Exists(Path.Combine(dirDestino, "sub", "sub.txt")).Should().BeTrue();
            }
            finally
            {
                if (Directory.Exists(dirOrigem))
                    Directory.Delete(dirOrigem, true);
            }
        }

        [Fact]
        public async Task Nao_deve_lancar_excecao_quando_pasta_origem_inexistente()
        {
            var pastas = new List<PastaDTO>
            {
                new("/caminho/inexistente/pasta", "destino")
            };
            var menuDto = new MenuDTO(_comandoId, "Test", "pasta", null, pastas, null);
            var repo = CriarRepositorio(new List<MenuDTO> { menuDto });
            _repositorioJson.GetByIdAsync(_repositorioId).Returns(repo);

            var resultado = await _sut.ExecutarComandoMenu(CriarMenu());

            resultado.Should().BeTrue();
        }

        [Fact]
        public async Task Deve_executar_todos_os_tipos_quando_menu_completo()
        {
            var dirSrc = Path.Combine(Path.GetTempPath(), "pmw-test-full-src-" + Guid.NewGuid());
            Directory.CreateDirectory(dirSrc);
            File.WriteAllText(Path.Combine(dirSrc, "file.txt"), "conteudo");

            var dirPasta = Path.Combine(Path.GetTempPath(), "pmw-test-full-pasta-" + Guid.NewGuid());
            Directory.CreateDirectory(dirPasta);
            File.WriteAllText(Path.Combine(dirPasta, "pasta_file.txt"), "pasta");

            try
            {
                var arquivos = new List<ArquivosDTO>
                {
                    new(Path.Combine(dirSrc, "file.txt"), "arquivos", false)
                };
                var pastas = new List<PastaDTO>
                {
                    new(dirPasta, "pastas_copiadas")
                };
                var comandos = new List<string> { "echo fim" };
                var menuDto = new MenuDTO(_comandoId, "Completo", "completo", arquivos, pastas, comandos);
                var repo = CriarRepositorio(new List<MenuDTO> { menuDto });
                _repositorioJson.GetByIdAsync(_repositorioId).Returns(repo);

                var resultado = await _sut.ExecutarComandoMenu(CriarMenu());

                resultado.Should().BeTrue();

                File.Exists(Path.Combine(_destinoDir, "arquivos", "file.txt")).Should().BeTrue();
                Directory.Exists(Path.Combine(_destinoDir, "pastas_copiadas")).Should().BeTrue();
                File.Exists(Path.Combine(_destinoDir, "pastas_copiadas", "pasta_file.txt")).Should().BeTrue();
                _shell.Received(1).ExecutarComando(
                    Arg.Is<string>(c => c.Contains("echo fim")),
                    Arg.Any<string?>(),
                    Arg.Any<string?>());
            }
            finally
            {
                if (Directory.Exists(dirSrc))
                    Directory.Delete(dirSrc, true);
                if (Directory.Exists(dirPasta))
                    Directory.Delete(dirPasta, true);
            }
        }

        [Fact]
        public async Task Deve_ignorar_proximos_arquivos_quando_um_falha_mas_nao_interromper()
        {
            var dirSrc = Path.Combine(Path.GetTempPath(), "pmw-test-continuar-src-" + Guid.NewGuid());
            Directory.CreateDirectory(dirSrc);
            var arquivoValido = Path.Combine(dirSrc, "valido.txt");
            File.WriteAllText(arquivoValido, "ok");

            try
            {
                var arquivos = new List<ArquivosDTO>
                {
                    new("/caminho/inexistente/falha.exe", "sub", false),
                    new(arquivoValido, "sub", false)
                };
                var menuDto = new MenuDTO(_comandoId, "Test", "arquivo", arquivos, null, null);
                var repo = CriarRepositorio(new List<MenuDTO> { menuDto });
                _repositorioJson.GetByIdAsync(_repositorioId).Returns(repo);

                var resultado = await _sut.ExecutarComandoMenu(CriarMenu());

                resultado.Should().BeTrue();

                var destinoEsperado = Path.Combine(_destinoDir, "sub", "valido.txt");
                File.Exists(destinoEsperado).Should().BeTrue();
            }
            finally
            {
                if (Directory.Exists(dirSrc))
                    Directory.Delete(dirSrc, true);
            }
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("/")]
        [InlineData("\\")]
        [InlineData("///")]
        public async Task Deve_copiar_para_raiz_quando_destino_nulo_vazio_ou_apenas_barras(string? destino)
        {
            var dirSrc = Path.Combine(Path.GetTempPath(), "pmw-test-menu-raiz-" + Guid.NewGuid());
            Directory.CreateDirectory(dirSrc);
            var arquivoOrigem = Path.Combine(dirSrc, "appsettings.json");
            File.WriteAllText(arquivoOrigem, "{\"ok\":true}");

            try
            {
                var menuDto = new MenuDTO(_comandoId, "Test", "arquivo", [new(arquivoOrigem, destino!, false)], null, null);
                _repositorioJson.GetByIdAsync(_repositorioId).Returns(CriarRepositorio([menuDto]));

                var resultado = await _sut.ExecutarComandoMenu(CriarMenu());

                resultado.Should().BeTrue();
                var destinoEsperado = Path.Combine(_destinoDir, "appsettings.json");
                File.Exists(destinoEsperado).Should().BeTrue();
                (await File.ReadAllTextAsync(destinoEsperado)).Should().Be("{\"ok\":true}");
            }
            finally
            {
                if (Directory.Exists(dirSrc))
                    Directory.Delete(dirSrc, true);
            }
        }

        [Theory]
        [InlineData(".")]
        [InlineData("./")]
        public async Task Deve_copiar_para_raiz_quando_destino_for_diretorio_atual(string destino)
        {
            var dirSrc = Path.Combine(Path.GetTempPath(), "pmw-test-menu-atual-" + Guid.NewGuid());
            Directory.CreateDirectory(dirSrc);
            var arquivoOrigem = Path.Combine(dirSrc, "local.env");
            File.WriteAllText(arquivoOrigem, "A=1");

            try
            {
                Directory.CreateDirectory(_destinoDir);
                var menuDto = new MenuDTO(_comandoId, "Test", "arquivo", [new(arquivoOrigem, destino, false)], null, null);
                _repositorioJson.GetByIdAsync(_repositorioId).Returns(CriarRepositorio([menuDto]));

                var resultado = await _sut.ExecutarComandoMenu(CriarMenu());

                resultado.Should().BeTrue();
                File.Exists(Path.Combine(_destinoDir, "local.env")).Should().BeTrue();
            }
            finally
            {
                if (Directory.Exists(dirSrc))
                    Directory.Delete(dirSrc, true);
            }
        }

        [Theory]
        [InlineData("/subpasta", "subpasta")]
        [InlineData("\\subpasta", "subpasta")]
        public async Task Deve_normalizar_barra_inicial_ao_copiar_para_subpasta(string destino, string subpastaEsperada)
        {
            var dirSrc = Path.Combine(Path.GetTempPath(), "pmw-test-menu-barra-" + Guid.NewGuid());
            Directory.CreateDirectory(dirSrc);
            var arquivoOrigem = Path.Combine(dirSrc, "web.config");
            File.WriteAllText(arquivoOrigem, "<config/>");

            try
            {
                var menuDto = new MenuDTO(_comandoId, "Test", "arquivo", [new(arquivoOrigem, destino, false)], null, null);
                _repositorioJson.GetByIdAsync(_repositorioId).Returns(CriarRepositorio([menuDto]));

                var resultado = await _sut.ExecutarComandoMenu(CriarMenu());

                resultado.Should().BeTrue();
                File.Exists(Path.Combine(_destinoDir, subpastaEsperada, "web.config")).Should().BeTrue();
            }
            finally
            {
                if (Directory.Exists(dirSrc))
                    Directory.Delete(dirSrc, true);
            }
        }

        [Theory]
        [InlineData("/renomeado.txt", "renomeado.txt")]
        [InlineData("\\sub/renomeado.txt", "sub/renomeado.txt")]
        public async Task Deve_normalizar_barra_inicial_quando_destino_contem_nome_de_arquivo(string destino, string caminhoEsperado)
        {
            var dirSrc = Path.Combine(Path.GetTempPath(), "pmw-test-menu-barra-arq-" + Guid.NewGuid());
            Directory.CreateDirectory(dirSrc);
            var arquivoOrigem = Path.Combine(dirSrc, "origem.txt");
            File.WriteAllText(arquivoOrigem, "conteudo");

            try
            {
                var menuDto = new MenuDTO(_comandoId, "Test", "arquivo", [new(arquivoOrigem, destino, false)], null, null);
                _repositorioJson.GetByIdAsync(_repositorioId).Returns(CriarRepositorio([menuDto]));

                var resultado = await _sut.ExecutarComandoMenu(CriarMenu());

                resultado.Should().BeTrue();
                var destinoEsperado = Path.Combine(_destinoDir, caminhoEsperado);
                File.Exists(destinoEsperado).Should().BeTrue();
                (await File.ReadAllTextAsync(destinoEsperado)).Should().Be("conteudo");
            }
            finally
            {
                if (Directory.Exists(dirSrc))
                    Directory.Delete(dirSrc, true);
            }
        }

        [Theory]
        [InlineData(".config", ".config")]
        [InlineData("v1.0", "v1.0")]
        [InlineData("/.vscode", ".vscode")]
        [InlineData("\\app.v2", "app.v2")]
        public async Task Deve_copiar_dentro_da_pasta_quando_destino_e_pasta_existente_com_ponto_no_nome(string destino, string pastaRelativa)
        {
            var dirSrc = Path.Combine(Path.GetTempPath(), "pmw-test-menu-ponto-" + Guid.NewGuid());
            Directory.CreateDirectory(dirSrc);
            var arquivoOrigem = Path.Combine(dirSrc, "settings.json");
            File.WriteAllText(arquivoOrigem, "{\"tema\":\"escuro\"}");

            try
            {
                Directory.CreateDirectory(Path.Combine(_destinoDir, pastaRelativa));
                var menuDto = new MenuDTO(_comandoId, "Test", "arquivo", [new(arquivoOrigem, destino, false)], null, null);
                _repositorioJson.GetByIdAsync(_repositorioId).Returns(CriarRepositorio([menuDto]));

                var resultado = await _sut.ExecutarComandoMenu(CriarMenu());

                resultado.Should().BeTrue();
                var destinoEsperado = Path.Combine(_destinoDir, pastaRelativa, "settings.json");
                File.Exists(destinoEsperado).Should().BeTrue();
                (await File.ReadAllTextAsync(destinoEsperado)).Should().Be("{\"tema\":\"escuro\"}");
            }
            finally
            {
                if (Directory.Exists(dirSrc))
                    Directory.Delete(dirSrc, true);
            }
        }

        [Fact]
        public async Task Deve_tratar_destino_com_ponto_como_nome_de_arquivo_quando_pasta_nao_existe()
        {
            var dirSrc = Path.Combine(Path.GetTempPath(), "pmw-test-menu-ponto-arq-" + Guid.NewGuid());
            Directory.CreateDirectory(dirSrc);
            var arquivoOrigem = Path.Combine(dirSrc, "base.json");
            File.WriteAllText(arquivoOrigem, "{}");

            try
            {
                var menuDto = new MenuDTO(_comandoId, "Test", "arquivo", [new(arquivoOrigem, "v1.0/config.json", false)], null, null);
                _repositorioJson.GetByIdAsync(_repositorioId).Returns(CriarRepositorio([menuDto]));

                var resultado = await _sut.ExecutarComandoMenu(CriarMenu());

                resultado.Should().BeTrue();
                File.Exists(Path.Combine(_destinoDir, "v1.0", "config.json")).Should().BeTrue();
                File.Exists(Path.Combine(_destinoDir, "v1.0", "config.json", "base.json")).Should().BeFalse();
            }
            finally
            {
                if (Directory.Exists(dirSrc))
                    Directory.Delete(dirSrc, true);
            }
        }

        [Fact]
        public async Task Deve_aplicar_skip_worktree_quando_arquivo_rastreado_no_git()
        {
            var dirSrc = Path.Combine(Path.GetTempPath(), "pmw-test-skip-src-" + Guid.NewGuid());
            Directory.CreateDirectory(dirSrc);
            var arquivoOrigem = Path.Combine(dirSrc, "appsettings.json");
            File.WriteAllText(arquivoOrigem, "{\"local\":true}");

            try
            {
                InicializarRepositorioGit(_destinoDir);
                RastrearArquivoGit(_destinoDir, "appsettings.json", "{\"local\":false}");
                var menuDto = new MenuDTO(_comandoId, "Test", "arquivo", [new(arquivoOrigem, "", true)], null, null);
                _repositorioJson.GetByIdAsync(_repositorioId).Returns(CriarRepositorio([menuDto]));

                var resultado = await _sut.ExecutarComandoMenu(CriarMenu());

                resultado.Should().BeTrue();
                ObterFlagGitArquivo(_destinoDir, "appsettings.json").Should().Be('S');
                File.ReadAllText(_banco.CaminhoLog).Should().Contain("update-index --skip-worktree -- \"appsettings.json\"");
            }
            finally
            {
                if (Directory.Exists(dirSrc))
                    Directory.Delete(dirSrc, true);
            }
        }

        [Fact]
        public async Task Deve_aplicar_skip_worktree_ignorando_caixa_quando_nome_no_indice_difere()
        {
            var dirSrc = Path.Combine(Path.GetTempPath(), "pmw-test-skip-icase-" + Guid.NewGuid());
            Directory.CreateDirectory(dirSrc);
            var arquivoOrigem = Path.Combine(dirSrc, "web.config");
            File.WriteAllText(arquivoOrigem, "<novo/>");

            try
            {
                InicializarRepositorioGit(_destinoDir);
                RastrearArquivoGit(_destinoDir, "Web.Config", "<original/>");
                var menuDto = new MenuDTO(_comandoId, "Test", "arquivo", [new(arquivoOrigem, "web.config", true)], null, null);
                _repositorioJson.GetByIdAsync(_repositorioId).Returns(CriarRepositorio([menuDto]));

                var resultado = await _sut.ExecutarComandoMenu(CriarMenu());

                resultado.Should().BeTrue();
                ObterFlagGitArquivo(_destinoDir, "Web.Config").Should().Be('S');
                File.ReadAllText(_banco.CaminhoLog).Should().Contain("update-index --skip-worktree -- \"Web.Config\"");
            }
            finally
            {
                if (Directory.Exists(dirSrc))
                    Directory.Delete(dirSrc, true);
            }
        }

        [Fact]
        public async Task Deve_priorizar_correspondencia_exata_de_caixa_quando_ambos_arquivos_rastreados()
        {
            if (!OperatingSystem.IsLinux())
                return;

            var dirSrc = Path.Combine(Path.GetTempPath(), "pmw-test-skip-exato-" + Guid.NewGuid());
            Directory.CreateDirectory(dirSrc);
            var arquivoOrigem = Path.Combine(dirSrc, "config.json");
            File.WriteAllText(arquivoOrigem, "{\"novo\":true}");

            try
            {
                InicializarRepositorioGit(_destinoDir);
                RastrearArquivoGit(_destinoDir, "Config.json", "{\"A\":1}");
                RastrearArquivoGit(_destinoDir, "config.json", "{\"B\":2}");
                var menuDto = new MenuDTO(_comandoId, "Test", "arquivo", [new(arquivoOrigem, "config.json", true)], null, null);
                _repositorioJson.GetByIdAsync(_repositorioId).Returns(CriarRepositorio([menuDto]));

                var resultado = await _sut.ExecutarComandoMenu(CriarMenu());

                resultado.Should().BeTrue();
                ObterFlagGitArquivo(_destinoDir, "config.json").Should().Be('S');
                ObterFlagGitArquivo(_destinoDir, "Config.json").Should().NotBe('S');
            }
            finally
            {
                if (Directory.Exists(dirSrc))
                    Directory.Delete(dirSrc, true);
            }
        }

        [Fact]
        public async Task Deve_aplicar_skip_worktree_em_arquivo_com_acentos_e_espacos()
        {
            var dirSrc = Path.Combine(Path.GetTempPath(), "pmw-test-skip-acento-" + Guid.NewGuid());
            Directory.CreateDirectory(dirSrc);
            var arquivoOrigem = Path.Combine(dirSrc, "ação rápida.json");
            File.WriteAllText(arquivoOrigem, "{\"acento\":true}");
            const string relativo = "Configurações/ação rápida.json";

            try
            {
                InicializarRepositorioGit(_destinoDir);
                RastrearArquivoGit(_destinoDir, relativo, "{\"acento\":false}");
                var menuDto = new MenuDTO(_comandoId, "Test", "arquivo", [new(arquivoOrigem, "/Configurações", true)], null, null);
                _repositorioJson.GetByIdAsync(_repositorioId).Returns(CriarRepositorio([menuDto]));

                var resultado = await _sut.ExecutarComandoMenu(CriarMenu());

                resultado.Should().BeTrue();
                ObterFlagGitArquivo(_destinoDir, relativo).Should().Be('S');
                File.ReadAllText(_banco.CaminhoLog, Encoding.UTF8).Should().Contain(relativo);
            }
            finally
            {
                if (Directory.Exists(dirSrc))
                    Directory.Delete(dirSrc, true);
            }
        }

        [Fact]
        public async Task Deve_aplicar_skip_worktree_em_arquivo_com_colchetes_literal()
        {
            var dirSrc = Path.Combine(Path.GetTempPath(), "pmw-test-skip-glob-" + Guid.NewGuid());
            Directory.CreateDirectory(dirSrc);
            var arquivoOrigem = Path.Combine(dirSrc, "[local].json");
            File.WriteAllText(arquivoOrigem, "{\"glob\":true}");

            try
            {
                InicializarRepositorioGit(_destinoDir);
                RastrearArquivoGit(_destinoDir, "[local].json", "{\"glob\":false}");
                var menuDto = new MenuDTO(_comandoId, "Test", "arquivo", [new(arquivoOrigem, "", true)], null, null);
                _repositorioJson.GetByIdAsync(_repositorioId).Returns(CriarRepositorio([menuDto]));

                var resultado = await _sut.ExecutarComandoMenu(CriarMenu());

                resultado.Should().BeTrue();
                ObterFlagGitArquivo(_destinoDir, "[local].json").Should().Be('S');
            }
            finally
            {
                if (Directory.Exists(dirSrc))
                    Directory.Delete(dirSrc, true);
            }
        }

        [Fact]
        public async Task Deve_aplicar_skip_worktree_em_pasta_existente_com_ponto_e_barra_inicial()
        {
            var dirSrc = Path.Combine(Path.GetTempPath(), "pmw-test-skip-ponto-" + Guid.NewGuid());
            Directory.CreateDirectory(dirSrc);
            var arquivoOrigem = Path.Combine(dirSrc, "settings.json");
            File.WriteAllText(arquivoOrigem, "{\"v\":2}");

            try
            {
                InicializarRepositorioGit(_destinoDir);
                RastrearArquivoGit(_destinoDir, ".config/settings.json", "{\"v\":1}");
                var menuDto = new MenuDTO(_comandoId, "Test", "arquivo", [new(arquivoOrigem, "/.config", true)], null, null);
                _repositorioJson.GetByIdAsync(_repositorioId).Returns(CriarRepositorio([menuDto]));

                var resultado = await _sut.ExecutarComandoMenu(CriarMenu());

                resultado.Should().BeTrue();
                ObterFlagGitArquivo(_destinoDir, ".config/settings.json").Should().Be('S');
                File.ReadAllText(Path.Combine(_destinoDir, ".config", "settings.json")).Should().Be("{\"v\":2}");
            }
            finally
            {
                if (Directory.Exists(dirSrc))
                    Directory.Delete(dirSrc, true);
            }
        }

        [Fact]
        public async Task Deve_registrar_ignorado_sem_aplicar_skip_worktree_quando_arquivo_nao_rastreado()
        {
            var dirSrc = Path.Combine(Path.GetTempPath(), "pmw-test-skip-untracked-" + Guid.NewGuid());
            Directory.CreateDirectory(dirSrc);
            var arquivoOrigem = Path.Combine(dirSrc, "nao-rastreado.json");
            File.WriteAllText(arquivoOrigem, "{}");

            try
            {
                InicializarRepositorioGit(_destinoDir);
                var menuDto = new MenuDTO(_comandoId, "Test", "arquivo", [new(arquivoOrigem, "", true)], null, null);
                _repositorioJson.GetByIdAsync(_repositorioId).Returns(CriarRepositorio([menuDto]));

                var resultado = await _sut.ExecutarComandoMenu(CriarMenu());

                resultado.Should().BeTrue();
                File.Exists(Path.Combine(_destinoDir, "nao-rastreado.json")).Should().BeTrue();
                File.ReadAllText(_banco.CaminhoLog, Encoding.UTF8).Should().Contain("IGNORADO: arquivo não rastreado pelo git");
            }
            finally
            {
                if (Directory.Exists(dirSrc))
                    Directory.Delete(dirSrc, true);
            }
        }

        [Fact]
        public async Task Deve_registrar_erro_no_log_sem_lancar_excecao_quando_destino_nao_e_repositorio_git()
        {
            var dirSrc = Path.Combine(Path.GetTempPath(), "pmw-test-skip-sem-git-" + Guid.NewGuid());
            Directory.CreateDirectory(dirSrc);
            var arquivoOrigem = Path.Combine(dirSrc, "avulso.json");
            File.WriteAllText(arquivoOrigem, "{}");

            try
            {
                Directory.CreateDirectory(_destinoDir);
                var menuDto = new MenuDTO(_comandoId, "Test", "arquivo", [new(arquivoOrigem, "", true)], null, null);
                _repositorioJson.GetByIdAsync(_repositorioId).Returns(CriarRepositorio([menuDto]));

                var resultado = await _sut.ExecutarComandoMenu(CriarMenu());

                resultado.Should().BeTrue();
                File.Exists(Path.Combine(_destinoDir, "avulso.json")).Should().BeTrue();
                var log = File.ReadAllText(_banco.CaminhoLog, Encoding.UTF8);
                log.Should().Contain("rev-parse --show-toplevel");
                log.Should().Contain("ERRO (");
            }
            finally
            {
                if (Directory.Exists(dirSrc))
                    Directory.Delete(dirSrc, true);
            }
        }

        [Fact]
        public async Task Deve_bloquear_path_traversal_em_destino_de_arquivo()
        {
            var dirSrc = Path.Combine(Path.GetTempPath(), "pmw-test-traversal-" + Guid.NewGuid());
            Directory.CreateDirectory(dirSrc);
            var arquivoOrigem = Path.Combine(dirSrc, "segredo.txt");
            File.WriteAllText(arquivoOrigem, "conteudo");
            var caminhoEscapado = Path.GetFullPath(Path.Combine(_destinoDir, "..", "pmw-escapado.txt"));

            try
            {
                Directory.CreateDirectory(_destinoDir);
                var menuDto = new MenuDTO(_comandoId, "Test", "arquivo", [new(arquivoOrigem, "../pmw-escapado.txt", false)], null, null);
                _repositorioJson.GetByIdAsync(_repositorioId).Returns(CriarRepositorio([menuDto]));

                var resultado = await _sut.ExecutarComandoMenu(CriarMenu());

                resultado.Should().BeTrue();
                File.Exists(caminhoEscapado).Should().BeFalse();
                File.ReadAllText(_banco.CaminhoLog, Encoding.UTF8).Should().Contain("ERRO: destino fora do diretório permitido");
            }
            finally
            {
                if (Directory.Exists(dirSrc))
                    Directory.Delete(dirSrc, true);
                if (File.Exists(caminhoEscapado))
                    File.Delete(caminhoEscapado);
            }
        }
    }

    [Collection("PathHelper")]
    public class ObterHistoricoComandos : ComandoServiceTests, IDisposable
    {
        private readonly EscopoBancoTemporario _banco = new();

        public void Dispose() => _banco.Dispose();

        [Fact]
        public void Deve_retornar_lista_vazia_quando_arquivo_de_log_nao_existe()
        {
            var resultado = _sut.ObterHistoricoComandos();

            resultado.Should().BeEmpty();
        }

        [Fact]
        public void Deve_mascarar_tokens_e_credenciais_no_historico()
        {
            File.WriteAllLines(_banco.CaminhoLog,
            [
                "[2026-12-21 10:00:00] SOLICITADO - export GH_TOKEN=\"ghp_segredo123\"; git status",
                "[2026-12-21 10:01:00] SOLICITADO - $env:GH_TOKEN=\"ghp_win456\"; curl -H \"Authorization: Bearer abc.def.ghi\"",
                "[2026-12-21 10:02:00] SOLICITADO - git clone https://x-access-token:ghp_url789@github.com/org/repo.git"
            ], Encoding.UTF8);

            var resultado = _sut.ObterHistoricoComandos();

            resultado.Should().HaveCount(3);
            resultado.Should().OnlyContain(item =>
                !item.Descricao.Contains("ghp_")
                && !item.LinhaOriginal.Contains("ghp_")
                && !item.Descricao.Contains("abc.def.ghi")
                && !item.LinhaOriginal.Contains("abc.def.ghi"));
            resultado[0].Descricao.Should().Contain("x-access-token:***@");
            resultado[1].Descricao.Should().Contain("Authorization: Bearer ***");
            resultado[2].Descricao.Should().Contain("GH_TOKEN=\"***");
        }

        [Fact]
        public void Deve_retornar_lista_vazia_quando_arquivo_de_log_contem_apenas_linhas_em_branco()
        {
            File.WriteAllText(_banco.CaminhoLog, "\n   \n\t\r\n", Encoding.UTF8);

            var resultado = _sut.ObterHistoricoComandos();

            resultado.Should().BeEmpty();
        }

        [Fact]
        public void Deve_retornar_registros_em_ordem_reversa_com_campos_preenchidos()
        {
            const string primeira = "[2026-12-21 09:00:00] OK - comando um";
            const string segunda = "[2026-12-21 09:01:00] SOLICITADO - comando dois";
            File.WriteAllLines(_banco.CaminhoLog, [primeira, "", segunda], Encoding.UTF8);

            var resultado = _sut.ObterHistoricoComandos();

            resultado.Should().HaveCount(2);
            resultado[0].Should().Be(new HistoricoComandoResponseDTO("2026-12-21 09:01:00", "SOLICITADO", "comando dois", segunda));
            resultado[1].Should().Be(new HistoricoComandoResponseDTO("2026-12-21 09:00:00", "OK", "comando um", primeira));
        }

        [Fact]
        public void Deve_preservar_perfil_no_status_e_hifens_na_descricao()
        {
            const string linha = "[2026-12-21 10:15:30] SOLICITADO [Perfil: PowerShell] - git commit -m \"a - b\"";
            File.WriteAllText(_banco.CaminhoLog, linha + Environment.NewLine, Encoding.UTF8);

            var resultado = _sut.ObterHistoricoComandos();

            resultado.Should().ContainSingle();
            resultado[0].Data.Should().Be("2026-12-21 10:15:30");
            resultado[0].Status.Should().Be("SOLICITADO [Perfil: PowerShell]");
            resultado[0].Descricao.Should().Be("git commit -m \"a - b\"");
            resultado[0].LinhaOriginal.Should().Be(linha);
        }

        [Fact]
        public void Deve_parsear_linha_com_descricao_vazia()
        {
            const string linha = "[2026-12-21 10:20:00] OK - ";
            File.WriteAllText(_banco.CaminhoLog, linha + Environment.NewLine, Encoding.UTF8);

            var resultado = _sut.ObterHistoricoComandos();

            resultado.Should().ContainSingle();
            resultado[0].Data.Should().Be("2026-12-21 10:20:00");
            resultado[0].Status.Should().Be("OK");
            resultado[0].Descricao.Should().BeEmpty();
            resultado[0].LinhaOriginal.Should().Be(linha);
        }

        [Theory]
        [InlineData("linha legada sem colchetes")]
        [InlineData(" [2026-12-21 10:00:00] OK - espaco inicial")]
        [InlineData("[sem-fechamento OK - comando")]
        public void Deve_retornar_linha_malformada_com_data_e_status_vazios(string linha)
        {
            File.WriteAllText(_banco.CaminhoLog, linha + Environment.NewLine, Encoding.UTF8);

            var resultado = _sut.ObterHistoricoComandos();

            resultado.Should().ContainSingle();
            resultado[0].Should().Be(new HistoricoComandoResponseDTO(string.Empty, string.Empty, linha, linha));
        }

        [Fact]
        public void Deve_preservar_acentos_utf8_ao_ler_historico()
        {
            const string linha = "[2026-12-21 11:00:00] IGNORADO: arquivo não rastreado pelo git - skip-worktree \"Configurações/ação rápida.json\"";
            File.WriteAllText(_banco.CaminhoLog, linha + Environment.NewLine, Encoding.UTF8);

            var resultado = _sut.ObterHistoricoComandos();

            resultado.Should().ContainSingle();
            resultado[0].Status.Should().Be("IGNORADO: arquivo não rastreado pelo git");
            resultado[0].Descricao.Should().Be("skip-worktree \"Configurações/ação rápida.json\"");
        }

        [Fact]
        public void Deve_ler_historico_mesmo_com_arquivo_aberto_para_escrita()
        {
            using var escritor = new FileStream(_banco.CaminhoLog, FileMode.Create, FileAccess.Write, FileShare.ReadWrite);
            using var writer = new StreamWriter(escritor, Encoding.UTF8) { AutoFlush = true };
            writer.WriteLine("[2026-12-21 12:00:00] OK - comando concorrente");

            var resultado = _sut.ObterHistoricoComandos();

            resultado.Should().ContainSingle();
            resultado[0].Descricao.Should().Be("comando concorrente");
        }
    }

    [Collection("PathHelper")]
    public class RemoverSkipWorktree : ComandoServiceTests, IDisposable
    {
        private readonly EscopoBancoTemporario _banco = new();

        public void Dispose() => _banco.Dispose();

        [Fact]
        public void Deve_retornar_mensagem_quando_diretorio_nao_e_repositorio_git()
        {
            var dir = Path.Combine(Path.GetTempPath(), "pmw-remover-sem-git-" + Guid.NewGuid());
            Directory.CreateDirectory(dir);

            try
            {
                var resultado = ComandoService.RemoverSkipWorktree(dir);

                resultado.Should().ContainSingle();
                resultado[0].Should().StartWith("Diretório não é um repositório git:");
            }
            finally
            {
                if (Directory.Exists(dir))
                    Directory.Delete(dir, true);
            }
        }

        [Fact]
        public void Deve_retornar_mensagem_quando_nenhum_arquivo_possui_skip_worktree()
        {
            var repo = Path.Combine(Path.GetTempPath(), "pmw-remover-vazio-" + Guid.NewGuid());

            try
            {
                InicializarRepositorioGit(repo);
                RastrearArquivoGit(repo, "normal.txt", "conteudo", skipWorktree: false);

                var resultado = ComandoService.RemoverSkipWorktree(repo);

                resultado.Should().Equal("Nenhum arquivo com skip-worktree encontrado");
            }
            finally
            {
                if (Directory.Exists(repo))
                    Directory.Delete(repo, true);
            }
        }

        [Fact]
        public void Deve_remover_skip_worktree_de_arquivo_com_acentos_e_espacos_sem_escape_octal()
        {
            var repo = Path.Combine(Path.GetTempPath(), "pmw-remover-acento-" + Guid.NewGuid());
            const string relativo = "Configurações/ação rápida.json";

            try
            {
                InicializarRepositorioGit(repo);
                RastrearArquivoGit(repo, relativo, "{}", skipWorktree: true);

                var resultado = ComandoService.RemoverSkipWorktree(repo);

                ObterFlagGitArquivo(repo, relativo).Should().NotBe('S');
                resultado.Should().Equal($"{relativo}: OK");
                var log = File.ReadAllText(_banco.CaminhoLog, Encoding.UTF8);
                log.Should().Contain($"update-index --no-skip-worktree -- \"{relativo}\"");
                log.Should().Contain("RESUMO");
            }
            finally
            {
                if (Directory.Exists(repo))
                    Directory.Delete(repo, true);
            }
        }

        [Fact]
        public void Deve_remover_skip_worktree_de_arquivo_iniciando_com_hifen_e_com_colchetes()
        {
            var repo = Path.Combine(Path.GetTempPath(), "pmw-remover-especial-" + Guid.NewGuid());

            try
            {
                InicializarRepositorioGit(repo);
                RastrearArquivoGit(repo, "-config.txt", "a", skipWorktree: true);
                RastrearArquivoGit(repo, "[dev].json", "b", skipWorktree: true);

                var resultado = ComandoService.RemoverSkipWorktree(repo);

                ObterFlagGitArquivo(repo, "-config.txt").Should().NotBe('S');
                ObterFlagGitArquivo(repo, "[dev].json").Should().NotBe('S');
                resultado.Should().BeEquivalentTo(["-config.txt: OK", "[dev].json: OK"]);
            }
            finally
            {
                if (Directory.Exists(repo))
                    Directory.Delete(repo, true);
            }
        }

        [Fact]
        public void Deve_remover_skip_worktree_apenas_dos_arquivos_marcados()
        {
            var repo = Path.Combine(Path.GetTempPath(), "pmw-remover-misto-" + Guid.NewGuid());

            try
            {
                InicializarRepositorioGit(repo);
                RastrearArquivoGit(repo, "ignorado.txt", "a", skipWorktree: true);
                RastrearArquivoGit(repo, "rastreado.txt", "b", skipWorktree: false);

                var resultado = ComandoService.RemoverSkipWorktree(repo);

                ObterFlagGitArquivo(repo, "ignorado.txt").Should().NotBe('S');
                ObterFlagGitArquivo(repo, "rastreado.txt").Should().Be('H');
                resultado.Should().Equal("ignorado.txt: OK");
            }
            finally
            {
                if (Directory.Exists(repo))
                    Directory.Delete(repo, true);
            }
        }
    }

    private static void InicializarRepositorioGit(string caminho)
    {
        Directory.CreateDirectory(caminho);
        ExecutarGitTeste(caminho, "init");
        ExecutarGitTeste(caminho, "config", "user.email", "teste@pmw.local");
        ExecutarGitTeste(caminho, "config", "user.name", "PMW Teste");
    }

    private static void RastrearArquivoGit(string repositorio, string caminhoRelativo, string conteudo = "conteudo", bool skipWorktree = false)
    {
        var caminhoCompleto = Path.Combine(repositorio, caminhoRelativo);
        var diretorio = Path.GetDirectoryName(caminhoCompleto)!;
        if (!Directory.Exists(diretorio))
            Directory.CreateDirectory(diretorio);

        File.WriteAllText(caminhoCompleto, conteudo, Encoding.UTF8);
        ExecutarGitTeste(repositorio, "add", "--", caminhoRelativo);
        if (skipWorktree)
            ExecutarGitTeste(repositorio, "update-index", "--skip-worktree", "--", caminhoRelativo);
    }

    private static string ExecutarGitTeste(string diretorio, params string[] argumentos)
    {
        var inicioProcesso = new ProcessStartInfo
        {
            FileName = "git",
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            StandardOutputEncoding = Encoding.UTF8,
            StandardErrorEncoding = Encoding.UTF8,
            UseShellExecute = false,
            CreateNoWindow = true
        };

        inicioProcesso.ArgumentList.Add("-c");
        inicioProcesso.ArgumentList.Add("core.quotepath=false");
        inicioProcesso.ArgumentList.Add("-C");
        inicioProcesso.ArgumentList.Add(diretorio);
        foreach (var argumento in argumentos)
            inicioProcesso.ArgumentList.Add(argumento);

        using var processo = Process.Start(inicioProcesso)!;
        var saida = processo.StandardOutput.ReadToEnd();
        processo.StandardError.ReadToEnd();
        processo.WaitForExit();
        return saida;
    }

    private static char ObterFlagGitArquivo(string repositorio, string caminhoRelativo) =>
        ExecutarGitTeste(repositorio, "ls-files", "-v")
            .Split('\n', StringSplitOptions.RemoveEmptyEntries)
            .First(linha => string.Equals(linha[2..].Trim(), caminhoRelativo, StringComparison.Ordinal))[0];

    [Collection("PathHelper")]
    public class RemoverSkipWorktreeDaPasta : ComandoServiceTests, IDisposable
    {
        private readonly EscopoBancoTemporario _banco = new();

        public void Dispose() => _banco.Dispose();
        [Fact]
        public void Deve_retornar_mensagem_quando_diretorio_nao_existe()
        {
            var diretorio = Path.Combine(Path.GetTempPath(), "pmw-skip-inexistente-" + Guid.NewGuid());

            var resultado = ComandoService.RemoverSkipWorktreeDaPasta(
                new ReverterSkipWorktreeRequestDTO(diretorio));

            resultado.Should().ContainSingle();
            resultado[0].Should().StartWith("Diretório não encontrado");
        }

        [Fact]
        public void Deve_reverter_skip_worktree_em_repositorio_aninhado()
        {
            var raiz = Path.Combine(Path.GetTempPath(), "pmw-skip-subdir-" + Guid.NewGuid());
            var repositorio = Path.Combine(raiz, "meu-repo", "sub");
            CriarRepositorioComSkipWorktree(repositorio);

            try
            {
                var resultado = ComandoService.RemoverSkipWorktreeDaPasta(
                    new ReverterSkipWorktreeRequestDTO(raiz));

                ObterFlagGit(repositorio, "arquivo.txt").Should().NotBe('S');
                resultado.Should().Contain(r => r.Contains("OK"));
            }
            finally
            {
                if (Directory.Exists(raiz))
                    Directory.Delete(raiz, true);
            }
        }

        [Fact]
        public void Deve_reverter_skip_worktree_no_clone_principal_quando_sem_subdiretorio_e_sem_workspace()
        {
            var raiz = Path.Combine(Path.GetTempPath(), "pmw-skip-clone-" + Guid.NewGuid());
            var repositorio = Path.Combine(raiz, "meu-repo");
            CriarRepositorioComSkipWorktree(repositorio);

            try
            {
                var resultado = ComandoService.RemoverSkipWorktreeDaPasta(
                    new ReverterSkipWorktreeRequestDTO(raiz));

                ObterFlagGit(repositorio, "arquivo.txt").Should().NotBe('S');
                resultado.Should().Contain(r => r.Contains("OK"));
            }
            finally
            {
                if (Directory.Exists(raiz))
                    Directory.Delete(raiz, true);
            }
        }

        [Fact]
        public void Deve_reverter_apenas_pastas_que_sao_repositorio()
        {
            var raiz = Path.Combine(Path.GetTempPath(), "pmw-skip-workspace-" + Guid.NewGuid());
            var comGit = Path.Combine(raiz, "com-git");
            var semGit = Path.Combine(raiz, "sem-git");
            CriarRepositorioComSkipWorktree(comGit);
            Directory.CreateDirectory(semGit);

            try
            {
                var resultado = ComandoService.RemoverSkipWorktreeDaPasta(
                    new ReverterSkipWorktreeRequestDTO(raiz));

                ObterFlagGit(comGit, "arquivo.txt").Should().NotBe('S');
                resultado.Should().ContainSingle(r => r.Contains("OK"));
                resultado.Should().NotContain(r => r.Contains("não é um repositório git"));
            }
            finally
            {
                if (Directory.Exists(raiz))
                    Directory.Delete(raiz, true);
            }
        }

        [Fact]
        public void Deve_retornar_mensagem_padrao_quando_nenhum_repositorio_encontrado()
        {
            var raiz = Path.Combine(Path.GetTempPath(), "pmw-skip-workspace-vazio-" + Guid.NewGuid());
            Directory.CreateDirectory(Path.Combine(raiz, "sem-git"));

            try
            {
                var resultado = ComandoService.RemoverSkipWorktreeDaPasta(
                    new ReverterSkipWorktreeRequestDTO(raiz));

                resultado.Should().ContainSingle();
                resultado[0].Should().StartWith("Nenhum repositório git encontrado");
            }
            finally
            {
                if (Directory.Exists(raiz))
                    Directory.Delete(raiz, true);
            }
        }

        private static void CriarRepositorioComSkipWorktree(string caminho)
        {
            Directory.CreateDirectory(caminho);
            ExecutarGit(caminho, "init");
            ExecutarGit(caminho, "config user.email teste@pmw.local");
            ExecutarGit(caminho, "config user.name PMW Teste");
            File.WriteAllText(Path.Combine(caminho, "arquivo.txt"), "conteudo");
            ExecutarGit(caminho, "add arquivo.txt");
            ExecutarGit(caminho, "update-index --skip-worktree arquivo.txt");
        }

        private static void ExecutarGit(string diretorio, string argumentos)
        {
            var inicioProcesso = new ProcessStartInfo
            {
                FileName = "git",
                Arguments = $"-C \"{diretorio}\" {argumentos}",
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true
            };

            using var processo = Process.Start(inicioProcesso)!;
            processo.StandardOutput.ReadToEnd();
            processo.StandardError.ReadToEnd();
            processo.WaitForExit();
        }

        private static char ObterFlagGit(string repositorio, string arquivo)
        {
            var inicioProcesso = new ProcessStartInfo
            {
                FileName = "git",
                Arguments = $"-C \"{repositorio}\" ls-files -v",
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true
            };

            using var processo = Process.Start(inicioProcesso)!;
            var saida = processo.StandardOutput.ReadToEnd();
            processo.StandardError.ReadToEnd();
            processo.WaitForExit();

            return saida
                .Split('\n', StringSplitOptions.RemoveEmptyEntries)
                .First(linha => linha.EndsWith(arquivo, StringComparison.Ordinal))[0];
        }
    }
}
