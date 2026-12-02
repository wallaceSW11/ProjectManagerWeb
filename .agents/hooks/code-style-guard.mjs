import { createHash } from 'node:crypto';
import { existsSync, readFileSync, statSync, writeFileSync } from 'node:fs';
import { spawnSync } from 'node:child_process';
import os from 'node:os';
import path from 'node:path';

const ARQUIVOS_INFRA = [
  'bootstrap.sh',
  'bootstrap.ps1',
  'Atualizar_PMW.ps1',
  'infra/pmw.sh',
  'infra/pmw.ps1'
];

const IGNORAR_DIR = /(^|\/)(node_modules|dist|bin|obj|\.agents|\.git)\//;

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

function obterArquivosAlterados(workspaceDir) {
  const res = spawnSync('git', ['status', '--porcelain', '-uall'], {
    cwd: workspaceDir,
    encoding: 'utf8'
  });

  if (res.status !== 0 || !res.stdout) return [];

  const arquivos = [];
  for (const linha of res.stdout.split('\n')) {
    if (linha.length < 4) continue;
    const status = linha.slice(0, 2);
    if (status.includes('D')) continue;

    let rel = linha.slice(3).trim();
    if (rel.includes(' -> ')) rel = rel.split(' -> ').pop().trim();
    rel = rel.replace(/^"(.*)"$/, '$1').replace(/\\/g, '/');

    if (!rel || IGNORAR_DIR.test(rel)) continue;
    arquivos.push(rel);
  }
  return arquivos;
}

function ehInfra(rel) {
  return ARQUIVOS_INFRA.some(item => rel === item || rel.endsWith('/' + item));
}

function ehAlvoCodigo(rel) {
  const ext = path.extname(rel).toLowerCase();
  return ext === '.cs' || ext === '.vue' || ext === '.ts';
}

function detectarComentarios(codigo) {
  const violacoes = [];
  codigo.split('\n').forEach((linha, indice) => {
    const limpa = linha.trim();
    if (!limpa.startsWith('//')) return;
    if (/^\/\/\s*(https?:\/\/|Copyright|License|MIT|Apache)/.test(limpa)) return;
    if (/^\/\/\s*$/.test(limpa)) return;
    violacoes.push(`PROIBIDO: comentário no código (linha ${indice + 1}).`);
  });
  return violacoes;
}

function encontrarFechamento(texto, inicio, abre, fecha) {
  let profundidade = 0;
  let aspas = null;

  for (let i = inicio; i < texto.length; i++) {
    const ch = texto[i];
    if (aspas) {
      if (ch === '\\') {
        i++;
        continue;
      }
      if (ch === aspas) aspas = null;
      continue;
    }

    if (ch === '"' || ch === "'" || ch === '`') {
      aspas = ch;
      continue;
    }

    if (ch === abre) profundidade++;
    else if (ch === fecha) {
      profundidade--;
      if (profundidade === 0) return i;
    }
  }
  return -1;
}

