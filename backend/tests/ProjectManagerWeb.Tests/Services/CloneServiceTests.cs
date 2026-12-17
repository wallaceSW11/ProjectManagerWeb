using ProjectManagerWeb.src.DTOs;
using ProjectManagerWeb.src.Services;

namespace ProjectManagerWeb.Tests.Services;

public class CloneServiceTests
{
    private readonly IGitCommandRunner _gitRunner = Substitute.For<IGitCommandRunner>();
    private readonly RepositorioJsonService _repositorioJson = Substitute.For<RepositorioJsonService>();
    private readonly CloneService _sut;

    public CloneServiceTests()
    {
        _sut = new CloneService(_repositorioJson, _gitRunner);
    }

    public class VerificarBranchExisteAsync : CloneServiceTests
    {
        [Fact]
        public async Task Deve_retornar_false_com_mensagem_do_git_quando_git_falha()
        {
            _gitRunner.RunAsync(Arg.Any<string>(), Arg.Any<string>())
                .Returns(new ComandoResultado(string.Empty, "fatal: not found", 128));

            var (existe, erro) = await _sut.VerificarBranchExisteAsync("url", "branch");

            existe.Should().BeFalse();
            erro.Should().Be("fatal: not found");
        }

        [Fact]
        public async Task Deve_retornar_false_com_mensagem_padrao_quando_git_falha_sem_mensagem()
        {
            _gitRunner.RunAsync(Arg.Any<string>(), Arg.Any<string>())
                .Returns(new ComandoResultado(string.Empty, string.Empty, 1));

            var (existe, erro) = await _sut.VerificarBranchExisteAsync("url", "branch");

            existe.Should().BeFalse();
            erro.Should().Be("Falha ao consultar repositório remoto");
        }

        [Fact]
        public async Task Deve_retornar_false_sem_mensagem_quando_branch_nao_existe()
        {
            _gitRunner.RunAsync(Arg.Any<string>(), Arg.Any<string>())
                .Returns(new ComandoResultado(string.Empty, string.Empty, 0));

            var (existe, erro) = await _sut.VerificarBranchExisteAsync("url", "branch");

            existe.Should().BeFalse();
            erro.Should().BeNull();
        }

        [Fact]
        public async Task Deve_retornar_true_quando_branch_existe()
        {
            _gitRunner.RunAsync(Arg.Any<string>(), Arg.Any<string>())
                .Returns(new ComandoResultado("abc123\thead", string.Empty, 0));

            var (existe, erro) = await _sut.VerificarBranchExisteAsync("url", "branch");

            existe.Should().BeTrue();
            erro.Should().BeNull();
        }
    }

    public class DetectarBranchPrincipalAsync : CloneServiceTests
    {
        [Fact]
        public async Task Deve_retornar_vazio_quando_git_falha_ao_consultar()
        {
            _gitRunner.RunAsync(Arg.Any<string>(), Arg.Any<string>())
                .Returns(new ComandoResultado(string.Empty, string.Empty, 1));

            var resultado = await _sut.DetectarBranchPrincipalAsync("url");

            resultado.Should().BeEmpty();
        }

        [Fact]
        public async Task Deve_retornar_vazio_quando_remoto_nao_tem_head()
        {
            _gitRunner.RunAsync(Arg.Any<string>(), Arg.Any<string>())
                .Returns(new ComandoResultado("abc123\thead", string.Empty, 0));

            var resultado = await _sut.DetectarBranchPrincipalAsync("url");

            resultado.Should().BeEmpty();
        }

        [Fact]
        public async Task Deve_retornar_main_quando_branch_padrao_eh_main()
        {
            _gitRunner.RunAsync(Arg.Any<string>(), Arg.Any<string>())
                .Returns(new ComandoResultado("ref: refs/heads/main\tHEAD", string.Empty, 0));

            var resultado = await _sut.DetectarBranchPrincipalAsync("url");

            resultado.Should().Be("main");
        }

