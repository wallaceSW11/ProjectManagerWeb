export interface IArquivo {
  identificador: string;
  arquivo: string;
  destino: string;
  ignorarGit: boolean;
}

export interface IPastaMenu {
  identificador: string;
  origem: string;
  destino: string;
}

export interface IMenu {
  identificador: string;
  titulo: string;
  tipo: 'APLICAR_ARQUIVO' | 'APLICAR_PASTA' | 'COMANDO_AVULSO';
  arquivos: IArquivo[];
  pastas: IPastaMenu[];
  comandos: string[];
  ativo: boolean;
  indice?: number;
}

export interface IIDE {
  identificador: string;
  nome: string;
  comandoParaExecutar: string;
  aceitaPerfilPersonalizado: boolean;
}

export interface IComandos {
  instalar: string | null;
  iniciar: string | null;
  buildar: string | null;
  ideIdentificador?: string | null;
}

export interface IProjeto {
  identificador: string;
  nome: string;
  nomeRepositorio: string;
  subdiretorio: string;
  perfilVSCode: string;
  comandos: string[]; // Array de enums para execução
  comandosObj: IComandos; // Objeto para cadastro de repositório
  arquivoCoverage: string;
  comandosSelecionados?: string[];
  identificadorRepositorioAgregado?: string;
  expandido: boolean;
  nomeIDE?: string | null; // Nome da IDE vindo do backend
  perfilTerminal?: string | null;
  complementoTerminal?: string | null;
  indice?: number;
  getComandosDisponiveis?(): Array<{
    titulo: string;
    valor: string;
    ativo: boolean;
  }>;
}

export interface ICodigoTarefa {
  identificador: string;
  iniciais: string;
  branchPrincipal: string;
  criarBranchRemoto: boolean;
  clonarAgregados: boolean;
  baixarHistoricoCompleto: boolean;
  habilitarTipos: boolean;
  tiposHabilitados: string[];
  pastaCentralizadora?: string | null;
  usarTarefaComoBranch: boolean;
}

export interface IRepositorio {
  identificador: string;
  url: string | null;
  titulo: string;
  nome: string;
  cor?: string | null;
  projetos: IProjeto[];
  agregados: string[];
  menus: IMenu[];
  perfis: IPerfilMarcacao[];
  codigosTarefa: ICodigoTarefa[];
  ideIdentificador?: string | null;
  perfilVSCode?: string | null;
  subdiretorio?: string | null;
  cliComando?: string | null;
  perfilTerminal?: string | null;
  abrirWorkspace?: boolean;
  cliComandoComplementar?: string | null;
  complementoTerminal?: string | null;
  branchBase?: string | null;
  urlBaseGestorTarefas?: string | null;
  pastaCentralizadora?: string | null;
  caminhoChaveSSH?: string | null;
  githubToken?: string | null;
  branchesAdicionais?: string[];
  comandoAposClone?: string | null;
}

export interface IPerfilMarcacaoProjeto {
  identificadorProjeto: string;
  comandos: string[];
}

export interface IPerfilMarcacao {
  identificador: string;
  nome: string;
  projetos: IPerfilMarcacaoProjeto[];
  abrirIDE: boolean;
  abrirCLI: boolean;
  executarAposAplicar: boolean;
  indice?: number;
}

export interface IPasta {
  identificador: string;
  diretorio: string;
  codigo: string;
  descricao: string;
  tipo: string;
  branch: string;
  git: string;
  repositorioId?: string;
  cor?: string | null;
  projetos: IProjeto[];
  menus: IMenu[];
  index: number;
  ideIdentificador?: string | null;
  nomeIDE?: string | null;
  nomeRepositorio?: string | null;
  perfilVSCode?: string | null;
  subdiretorio?: string | null;
  cliComando?: string | null;
  perfilTerminal?: string | null;
  abrirWorkspace?: boolean;
  fixada?: boolean;
  ordemFixada?: number;
  cliComandoComplementar?: string | null;
  complementoTerminal?: string | null;
  nomeCli?: string | null;
  nomeAba?: string | null;
  urlBaseGestorTarefas?: string | null;
  githubToken?: string | null;
}

export interface IClone {
  diretorioRaiz: string;
  codigo: string;
  descricao: string;
  tipo: 'nenhum' | 'feature' | 'bugfix' | 'hotfix';
  branch: string;
  repositorio: IRepositorio;
  criarBranchRemoto: boolean;
  baixarAgregados: boolean;
  salvarNoStorage: boolean;
  historicoCompleto: boolean;
}

export interface IPerfilVSCode {
  nome: string;
}

export interface IPastaCentralizadora {
  nome: string;
}

export interface IConfiguracao {
  diretorioRaiz: string;
  perfisVSCode: Array<{ nome: string }>;
  clis: Array<{ nome: string; comando: string }>;
  terminalLinux: string;
  pastasCentralizadoras: IPastaCentralizadora[];
  usoRecursos: IUsoRecursos;
}

export interface IUsoRecursos {
  ativo: boolean;
  limiarCpuPercentual: number;
  intervaloRegistroSegundos: number;
  retencaoDias: number;
}

export interface IRelatorioUso {
  caminho: string;
  tamanhoBytes: number;
  registros: number;
}

export interface IUsoDia {
  data: string;
  tamanhoBytes: number;
}

export interface ISite {
  nome: string;
  porta: string;
  status: string;
}

export interface NotificacaoTipo {
  tipo: 'sucesso' | 'erro' | 'aviso';
  titulo: string;
  mensagem?: string;
}

export interface CarregandoInfo {
  exibir: boolean;
  texto: string;
}

export interface IMonitoramentoSnapshot {
  plataforma: string;
  sistemaOperacional: string;
  cpuPercentual: number | null;
  cpuNome: string | null;
  cpuFrequenciaMhz: number | null;
  cpuTemperaturaCelsius: number | null;
  ramTotalBytes: number | null;
  ramUsadaBytes: number | null;
  ramVelocidadeMhz: number | null;
  discoPercentual: number | null;
  discoTotalBytes: number | null;
  discoDisponivelBytes: number | null;
  discoUsadaBytes: number | null;
  discoTemperaturaCelsius: number | null;
  swapTotalBytes: number | null;
  swapUsadaBytes: number | null;
  redeDownloadBytesPorSegundo: number | null;
  redeUploadBytesPorSegundo: number | null;
  discoLeituraBytesPorSegundo: number | null;
  discoEscritaBytesPorSegundo: number | null;
  discoAtividadePercentual: number | null;
  discoLatenciaLeituraMs: number | null;
}

export type TipoTopProcessos = 'cpu' | 'ram';

export interface IProcessoInfo {
  nome: string;
  percentual: number;
  memoriaBytes: number | null;
}

export interface IHistoricoComando {
  data: string;
  status: string;
  descricao: string;
  linhaOriginal: string;
}
