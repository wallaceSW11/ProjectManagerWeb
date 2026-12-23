using Microsoft.AspNetCore.Mvc;
using ProjectManagerWeb.src.DTOs;
using ProjectManagerWeb.src.Services;

namespace ProjectManagerWeb.src.Controllers;

[ApiController]
[Route("api/clones")]
public class CloneController(CloneService cloneService, PastaService pastaService, RepositorioJsonService repositorioJsonService) : ControllerBase
{

    [HttpGet("verificar-branch")]
    public async Task<IActionResult> VerificarBranch([FromQuery] string url, [FromQuery] string branch, [FromQuery] string? caminhoChaveSSH = null)
    {
        if (string.IsNullOrWhiteSpace(url) || string.IsNullOrWhiteSpace(branch))
            return BadRequest("URL e branch são obrigatórios.");

        if (!CloneService.EhUrlGitSegura(url))
            return BadRequest("URL de repositório inválida.");

        if (!CloneService.EhRefGitSegura(branch.Trim()))
            return BadRequest("Nome de branch inválido.");

        if (!CloneService.EhCaminhoChaveSSHSeguro(caminhoChaveSSH))
            return BadRequest("Caminho de chave SSH inválido.");

        var (existe, erro) = await cloneService.VerificarBranchExisteAsync(url, branch, caminhoChaveSSH);
        return Ok(new { existe, erro });
    }

    [HttpPost]
    public async Task<IActionResult> Clonar([FromBody] CloneRequestDTO novaClonagem)
    {
        try
        {
            await cloneService.Clonar(novaClonagem);
            var pastaCriada = await CriarPasta(novaClonagem);
            return Ok(pastaCriada);
        }
        catch (Exception ex)
        {
            return BadRequest(ex.Message);
        }
    }

    private async Task<IActionResult> CriarPasta(CloneRequestDTO novaClonagem)
    {
        var repositorio = await repositorioJsonService.GetByIdAsync(novaClonagem.RepositorioId);
        var diretorioCompleto = CloneService.MontarDiretorioClone(novaClonagem.DiretorioRaiz, novaClonagem.Codigo, novaClonagem.Descricao);

        var pasta = new PastaCadastroRequestDTO
        (
            Guid.NewGuid(),
            diretorioCompleto,
            novaClonagem.Codigo,
            novaClonagem.Descricao,
            novaClonagem.Tipo,
            novaClonagem.Branch,
            repositorio?.Url ?? "",
            novaClonagem.RepositorioId
        );

        await pastaService.Cadastrar(pasta);
        return Ok(pasta);
    }
}