        [Fact]
        public async Task Deve_retornar_develop_quando_branch_padrao_eh_develop()
        {
            _gitRunner.RunAsync(Arg.Any<string>(), Arg.Any<string>())
                .Returns(new ComandoResultado("ref: refs/heads/develop\tHEAD\nabc123\thead", string.Empty, 0));

            var resultado = await _sut.DetectarBranchPrincipalAsync("url");

            resultado.Should().Be("develop");
        }
    }

    public class EhBranchBase : CloneServiceTests
    {
        [Theory]
        [InlineData("main", true)]
        [InlineData("master", true)]
        [InlineData("develop", true)]
        [InlineData("dev", true)]
        [InlineData("feature/nova", false)]
        [InlineData("fix/bug", false)]
        [InlineData("release", false)]
        public void Deve_considerar_base_apenas_main_master_develop_dev(string branch, bool esperado)
        {
            CloneService.EhBranchBase(branch).Should().Be(esperado);
        }
    }

    public class MontarScript : CloneServiceTests
    {
        private static CloneRequestDTO CriarClone(string branch, string tipo = "feature", bool criarBranchRemoto = false, bool historicoCompleto = false)
            => new("/raiz", "FAT-123", "descricao", tipo, branch, Guid.NewGuid(), criarBranchRemoto, false, false, historicoCompleto);

        [Fact]
        public void Deve_gerar_clone_com_filter_e_single_branch_quando_branch_base()
        {
            var clone = CriarClone("main");

            var script = CloneService.MontarScript("/raiz/FAT-123_descricao", "url", "repo", clone);

            script.Should().Contain("git clone --filter=blob:none --single-branch --branch main \"url\"");
            script.Should().Contain("cd \"/raiz/FAT-123_descricao\"");
            script.Should().Contain("cd \"repo\"");
        }

        [Fact]
        public void Deve_clonar_main_primeiro_e_depois_fazer_fetch_quando_branch_nao_eh_base()
        {
            var clone = CriarClone("feature/nova");

            var script = CloneService.MontarScript("/raiz/FAT-123_descricao", "url", "repo", clone, "main");

            script.Should().Contain("git clone --filter=blob:none --single-branch --branch main \"url\"");
            script.Should().Contain("git fetch origin feature/nova");
            script.Should().Contain("git checkout -b feature/nova FETCH_HEAD");
        }

        [Fact]
        public void Nao_deve_usar_filter_quando_historico_completo()
        {
            var clone = CriarClone("main", historicoCompleto: true);

            var script = CloneService.MontarScript("/raiz/FAT-123_descricao", "url", "repo", clone);

            script.Should().NotContain("--filter=blob:none");
            script.Should().Contain("git clone --branch main");
        }

        [Fact]
        public void Deve_criar_branch_com_apenas_codigo_quando_tipo_eh_nenhum()
        {
            var clone = CriarClone("main", "nenhum", criarBranchRemoto: true);

            var script = CloneService.MontarScript("/raiz/FAT-123_descricao", "url", "repo", clone);

            script.Should().Contain("git checkout -b FAT-123");
        }

        [Fact]
        public void Deve_criar_branch_com_prefixo_do_tipo_quando_tipo_informado()
        {
            var clone = CriarClone("main", "feature", criarBranchRemoto: true);

            var script = CloneService.MontarScript("/raiz/FAT-123_descricao", "url", "repo", clone);

            script.Should().Contain("git checkout -b feature/FAT-123");
        }

        [Fact]
        public void Nao_deve_gerar_checkout_quando_nao_deve_criar_branch_remoto()
        {
            var clone = CriarClone("main");

            var script = CloneService.MontarScript("/raiz/FAT-123_descricao", "url", "repo", clone);

            script.Should().NotContain("git checkout -b");
        }

