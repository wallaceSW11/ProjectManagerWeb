import { existsSync, readFileSync, writeFileSync } from 'node:fs';
import { spawnSync } from 'node:child_process';
import os from 'node:os';
import path from 'node:path';

const MAPA_FLUXOS = [
  { padrao: /(?:CloneController|CloneService|CloneGit|CloneModel|CloneRequestDTO)/i, fluxo: '.agents/ecosystem/flow-clone.md' },
  { padrao: /(?:PastaController|PastaService|PastaJsonService|ComandoController|ComandoService|PastasView|CardPasta|PastaCadastro|PastasOcultas|PastaModel)/i, fluxo: '.agents/ecosystem/flow-pastas.md' },
  { padrao: /(?:RepositorioController|RepositorioJsonService|RepositoriosView|RepositorioCadastro|RepositorioModel|ProjetoModel|MenuModel|CodigoTarefa|TarefasCadastro)/i, fluxo: '.agents/ecosystem/flow-repositorios.md' },
  { padrao: /(?:IDEController|IDEJsonService|IDEsView|IDEModel|SelectPerfilIDE)/i, fluxo: '.agents/ecosystem/flow-ides.md' },
  { padrao: /(?:SiteIIS|IISController|IISService|DeployIIS|SitesGerenciamento)/i, fluxo: '.agents/ecosystem/flow-sitesiis.md' },
  { padrao: /(?:Monitoramento|UsoController|UsoRecursos|UsoJson|RelatorioUso|ProcessosService|Coletores\/|stores\/uso|usoService)/i, fluxo: '.agents/ecosystem/flow-monitoramento.md' },
  { padrao: /(?:Configuracao|TerminalController|TerminalService|VersaoController|VersaoService|MigrationService|PathHelper|ShellProvider|Terminais\/|stores\/features|useVersaoStore)/i, fluxo: '.agents/ecosystem/flow-configuracao-plataforma.md' }
];

function responder(obj) {
  process.stdout.write(JSON.stringify(obj));
}

function lerEntrada() {
  try {
    const bruto = readFileSync(0, 'utf8').trim();
    return bruto ? JSON.parse(bruto) : {};
  } catch {
    return {};
  }
}

function obterStatusGit(workspaceDir) {
  const res = spawnSync('git', ['status', '--porcelain', '-uall'], {
    cwd: workspaceDir,
    encoding: 'utf8'
  });

  if (res.status !== 0 || !res.stdout) return [];

  const itens = [];
  for (const linha of res.stdout.split('\n')) {
    if (linha.length < 4) continue;
    const status = linha.slice(0, 2);
    if (status.includes('D')) continue;

    let rel = linha.slice(3).trim();
    if (rel.includes(' -> ')) rel = rel.split(' -> ').pop().trim();
    rel = rel.replace(/^"(.*)"$/, '$1').replace(/\\/g, '/');
    if (rel) itens.push({ status, rel });
  }
  return itens;
}

function executar() {
  const entrada = lerEntrada();

  if (entrada?.terminationReason !== 'NO_TOOL_CALL' || entrada?.continuationActive === true) {
    responder({ decision: 'allow' });
    return;
  }

  const workspaceDir = entrada?.cwd || entrada?.workspacePaths?.[0] || process.cwd();
  const alterados = obterStatusGit(workspaceDir);

  if (alterados.length === 0) {
    responder({ decision: 'allow' });
    return;
  }

  const jaAtualizouDocs = alterados.some(
    ({ rel }) =>
      rel.startsWith('.agents/ecosystem/flow-') || rel === '.agents/rules/pmw-ecosystem.md'
  );
  if (jaAtualizouDocs) {
    responder({ decision: 'allow' });
    return;
  }

  const fontes = alterados.filter(
    ({ rel }) => rel.startsWith('backend/src/') || rel.startsWith('frontend/src/')
  );

  const temArquivoEstruturalNovo = fontes.some(
    ({ status, rel }) =>
      (status.includes('?') || status.includes('A')) &&
      /(?:Controller\.cs|Service\.cs|View\.vue|stores\/.*\.ts)$/.test(rel)
  );

  if (!temArquivoEstruturalNovo && fontes.length < 4) {
    responder({ decision: 'allow' });
    return;
  }

  const fluxosAfetados = new Set();
  for (const { rel } of fontes) {
    for (const item of MAPA_FLUXOS) {
      if (item.padrao.test(rel)) fluxosAfetados.add(item.fluxo);
    }
  }

  const chave = [...fluxosAfetados].sort().join('|') || 'ecosystem';
  const safeId = String(entrada?.conversationId || 'default').replace(/[^a-zA-Z0-9_-]/g, '_');
  const estadoPath = path.join(os.tmpdir(), `agy-pmw-doc-hint-${safeId}.json`);

  if (existsSync(estadoPath)) {
    try {
      const anterior = JSON.parse(readFileSync(estadoPath, 'utf8'));
      if (anterior.chave === chave) {
        responder({ decision: 'allow' });
        return;
      }
    } catch {}
  }

  try {
    writeFileSync(estadoPath, JSON.stringify({ chave, ts: Date.now() }), 'utf8');
  } catch {}

  const listaFluxos =
    fluxosAfetados.size > 0
      ? [...fluxosAfetados].map(f => `- \`${f}\``).join('\n')
      : '- `.agents/ecosystem/flow-*.md` (criar novo fluxo se for um módulo inédito)';

  responder({
    decision: 'continue',
    reason: [
      'LEMBRETE DE ECOSSISTEMA (doc-hint): houve alteração estrutural relevante no código-fonte sem atualização da documentação de domínio.',
      'Verifique se algum contrato, endpoint, DTO ou comportamento mudou e, se aplicável, atualize agora ou garanta a atualização no `/pipeline`:',
      listaFluxos,
      '- `.agents/rules/pmw-ecosystem.md` (caso novos controllers/views/stores ou fluxos tenham sido adicionados)'
    ].join('\n')
  });
}

executar();
