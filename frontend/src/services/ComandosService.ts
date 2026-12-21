import type { IHistoricoComando } from '@/types';
import BaseApiService from './BaseApiService';

interface ComandoExecucao {
  diretorio: string;
  repositorioId?: string;
  projetos: Array<{
    identificador: string;
    nome: string;
    comandos: string[];
    identificadorRepositorioAgregado?: string;
    nomeRepositorio: string;
  }>;
}

interface ComandoMenu {
  diretorio: string;
  repositorioId?: string;
  comandoId: string;
}

interface ComandoAvulso {
  comando: string;
  perfilTerminal?: string | null;
  githubToken?: string | null;
  complementoTerminal?: string | null;
}

interface AbrirPastaIDE {
  diretorio: string;
  ideIdentificador: string;
  perfilVSCode?: string | null;
  abrirWorkspace?: boolean;
}

interface ReverterSkipWorktree {
  diretorio: string;
}

class ComandosService extends BaseApiService {
  async executarComando(comandos: ComandoExecucao): Promise<void> {
    return await this.post('comandos', comandos);
  }

  async executarComandoMenu(comando: ComandoMenu): Promise<void> {
    return await this.post('comandos/menu', comando);
  }

  async executarComandoAvulso(comando: ComandoAvulso): Promise<void> {
    return await this.post('comandos/avulso', comando);
  }

  async abrirDiretorio(diretorio: string): Promise<void> {
    return await this.post('comandos/abrir-diretorio', { diretorio });
  }

  async abrirHistorico(): Promise<void> {
    return await this.post('comandos/abrir-historico', {});
  }

  async obterHistorico(): Promise<IHistoricoComando[]> {
    return await this.get<IHistoricoComando[]>('comandos/historico');
  }

  async abrirPastaIDE(request: AbrirPastaIDE): Promise<void> {
    return await this.post('comandos/abrir-pasta-ide', request);
  }

  async reverterSkipWorktree(request: ReverterSkipWorktree): Promise<string[]> {
    return await this.post('comandos/reverter-skip-worktree', request);
  }
}

export default new ComandosService();