        [Fact]
        public void Deve_adicionar_fetch_das_branches_adicionais_quando_branch_base()
        {
            var clone = CriarClone("main");

            var script = CloneService.MontarScript("/raiz/FAT-123_descricao", "url", "repo", clone, "", ["staging"]);

            script.Should().Contain("git clone --filter=blob:none --single-branch --branch main \"url\"");
            script.Should().Contain("git fetch origin refs/heads/staging:refs/remotes/origin/staging");
        }

        [Fact]
        public void Nao_deve_adicionar_fetch_de_extra_quando_extra_igual_a_branch_clonada()
        {
            var clone = CriarClone("main");

            var script = CloneService.MontarScript("/raiz/FAT-123_descricao", "url", "repo", clone, "", ["main"]);

            script.Should().NotContain("git fetch origin");
        }

        [Fact]
        public void Nao_deve_adicionar_fetch_de_extra_quando_extra_igual_a_branch_principal()
        {
            var clone = CriarClone("feature/nova");

            var script = CloneService.MontarScript("/raiz/FAT-123_descricao", "url", "repo", clone, "main", ["main"]);

            script.Should().NotContain("git fetch origin refs/heads/main:refs/remotes/origin/main");
        }

        [Fact]
        public void Deve_adicionar_fetch_de_extra_quando_extra_diferente_da_branch_principal()
        {
            var clone = CriarClone("feature/nova");

            var script = CloneService.MontarScript("/raiz/FAT-123_descricao", "url", "repo", clone, "main", ["staging"]);

            script.Should().Contain("git fetch origin refs/heads/staging:refs/remotes/origin/staging");
        }

        [Fact]
        public void Nao_deve_adicionar_fetch_de_extras_quando_historico_completo()
        {
            var clone = CriarClone("main", historicoCompleto: true);

            var script = CloneService.MontarScript("/raiz/FAT-123_descricao", "url", "repo", clone, "", ["staging"]);

            script.Should().NotContain("git fetch origin");
        }

        [Fact]
        public void Deve_adicionar_fetch_de_extra_uma_vez_quando_extras_duplicadas_e_vazias()
        {
            var clone = CriarClone("main");

            var script = CloneService.MontarScript("/raiz/FAT-123_descricao", "url", "repo", clone, "", ["staging", "", "staging", null!]);

            script.Split("git fetch origin").Length.Should().Be(2);
        }

        [Fact]
        public void Deve_criar_branch_local_a_partir_de_origin_apos_fetch_quando_clone_parcial_com_branch_extra()
        {
            var clone = CriarClone("main");

            var script = CloneService.MontarScript("/raiz/FAT-123_descricao", "url", "repo", clone, "", ["staging"]);

            var trechoFetch = "git fetch origin refs/heads/staging:refs/remotes/origin/staging; ";
            var trechoBranch = "git branch staging origin/staging; ";
            script.Should().Contain(trechoFetch);
            script.Should().Contain(trechoBranch);
            script.IndexOf(trechoBranch, StringComparison.Ordinal)
                .Should().BeGreaterThan(script.IndexOf(trechoFetch, StringComparison.Ordinal));
        }

        [Fact]
        public void Deve_criar_branch_local_sem_fetch_para_extra_quando_historico_completo()
        {
            var clone = CriarClone("main", historicoCompleto: true);

            var script = CloneService.MontarScript("/raiz/FAT-123_descricao", "url", "repo", clone, "", ["staging"]);

            script.Should().NotContain("git fetch origin");
            script.Should().Contain("git branch staging origin/staging; ");
        }

        [Fact]
        public void Nao_deve_criar_branch_local_para_extra_quando_igual_a_branch_clonada()
        {
            var clone = CriarClone("main");

            var script = CloneService.MontarScript("/raiz/FAT-123_descricao", "url", "repo", clone, "", ["main"]);

            script.Should().NotContain("git branch main origin/main");
        }

