import { readFileSync } from 'node:fs';

const REGRAS_BLOQUEIO = [
  {
    padrao: /\bgit\s+push\b[^\n]*?(?:--force(?!-with-lease)\b|\s-f\b)/,
    motivo: 'Bloqueado: `git push --force` / `-f` pode sobrescrever histórico remoto.'
  },
  {
    padrao: /\bgit\s+reset\s+--hard\b/,
    motivo: 'Bloqueado: `git reset --hard` descarta alterações locais permanentemente.'
  },
  {
    padrao: /\bgit\s+clean\b[^\n]*?\s-[a-zA-Z]*[fd]/,
    motivo: 'Bloqueado: `git clean` destrutivo remove arquivos não rastreados permanentemente.'
  },
  {
    padrao: /\bgit\s+branch\b[^\n]*?\s-D\b/,
    motivo: 'Bloqueado: `git branch -D` força exclusão de branch mesmo sem merge.'
  },
  {
    padrao: /\bpkill\b[^\n]*?\s-[a-zA-Z]*f\b/,
    motivo: 'Bloqueado: `pkill -f` pode derrubar a instância do PMW do usuário e todos os filhos (IDEs/terminais). Mate apenas pelo PID próprio.'
  },
  {
    padrao: /\b(?:pkill|killall)\b[^\n]*?\b(?:ProjectManagerWeb|pmw|dotnet)\b/i,
    motivo: 'Bloqueado: nunca matar PMW/dotnet por nome de processo (derruba IDEs e terminais abertos pelo usuário). Mate apenas pelo PID próprio.'
  },
  {
    padrao: /\bStop-Process\b[^\n]*?-Name\s+["']?(?:ProjectManagerWeb|pmw|dotnet)\b/i,
    motivo: 'Bloqueado: nunca encerrar PMW/dotnet por nome. Use o PID específico do processo de teste.'
  },
  {
    padrao: /\brm\s+-[a-zA-Z]*r[a-zA-Z]*f[a-zA-Z]*\s+(?:\/(?:\s|$|\*)|~(?:\/|\s|$)|\$HOME(?:\s|$|\/)|\.git(?:\/|\s|$))/,
    motivo: 'Bloqueado: comando `rm -rf` em caminho crítico (/, ~, $HOME ou .git).'
  }
];

function lerEntrada() {
  try {
    const bruto = readFileSync(0, 'utf8').trim();
    return bruto ? JSON.parse(bruto) : {};
  } catch {
    return {};
  }
}

function executar() {
  const entrada = lerEntrada();
  const comando =
    entrada?.toolCall?.args?.CommandLine ??
    entrada?.toolCall?.args?.commandLine ??
    '';

  if (typeof comando !== 'string' || !comando.trim()) {
    process.stdout.write(JSON.stringify({ decision: 'allow' }));
    return;
  }

  for (const regra of REGRAS_BLOQUEIO) {
    if (regra.padrao.test(comando)) {
      process.stdout.write(JSON.stringify({ decision: 'deny', reason: regra.motivo }));
      return;
    }
  }

  process.stdout.write(JSON.stringify({ decision: 'allow' }));
}

executar();