function detectarIfComChaves(codigo) {
  const violacoes = [];
  const regex = /\bif\s*\(/g;
  let match;

  while ((match = regex.exec(codigo)) !== null) {
    const abreParen = codigo.indexOf('(', match.index);
    const fechaParen = encontrarFechamento(codigo, abreParen, '(', ')');
    if (fechaParen === -1) continue;

    let pos = fechaParen + 1;
    while (pos < codigo.length && /\s/.test(codigo[pos])) pos++;
    if (codigo[pos] !== '{') continue;

    const fechaChave = encontrarFechamento(codigo, pos, '{', '}');
    if (fechaChave === -1) continue;

    const corpo = codigo.slice(pos + 1, fechaChave).trim();
    if (!corpo) continue;
    if (/[{}]/.test(corpo)) continue;
    if (/\b(?:if|for|foreach|while|switch|try|lock|using|do)\b/.test(corpo)) continue;

    const statements = corpo
      .split(';')
      .map(s => s.trim())
      .filter(Boolean);

    if (statements.length <= 1) {
      const linha = codigo.slice(0, match.index).split('\n').length;
      violacoes.push(`PROIBIDO: if de uma linha com chaves desnecessárias (linha ${linha}).`);
    }
  }
  return violacoes;
}

function detectarIfElse(codigo) {
  const possuiElse = /(?:^|[}\s;])else\s*(?:\{|if\s*\()/m.test(codigo);
  return possuiElse
    ? ['AVISO: if/else detectado. Prefira ternário para 2 caminhos ou switch/objeto mapeado.']
    : [];
}

function detectarViolacoesCs(rel, conteudo) {
  const violacoes = [];
  if (/\b(?:AutoMapper|CreateMap|IMapper)\b/.test(conteudo))
    violacoes.push('PROIBIDO: AutoMapper detectado. Use mapeamento manual.');
  if (/\.(?:Result\b|Wait\s*\(\s*\))/.test(conteudo))
    violacoes.push('PROIBIDO: .Result/.Wait() detectado. Use async/await.');
  if (/\bConsole\.Write(?:Line)?\s*\(/.test(conteudo) && !rel.endsWith('Program.cs'))
    violacoes.push('AVISO: Console.WriteLine detectado. Remova debug.');
  if (/catch\s*\(\s*Exception\b[^)]*\)\s*\{\s*\}/.test(conteudo))
    violacoes.push('PROIBIDO: exceção engolida (catch vazio).');
  if (
    /Controller\.cs$/.test(rel) &&
    /(?:File\.(?:ReadAll|WriteAll|Exists)|JsonSerializer\.(?:Serialize|Deserialize))/.test(conteudo)
  )
    violacoes.push('PROIBIDO: controller acessando JSON/arquivo direto. Delegue ao JsonService.');
  if (/Controller\.cs$/.test(rel) && /\bActionResult\s*</.test(conteudo))
    violacoes.push('PROIBIDO: use IActionResult em vez de ActionResult<T>.');

  return violacoes;
}

function detectarViolacoesScriptTs(conteudo) {
  const violacoes = [];
  if (/\.then\s*\(/.test(conteudo))
    violacoes.push('PROIBIDO: .then() detectado. Use async/await.');
  if (/\bvar\s+\w+\s*[=;,:]/.test(conteudo))
    violacoes.push("PROIBIDO: 'var' detectado. Use const/let.");
  if (/\bconsole\.(?:log|warn|info|debug)\s*\(/.test(conteudo))
    violacoes.push('PROIBIDO: console.log/warn/info/debug detectado. Remova ou use notificar().');
  if (/\b(?:const|let)\s+(?:is|has)[A-Z]\w*\s*[=:]/.test(conteudo))
    violacoes.push('AVISO: prefixo is/has em booleano. Prefira nome sem prefixo.');

  return violacoes;
}

function detectarViolacoesStyle(conteudo) {
  return /!important/.test(conteudo)
    ? ['PROIBIDO: !important no CSS. Use classes do Vuetify.']
    : [];
}

function detectarViolacoesTemplate(template) {
  const violacoes = [];
  const logica = /v-(?:if|show)="[^"]*(?:&&|\|\||\.length\b|\.filter\s*\(|\.map\s*\(|\.find\s*\(|\?[^"]*:)/;
  if (logica.test(template))
    violacoes.push('PROIBIDO: lógica complexa no template (v-if/v-show). Extraia para computed.');
  if (/:class="[^"]*\?/.test(template))
    violacoes.push('PROIBIDO: ternário em :class. Extraia para computed.');
  return violacoes;
}

function detectarViolacoesStore(rel, conteudo) {
  if (!/stores?\//i.test(rel)) return [];
  if (!/(?:loading|carregando)\s*=\s*(?:false|true)/.test(conteudo)) return [];
  if (/\bfinally\b/.test(conteudo)) return [];
  return ['AVISO: estado de loading em store sem bloco finally.'];
}

function validarInfra(caminhoAbsoluto) {
  const ext = path.extname(caminhoAbsoluto).toLowerCase();
  if (ext === '.sh') {
    const res = spawnSync('bash', ['-n', caminhoAbsoluto], { encoding: 'utf8' });
    if (res.error || res.status === 0) return [];
    return [`ERRO CRÍTICO: sintaxe bash inválida: ${(res.stderr || '').trim()}`];
  }
  if (ext === '.ps1') {
    const script = `$e=$null; [System.Management.Automation.Language.Parser]::ParseFile('${caminhoAbsoluto.replace(/'/g, "''")}', [ref]$null, [ref]$e) | Out-Null; if ($e.Count -gt 0) { Write-Error $e[0].Message; exit 1 }`;
    const res = spawnSync('pwsh', ['-NoProfile', '-NoLogo', '-Command', script], { encoding: 'utf8' });
    if (res.error || res.status === 0) return [];
    return [`ERRO CRÍTICO: sintaxe PowerShell inválida: ${(res.stderr || '').trim()}`];
  }
  return [];
}

function validarArquivo(rel, caminhoAbsoluto) {
  if (ehInfra(rel)) return validarInfra(caminhoAbsoluto);
  if (!ehAlvoCodigo(rel)) return [];

  let conteudo;
  try {
    conteudo = readFileSync(caminhoAbsoluto, 'utf8');
  } catch {
    return [];
  }

  const ext = path.extname(rel).toLowerCase();
  if (ext === '.cs') {
    return [
      ...detectarComentarios(conteudo),
      ...detectarIfComChaves(conteudo),
      ...detectarIfElse(conteudo),
      ...detectarViolacoesCs(rel, conteudo)
    ];
  }

  if (ext === '.ts') {
    return [
      ...detectarComentarios(conteudo),
      ...detectarIfComChaves(conteudo),
      ...detectarIfElse(conteudo),
      ...detectarViolacoesScriptTs(conteudo),
      ...detectarViolacoesStore(rel, conteudo)
    ];
  }

  if (ext === '.vue') {
    const template = conteudo.match(/<template[^>]*>([\s\S]*?)<\/template>/)?.[1] ?? '';
    const script = conteudo.match(/<script[^>]*>([\s\S]*?)<\/script>/)?.[1] ?? '';
    const style = conteudo.match(/<style[^>]*>([\s\S]*?)<\/style>/)?.[1] ?? '';

    return [
      ...detectarViolacoesTemplate(template),
      ...detectarComentarios(script),
      ...detectarIfComChaves(script),
      ...detectarIfElse(script),
      ...detectarViolacoesScriptTs(script),
      ...detectarViolacoesStyle(style)
    ];
  }

  return [];
}

function calcularFingerprint(workspaceDir, arquivos) {
  const hash = createHash('sha256');
  for (const rel of arquivos) {
    const abs = path.join(workspaceDir, rel);
    try {
      const st = statSync(abs);
      hash.update(`${rel}:${st.size}:${Math.floor(st.mtimeMs)}\n`);
    } catch {
      hash.update(`${rel}:missing\n`);
    }
  }
  return hash.digest('hex');
}

function executar() {
  const entrada = lerEntrada();

  if (entrada?.terminationReason !== 'NO_TOOL_CALL' || entrada?.continuationActive === true) {
    responder({ decision: 'allow' });
    return;
  }

  const workspaceDir = entrada?.cwd || entrada?.workspacePaths?.[0] || process.cwd();
  const alterados = obterArquivosAlterados(workspaceDir).filter(
    rel => ehAlvoCodigo(rel) || ehInfra(rel)
  );

  if (alterados.length === 0) {
    responder({ decision: 'allow' });
    return;
  }

  const fingerprint = calcularFingerprint(workspaceDir, alterados);
  const safeId = String(entrada?.conversationId || 'default').replace(/[^a-zA-Z0-9_-]/g, '_');
  const estadoPath = path.join(os.tmpdir(), `agy-pmw-style-guard-${safeId}.json`);

  if (existsSync(estadoPath)) {
    try {
      const anterior = JSON.parse(readFileSync(estadoPath, 'utf8'));
      if (anterior.fingerprint === fingerprint) {
        responder({ decision: 'allow' });
        return;
      }
    } catch {}
  }

  const pendencias = [];
  for (const rel of alterados) {
    const abs = path.join(workspaceDir, rel);
    if (!existsSync(abs)) continue;
    const violacoes = validarArquivo(rel, abs);
    if (violacoes.length > 0) pendencias.push({ rel, violacoes });
  }

  if (pendencias.length === 0) {
    responder({ decision: 'allow' });
    return;
  }

  try {
    writeFileSync(estadoPath, JSON.stringify({ fingerprint, ts: Date.now() }), 'utf8');
  } catch {}

  const resumo = pendencias.flatMap(({ rel, violacoes }) => [
    `- ${rel}`,
    ...violacoes.map(v => `  - ${v}`)
  ]);

  responder({
    decision: 'continue',
    reason: [
      'VALIDAÇÃO AUTOMÁTICA DO PMW (code-style-guard): violações encontradas nos arquivos alterados.',
      'Corrija antes de finalizar (consulte `.agents/rules/code-style-backend.md`, `.agents/rules/code-style-frontend.md` ou `/validar-code-style`):',
      ...resumo
    ].join('\n')
  });
}

executar();