        [Fact]
        public void Nao_deve_criar_branch_local_para_extra_quando_igual_a_branch_principal()
        {
            var clone = CriarClone("feature/nova");

            var script = CloneService.MontarScript("/raiz/FAT-123_descricao", "url", "repo", clone, "main", ["main"]);

            script.Should().NotContain("git branch main origin/main");
        }

        [Fact]
        public void Deve_gerar_fetch_e_branch_local_para_multiplas_extras_distintas_em_ordem()
        {
            var clone = CriarClone("main");

            var script = CloneService.MontarScript("/raiz/FAT-123_descricao", "url", "repo", clone, "", ["develop", "staging", "develop"]);

            var indiceDevelop = script.IndexOf("git branch develop origin/develop; ", StringComparison.Ordinal);
            var indiceStaging = script.IndexOf("git branch staging origin/staging; ", StringComparison.Ordinal);
            indiceDevelop.Should().BeGreaterThan(-1);
            indiceStaging.Should().BeGreaterThan(indiceDevelop);
            script.Split("git branch develop origin/develop; ").Length.Should().Be(2);
        }

        [Fact]
        public void Deve_anexar_comando_apos_clone_no_final_do_script()
        {
            var clone = CriarClone("main");

            var script = CloneService.MontarScript("/raiz/FAT-123_descricao", "url", "repo", clone, "", null, "git submodule update --init themes");

            script.Should().EndWith("git submodule update --init themes; ");
            script.IndexOf("git submodule update --init themes").Should().BeGreaterThan(script.IndexOf("cd \"repo\""));
        }

        [Fact]
        public void Deve_trim_comando_apos_clone()
        {
            var clone = CriarClone("main");

            var script = CloneService.MontarScript("/raiz/FAT-123_descricao", "url", "repo", clone, "", null, "  git submodule update --init themes  ");

            script.Should().EndWith("git submodule update --init themes; ");
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("   ")]
        public void Nao_deve_anexar_comando_quando_vazio(string? comando)
        {
            var clone = CriarClone("main");

            var comandoVazio = CloneService.MontarScript("/raiz/FAT-123_descricao", "url", "repo", clone, "", null, comando);

            var semParametro = CloneService.MontarScript("/raiz/FAT-123_descricao", "url", "repo", clone);

            comandoVazio.Should().Be(semParametro);
        }
    }

    public class FiltrarWarnings : CloneServiceTests
    {
        [Fact]
        public void Deve_retornar_vazio_quando_stderr_eh_vazio()
        {
            var resultado = GitCommandRunner.FiltrarWarnings(string.Empty);

            resultado.Should().BeEmpty();
        }

        [Fact]
        public void Deve_remover_linhas_de_environment_variable()
        {
            var stderr = "Environment variable $HOME not set\nreal error message";

            var resultado = GitCommandRunner.FiltrarWarnings(stderr);

            resultado.Should().Be("real error message");
        }

        [Fact]
        public void Deve_retornar_mesmo_texto_quando_nao_tem_environment_variable()
        {
            var stderr = "error: something went wrong";

            var resultado = GitCommandRunner.FiltrarWarnings(stderr);

            resultado.Should().Be("error: something went wrong");
        }
    }

    public class ObterBranchesExtras : CloneServiceTests
    {
        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("   ")]
        public void Deve_retornar_lista_vazia_quando_branch_base_e_adicionais_nulos_ou_vazios(string? branchBase)
        {
            var resultado = CloneService.ObterBranchesExtras(branchBase, ["", "   ", null!]);

            resultado.Should().BeEmpty();
        }

        [Fact]
        public void Deve_retornar_apenas_branch_base_com_trim_quando_adicionais_nulo()
        {
            var resultado = CloneService.ObterBranchesExtras("  main  ", null);

            resultado.Should().Equal("main");
        }

        [Fact]
        public void Deve_combinar_branch_base_e_adicionais_com_trim_ignorando_itens_vazios()
        {
            var resultado = CloneService.ObterBranchesExtras(" main ", ["  develop ", "", "   ", null!, "staging  "]);

            resultado.Should().Equal("main", "develop", "staging");
        }

        [Fact]
        public void Deve_deduplicar_branches_preservando_primeira_ocorrencia()
        {
            var resultado = CloneService.ObterBranchesExtras("main", [" main ", "staging", "staging ", "develop"]);

            resultado.Should().Equal("main", "staging", "develop");
        }

        [Theory]
        [InlineData("-flag")]
        [InlineData("main;rm -rf /")]
        [InlineData("feat/../main")]
        [InlineData("branch com espaco")]
        public void Deve_ignorar_branches_com_caracteres_inseguros(string branchInvalida)
        {
            var resultado = CloneService.ObterBranchesExtras(branchInvalida, ["develop", branchInvalida]);

            resultado.Should().Equal("develop");
        }
    }

    public class Clonar : CloneServiceTests, IDisposable
    {
        private readonly string _diretorioRaiz = Path.Combine(Path.GetTempPath(), "pmw-tests-" + Guid.NewGuid());

        public Clonar()
        {
            Directory.CreateDirectory(_diretorioRaiz);
        }

        public void Dispose()
        {
            if (Directory.Exists(_diretorioRaiz))
                Directory.Delete(_diretorioRaiz, true);
        }

        [Fact]
        public async Task Deve_retornar_false_quando_repositorio_nao_encontrado()
        {
            var repoId = Guid.NewGuid();
            _repositorioJson.GetByIdAsync(repoId).Returns((RepositorioRequestDTO?)null);
            var clone = new CloneRequestDTO(_diretorioRaiz, "PMW-1", "teste clone", "feature", "main", repoId, false, false, false);

            var resultado = await _sut.Clonar(clone);

            resultado.Should().BeFalse();
            Directory.Exists(Path.Combine(_diretorioRaiz, "PMW-1_teste_clone")).Should().BeTrue();
        }

        [Fact]
        public async Task Deve_lancar_excecao_com_erro_remoto_quando_branch_nao_existe_no_remoto()
        {
            var repoId = Guid.NewGuid();
            var repo = new RepositorioRequestDTO(repoId, "https://github.com/org/repo.git", "repo", "Repo", null, "main", [], null, null, null);
            _repositorioJson.GetByIdAsync(repoId).Returns(repo);
            _gitRunner.RunAsync(Arg.Any<string>(), Arg.Any<string?>())
                .Returns(new ComandoResultado(string.Empty, "fatal: repository not found", 128));
            var clone = new CloneRequestDTO(_diretorioRaiz, "PMW-2", "branch invalida", "feature", "feature/inexistente", repoId, false, false, false);

            var act = () => _sut.Clonar(clone);

            await act.Should().ThrowAsync<Exception>()
                .WithMessage("Branch 'feature/inexistente' não encontrada no remote. fatal: repository not found");
        }

        [Fact]
        public async Task Deve_lancar_excecao_padrao_quando_branch_nao_existe_no_remoto_sem_mensagem_erro()
        {
            var repoId = Guid.NewGuid();
            var repo = new RepositorioRequestDTO(repoId, "https://github.com/org/repo.git", "repo", "Repo", null, "main", [], null, null, null);
            _repositorioJson.GetByIdAsync(repoId).Returns(repo);
            _gitRunner.RunAsync(Arg.Any<string>(), Arg.Any<string?>())
                .Returns(new ComandoResultado(string.Empty, string.Empty, 0));
            var clone = new CloneRequestDTO(_diretorioRaiz, "PMW-3", "sem branch", "feature", "feature/ausente", repoId, false, false, false);

            var act = () => _sut.Clonar(clone);

            await act.Should().ThrowAsync<Exception>()
                .WithMessage("Branch 'feature/ausente' não encontrada no remote.");
        }
    }
}
