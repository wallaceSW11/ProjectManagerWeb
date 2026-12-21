<template>
  <v-row class="d-flex justify-center pt-5 px-6">
    <v-col
      cols="12"
      lg="10"
    >
      <div class="d-flex flex-column">
        <v-row no-gutters>
          <v-col
            cols="8"
            class="pb-2"
          >
            <div
              class="d-flex align-center"
              style="gap: 16px"
            >
              <template v-if="temCentralizadoras">
                <v-tabs
                  v-model="abaSelecionada"
                  density="compact"
                  color="primary"
                  show-arrows
                  style="min-width: 0"
                >
                  <v-tab
                    v-for="aba in abasDisponiveis"
                    :key="aba"
                    :value="aba"
                  >
                    {{ aba }}
                    <v-chip
                      v-if="contagemPorAba[aba] > 0"
                      size="x-small"
                      class="ml-1"
                      variant="tonal"
                    >
                      {{ contagemPorAba[aba] }}
                    </v-chip>
                  </v-tab>
                </v-tabs>
              </template>
              <template v-else>
                <h2 class="flex-shrink-0">
                  Pastas
                  <span
                    v-if="pastas.length > 0"
                    class="text-medium-emphasis text-body-1"
                  >
                    ({{ pastas.length }})
                  </span>
                </h2>
                <v-tabs
                  v-model="abaSelecionada"
                  density="compact"
                  color="primary"
                  show-arrows
                  style="min-width: 0"
                >
                  <v-tab
                    v-for="aba in abasDisponiveis"
                    :key="aba"
                    :value="aba"
                  >
                    {{ aba }}
                  </v-tab>
                </v-tabs>
              </template>

              <v-spacer />

              <div
                class="d-flex align-center"
                style="gap: 8px"
              >
                <v-text-field
                  ref="campoPesquisa"
                  v-model="termoPesquisa"
                  placeholder="Código ou descrição"
                  density="compact"
                  variant="underlined"
                  hide-details
                  clearable
                  style="width: 220px; min-width: 220px; padding-right: 8px"
                  prepend-inner-icon="mdi-magnify"
                  @keydown.esc="termoPesquisa = ''"
                />

                <IconeComTooltip
                  icone="mdi-refresh"
                  texto="Atualizar listagem"
                  :acao="carregarPastas"
                />

                <PastasOcultas
                  ref="pastasOcultas"
                  @atualizar="carregarPastas"
                />
              </div>
            </div>
          </v-col>

          <v-col class="d-flex align-center justify-space-between pl-4">
            <div>
              <h3>Projetos / Ações</h3>
            </div>
            <div class="d-flex align-center gap-2 pr-3">
              <v-select
                v-if="perfisDisponiveis.length > 0"
                v-model="perfilSelecionadoId"
                :items="perfisDisponiveis"
                item-title="nome"
                item-value="identificador"
                placeholder="Aplicar perfil"
                density="compact"
                variant="underlined"
                hide-details
                clearable
                style="width: 220px; min-width: 220px; padding-right: 8px"
                @update:modelValue="aplicarPerfil"
              >
                <template #item="{ props, item }">
                  <v-list-item v-bind="props">
                    <template #title>
                      <span class="d-flex align-center">
                        {{ item.title }}
                        <v-icon
                          v-if="item.raw.executarAposAplicar"
                          color="primary"
                          size="small"
                          class="ml-1"
                        >
                          mdi-flash
                        </v-icon>
                      </span>
                    </template>
                  </v-list-item>
                </template>
                <template #selection="{ item }">
                  <span class="d-flex align-center">
                    {{ item.title }}
                    <v-icon
                      v-if="item.raw.executarAposAplicar"
                      color="primary"
                      size="small"
                      class="ml-1"
                    >
                      mdi-flash
                    </v-icon>
                  </span>
                </template>
              </v-select>
              <v-tooltip text="Desmarcar todos">
                <template #activator="{ props }">
                  <v-icon
                    v-bind="props"
                    size="16px"
                    @click="
                      pastaSelecionada.projetos.forEach(
                        projeto => (projeto.comandosSelecionados = [])
                      )
                    "
                  >
                    mdi-close-box-multiple-outline
                  </v-icon>
                </template>
              </v-tooltip>
            </div>
          </v-col>
        </v-row>

        <v-row
          no-gutters
          class="flex-nowrap"
        >
          <v-col
            cols="8"
            class="altura-limitada"
          >
            <div v-if="pastas.length === 0">
              Não há pastas no diretório raiz informado.
              <p>{{ configuracaoStore.diretorioRaiz }}</p>
            </div>

            <div v-else>
              <draggable
                v-if="pastasFixadas.length > 0"
                v-model="pastasFixadas"
                item-key="diretorio"
                :animation="200"
                group="pastas-fixadas"
                class="drag-area"
                @end="atualizarOrdemFixadas"
              >
                <template #item="{ element }">
                  <CardPasta
                    :pasta="element"
                    :pasta-selecionada="pastaSelecionada"
                    :cor="element.cor"
                    @selecionarPasta="selecionarPasta"
                    @exibir-cadastro-pasta="exibirCadastroPasta"
                    @executar-menu="executarMenu"
                    @executar-menus-multiplos="executarMenusMultiplos"
                    @abrirDiretorio="abrirDiretorio"
                    @ocultar-pasta="ocultarPasta"
                    @excluir-pasta="excluirPasta"
                    @toggle-fixar="toggleFixarPasta"
                    @reverter-skip-worktree="reverterSkipWorktree"
                    @editar-repositorio="editarRepositorio"
                  />
                </template>
              </draggable>

              <v-divider
                v-if="pastasFixadas.length > 0"
                class="my-2 mx-2"
              />

              <draggable
                v-model="pastasNaoFixadas"
                item-key="diretorio"
                :animation="200"
                group="pastas"
                class="drag-area"
                :disabled="!!termoPesquisa"
                @end="atualizarIndicesPastas"
              >
                <template #item="{ element }">
                  <CardPasta
                    :pasta="element"
                    :pasta-selecionada="pastaSelecionada"
                    :cor="element.cor"
                    @selecionarPasta="selecionarPasta"
                    @exibir-cadastro-pasta="exibirCadastroPasta"
                    @executar-menu="executarMenu"
                    @executar-menus-multiplos="executarMenusMultiplos"
                    @abrirDiretorio="abrirDiretorio"
                    @ocultar-pasta="ocultarPasta"
                    @excluir-pasta="excluirPasta"
                    @toggle-fixar="toggleFixarPasta"
                    @reverter-skip-worktree="reverterSkipWorktree"
                    @editar-repositorio="editarRepositorio"
                  />
                </template>
              </draggable>
            </div>
          </v-col>

          <v-col class="pl-2">
            <div style="height: calc(100dvh - 140px)">
              <div
                class="pr-2"
                style="height: calc(100% - 48px); overflow-y: auto"
              >
                <div
                  v-if="
                    pastaSelecionada?.projetos.length === 0 &&
                    !podeExibirDiretorio
                  "
                >
                  Não há projetos disponíveis.
                </div>

                <template v-else>
                  <v-card
                    v-if="podeExibirDiretorio"
                    class="mb-2"
                    style="background-color: #2d2d30"
                  >
                    <v-card-title class="pb-0 d-flex align-center">
                      <div class="d-flex flex-grow-1 align-center">
                        <v-icon
                          @click="diretorioExpandido = !diretorioExpandido"
                          size="small"
                          class="mr-2"
                        >
                          {{
                            diretorioExpandido
                              ? 'mdi-chevron-down'
                              : 'mdi-chevron-right'
                          }}
                        </v-icon>
                        <span>Diretório</span>
                      </div>
                    </v-card-title>

                    <v-card-text class="pa-0 ma-0 ml-4 pr-4">
                      <v-expand-transition>
                        <div v-if="diretorioExpandido">
                          <v-switch
                            v-if="ideDisponivel"
                            :label="`Abrir no ${pastaSelecionada.nomeIDE || 'IDE'}`"
                            v-model="diretorioAcoes"
                            value="IDE"
                            hide-details
                            height="40px"
                            color="primary"
                            density="compact"
                            append-icon="mdi-open-in-new"
                            @click:append="
                              abrirPastaNaIDE(pastaSelecionada as IPasta)
                            "
                          />
                          <v-switch
                            v-if="cliDisponivel"
                            :label="`Abrir no ${pastaSelecionada.nomeCli || 'CLI'}`"
                            v-model="diretorioAcoes"
                            value="CLI"
                            hide-details
                            height="40px"
                            color="primary"
                            density="compact"
                            append-icon="mdi-flash"
                            @click:append="
                              abrirPastaKiroCli(pastaSelecionada as IPasta)
                            "
                          />
                        </div>
                      </v-expand-transition>
                    </v-card-text>
                  </v-card>

                  <div
                    v-for="projeto in pastaSelecionada.projetos"
                    :key="projeto.identificador"
                  >
                    <v-card
                      class="mb-2"
                      style="background-color: #2d2d30"
                    >
                      <v-card-title class="pb-0 d-flex align-center">
                        <div
                          class="d-flex flex-grow-1 justify-space-between align-center"
                        >
                          <div>
                            <v-icon
                              @click="toggleExpandirProjeto(projeto)"
                              size="small"
                              class="mr-2"
                            >
                              {{
                                projeto.expandido
                                  ? 'mdi-chevron-down'
                                  : 'mdi-chevron-right'
                              }}
                            </v-icon>
                          </div>

                          <div
                            class="d-flex flex-grow-1 justify-space-between align-center"
                          >
                            <div class="d-flex align-center">
                              {{ projeto.nome }}
                              <v-chip
                                v-if="
                                  !projeto.expandido &&
                                  projeto.comandosSelecionados &&
                                  projeto.comandosSelecionados.length > 0
                                "
                                color="primary"
                                size="x-small"
                                class="ml-2"
                                variant="elevated"
                              >
                                {{ projeto.comandosSelecionados?.length || 0 }}
                              </v-chip>
                            </div>

                            <div>
                              <v-menu location="bottom">
                                <template #activator="{ props }">
                                  <v-btn
                                    v-bind="props"
                                    icon
                                    size="small"
                                    variant="text"
                                  >
                                    <v-icon small>mdi-dots-vertical</v-icon>
                                  </v-btn>
                                </template>

                                <v-list dense>
                                  <v-list-item
                                    v-for="menu in menusProjetoDisponiveis(
                                      projeto
                                    )"
                                    :key="menu.identificador"
                                    @click="menu.acao(projeto)"
                                  >
                                    <v-list-item-title>
                                      <v-icon
                                        class="pr-1"
                                        color="primary"
                                      >
                                        {{ menu.icone }}
                                      </v-icon>
                                      {{ menu.titulo }}
                                    </v-list-item-title>
                                  </v-list-item>
                                </v-list>
                              </v-menu>
                            </div>
                          </div>
                        </div>
                      </v-card-title>

                      <v-card-text class="pa-0 ma-0 ml-4 pr-4">
                        <v-expand-transition>
                          <div v-if="projeto.expandido">
                            <v-switch
                              v-for="comando in projeto.getComandosDisponiveis?.()"
                              :key="comando.valor"
                              :label="comando.titulo"
                              :value="comando.valor"
                              v-model="projeto.comandosSelecionados"
                              hide-details
                              height="40px"
                              color="primary"
                              density="compact"
                              :append-icon="iconeAcaoMenu(comando.valor)"
                              @click:append="
                                () =>
                                  executarAcaoMenuAvulso(projeto, comando.valor)
                              "
                            />
                          </div>
                        </v-expand-transition>
                      </v-card-text>
                    </v-card>
                  </div>
                </template>
              </div>

              <div class="d-flex shrink mt-1">
                <v-btn
                  size="large"
                  color="primary"
                  width="100%"
                  :loading="executando"
                  @click="executarAcoes"
                  :disabled="
                    executando ||
                    (!pastaSelecionada.projetos.some(
                      p =>
                        p.comandosSelecionados &&
                        p.comandosSelecionados.length > 0
                    ) &&
                      diretorioAcoes.length === 0)
                  "
                >
                  <v-icon>mdi-lightning-bolt</v-icon>
                  Executar
                </v-btn>
              </div>
            </div>
          </v-col>
        </v-row>
      </div>
    </v-col>
  </v-row>
  <CadastroPasta
    v-model="exibirModalPasta"
    :pasta="pastaSelecionada"
  />
</template>

<script setup lang="ts">
  import {
    computed,
    onMounted,
    onUnmounted,
    ref,
    triggerRef,
    watch
  } from 'vue';
  import { useRouter } from 'vue-router';
  import type {
    IPasta,
    IProjeto,
    IRepositorio,
    IPerfilMarcacao
  } from '@/types';
  import PastasService from '@/services/PastasService';
  import PastaModel from '@/models/PastaModel';
  import ProjetoModel from '@/models/ProjetoModel';
  import ComandosService from '@/services/ComandosService';
  import RepositoriosService from '@/services/RepositoriosService';
  import RepositorioModel from '@/models/RepositorioModel';
  import emitter, { carregandoAsync, notificar } from '@/utils/eventBus';
  import CadastroPasta from '@/components/pastas/PastaCadastro.vue';
  import CardPasta from '@/components/pastas/CardPasta.vue';
  import PastasOcultas from '@/components/pastas/PastasOcultas.vue';
  import draggable from 'vuedraggable';
  import { useConfiguracaoStore } from '@/stores/configuracao';
  import { useFeaturesStore } from '@/stores/features';
  import { TIPO_COMANDO } from '@/constants/geral-constants';

  interface MenuProjeto {
    identificador: number;
    titulo: string;
    icone: string;
    acao: (projeto: any) => void;
  }

  interface PayloadComando {
    diretorio: string;
    repositorioId: string;
    projetos: {
      identificador: string;
      nome: string;
      comandos: any[];
      identificadorRepositorioAgregado?: string;
      nomeRepositorio: string;
    }[];
  }

  interface PayloadMenuComando {
    diretorio: string;
    repositorioId: string;
    comandoId: string;
  }

  const pastas = ref<IPasta[]>([]);
  const pastaSelecionada = ref<IPasta>(new PastaModel());
  const exibirModalPasta = ref<boolean>(false);
  const termoPesquisa = ref<string>('');
  const campoPesquisa = ref<InstanceType<
    typeof import('vuetify/components').VTextField
  > | null>(null);
  const CHAVE_ABA_SELECIONADA = 'AbaSelecionada';
  const abaSalva = localStorage.getItem(CHAVE_ABA_SELECIONADA);
  const abaSelecionada = ref<string>(abaSalva || 'Raiz');
  const pastasOcultas = ref<{ recarregar: () => Promise<void> } | null>(null);
  const configuracaoStore = useConfiguracaoStore();
  const featuresStore = useFeaturesStore();
  const router = useRouter();
  const repositorios = ref<IRepositorio[]>([]);
  const perfilSelecionadoId = ref<string | null>(null);
  const diretorioExpandido = ref<boolean>(true);
  const diretorioAcoes = ref<string[]>([]);
  const executando = ref<boolean>(false);

  const ideDisponivel = computed(
    () => !!pastaSelecionada.value.ideIdentificador
  );
  const cliDisponivel = computed(() => !!pastaSelecionada.value.cliComando);
  const repositorioAssociado = computed(
    () => !!pastaSelecionada.value.repositorioId
  );
  const podeExibirDiretorio = computed(
    () =>
      ideDisponivel.value || cliDisponivel.value || repositorioAssociado.value
  );

  const abasDisponiveis = computed(() => {
    const abas = new Set<string>();
    pastas.value.forEach((p: IPasta) => {
      if (p.nomeAba) abas.add(p.nomeAba);
    });
    const ordenadas = Array.from(abas).sort((a, b) => {
      if (a === 'Raiz') return -1;
      if (b === 'Raiz') return 1;
      return 0;
    });
    return ordenadas;
  });

  const temCentralizadoras = computed(
    () => configuracaoStore.pastasCentralizadoras.length > 0
  );

  const contagemPorAba = computed(() => {
    const contagem: Record<string, number> = {};
    pastas.value.forEach(p => {
      const aba = p.nomeAba || 'Raiz';
      contagem[aba] = (contagem[aba] || 0) + 1;
    });
    return contagem;
  });

  const perfisDisponiveis = computed((): IPerfilMarcacao[] => {
    if (!pastaSelecionada.value.repositorioId) return [];
    const repo = repositorios.value.find(
      r => r.identificador === pastaSelecionada.value.repositorioId
    );
    return repo?.perfis || [];
  });

  const aplicarPerfil = async (
    identificadorPerfil: string | null
  ): Promise<void> => {
    if (!identificadorPerfil) return;

    const perfil = perfisDisponiveis.value.find(
      p => p.identificador === identificadorPerfil
    );
    if (!perfil) return;

    const acoes: string[] = [];
    if (perfil.abrirIDE && ideDisponivel.value) acoes.push('IDE');
    if (perfil.abrirCLI && cliDisponivel.value) acoes.push('CLI');
    diretorioAcoes.value = acoes;

    pastaSelecionada.value.projetos.forEach((projeto: any) => {
      const marcacao = perfil.projetos.find(
        pp => pp.identificadorProjeto === projeto.identificador
      );
      projeto.comandosSelecionados = marcacao ? [...marcacao.comandos] : [];
    });

    perfilSelecionadoId.value = null;

    if (perfil.executarAposAplicar) await executarAcoes();
  };

  const focarPesquisa = (event: KeyboardEvent): void => {
    if (event.ctrlKey && event.key === 'f') {
      event.preventDefault();
      campoPesquisa.value?.focus();
    }
  };

  const pastasFixadas = computed({
    get: () => {
      return pastas.value
        .filter((p: IPasta) => p.fixada && p.nomeAba === abaSelecionada.value)
        .sort(
          (a: IPasta, b: IPasta) => (a.ordemFixada || 0) - (b.ordemFixada || 0)
        );
    },
    set: (valor: IPasta[]) => {
      valor.forEach((p, index) => {
        const pasta = pastas.value.find(
          (x: IPasta) => x.diretorio === p.diretorio
        );
        if (pasta) (pasta as any).ordemFixada = index;
      });
    }
  });

  const pastasNaoFixadas = computed({
    get: () => {
      let naoFixadas = pastas.value.filter((p: IPasta) => !p.fixada);
      naoFixadas = naoFixadas.filter(
        (p: IPasta) => p.nomeAba === abaSelecionada.value
      );
      if (!termoPesquisa.value) return naoFixadas;

      const termo = termoPesquisa.value.toLowerCase();
      return naoFixadas.filter(
        (p: IPasta) =>
          p.codigo?.toLowerCase().includes(termo) ||
          p.descricao?.toLowerCase().includes(termo)
      );
    },
    set: (valor: IPasta[]) => {
      const fixadas = pastas.value.filter((p: IPasta) => p.fixada);
      pastas.value = [...fixadas, ...valor];
    }
  });

  const carregarPastasListener = (): void => {
    carregarPastas();
  };

  onMounted(async () => {
    await inicializarPagina();
    emitter.on('atualizarListaPastas', carregarPastasListener);
    window.addEventListener('keydown', focarPesquisa);
  });

  watch(abaSelecionada, novaAba => {
    localStorage.setItem(CHAVE_ABA_SELECIONADA, novaAba);
    selecionarPastaDaAba(novaAba);
  });

  onUnmounted(() => {
    emitter.off('atualizarListaPastas', carregarPastasListener);
    window.removeEventListener('keydown', focarPesquisa);
  });

  const inicializarPagina = async (): Promise<void> => {
    await Promise.all([carregarPastas(), carregarRepositorios()]);

    const abas = new Set<string>();
    pastas.value.forEach((p: IPasta) => {
      if (p.nomeAba) abas.add(p.nomeAba);
    });
    if (!abas.has(abaSelecionada.value) && abas.size > 0)
      abaSelecionada.value = 'Raiz';

    selecionarPastaSalva();
  };

  const carregarRepositorios = async (): Promise<void> => {
    try {
      const resposta = await RepositoriosService.getRepositorios();
      repositorios.value = resposta.map((r: any) => new RepositorioModel(r));
    } catch (error) {
      console.error('Falha ao carregar repositórios:', error);
    }
  };

  const selecionarPastaSalva = (): void => {
    if (!pastas.value.length) return;

    const pastasDaAba = pastas.value.filter(
      (p: IPasta) => p.nomeAba === abaSelecionada.value
    );

    if (!pastasDaAba.length) {
      if (pastas.value.length) selecionarPasta(pastas.value[0]);
      return;
    }

    const diretorioSalvo = consultarPastaSelecionadaDoStorage(
      abaSelecionada.value
    );

    if (!diretorioSalvo) {
      selecionarPasta(pastasDaAba[0]);
      return;
    }

    const selecionada = pastasDaAba.find(
      (p: IPasta) => p.diretorio === diretorioSalvo
    );

    if (!selecionada) {
      selecionarPasta(pastasDaAba[0]);
      return;
    }

    const indice = pastas.value.findIndex(
      (p: IPasta) => p.diretorio === diretorioSalvo
    );

    indice !== -1 && selecionarPasta(pastas.value[indice]);
  };

  const carregarPastas = async (): Promise<void> => {
    try {
      const resposta = await carregandoAsync(async () => {
        return await PastasService.getPastas();
      });

      pastas.value = resposta.map((pasta: any) => {
        const pastaModel = new PastaModel(pasta);
        pastaModel.projetos =
          pasta.projetos?.map((projeto: any) => new ProjetoModel(projeto)) ||
          [];
        return pastaModel;
      });
    } catch (error) {
      console.error('Falha ao obter as pastas', error);
      notificar('erro', 'Falha ao obter as pastas');
    }
  };

  const selecionarPasta = (pasta: IPasta): void => {
    diretorioAcoes.value = [];

    const pastaComProjetosModels = new PastaModel(pasta);
    pastaComProjetosModels.projetos =
      pasta.projetos?.map((projeto: any) => new ProjetoModel(projeto)) || [];

    pastaSelecionada.value = pastaComProjetosModels;

    const acoes = consultarAcoesSelecionadas();
    const acaoPasta = acoes?.find((a: any) => a.diretorio === pasta.diretorio);

    if (acaoPasta?.diretorioAcoes)
      diretorioAcoes.value = acaoPasta.diretorioAcoes;

    if (pastaSelecionada.value.projetos) {
      pastaSelecionada.value.projetos.forEach((projeto: any) => {
        const comandos = acaoPasta?.projetos?.find(
          (p: any) => p.identificador === projeto.identificador
        )?.comandos;

        projeto.comandosSelecionados = comandos || [];
      });
    }

    triggerRef(pastaSelecionada);
    salvarPastaSelecionadaNoStorage();
  };

  const CHAVE_PASTA_SELECIONADA_POR_ABA = 'PastaSelecionadaPorAba';

  const salvarPastaSelecionadaNoStorage = (): void => {
    const dados = consultarPastasSelecionadasStorage();
    dados[abaSelecionada.value] = pastaSelecionada.value.diretorio;
    localStorage.setItem(
      CHAVE_PASTA_SELECIONADA_POR_ABA,
      JSON.stringify(dados)
    );
  };

  const consultarPastasSelecionadasStorage = (): Record<string, string> => {
    const dados = localStorage.getItem(CHAVE_PASTA_SELECIONADA_POR_ABA);
    if (!dados) return {};
    try {
      return JSON.parse(dados);
    } catch {
      return {};
    }
  };

  const consultarPastaSelecionadaDoStorage = (aba: string): string | null => {
    const dados = consultarPastasSelecionadasStorage();
    return dados[aba] || null;
  };

  const selecionarPastaDaAba = (aba: string): void => {
    if (!pastas.value.length) return;

    const pastasDaAba = pastas.value.filter((p: IPasta) => p.nomeAba === aba);
    if (!pastasDaAba.length) return;

    const diretorioSalvo = consultarPastaSelecionadaDoStorage(aba);
    const selecionada = diretorioSalvo
      ? pastasDaAba.find((p: IPasta) => p.diretorio === diretorioSalvo)
      : null;

    selecionarPasta(selecionada || pastasDaAba[0]);
  };

  const executarAcoes = async (): Promise<void> => {
    if (executando.value) return;

    localStorage.setItem(CHAVE_ABA_SELECIONADA, abaSelecionada.value);

    const pasta = pastaSelecionada.value as IPasta;
    const projetosComComandos = pasta.projetos.filter(
      (p: any) => p.comandosSelecionados && p.comandosSelecionados.length > 0
    );

    salvarMarcacoesPasta(pasta, diretorioAcoes.value);

    const payload =
      projetosComComandos.length > 0 ? construirPayloadSalvar(pasta) : null;

    executando.value = true;
    try {
      let executouAlgo = false;

      await carregandoAsync(async () => {
        if (diretorioAcoes.value.includes('IDE')) {
          const abriuIDE = await abrirPastaNaIDE(pasta, false);
          if (abriuIDE) executouAlgo = true;
        }

        if (diretorioAcoes.value.includes('CLI')) {
          const abriuCLI = await abrirPastaKiroCli(pasta, false);
          if (abriuCLI) executouAlgo = true;
        }

        if (payload) {
          await ComandosService.executarComando(payload);
          executouAlgo = true;
        }
      });

      if (executouAlgo) notificar('sucesso', 'Comando solicitado');
    } catch (error) {
      console.error('Falha ao executar as acoes: ', error);
      notificar('erro', 'Falha ao executar a ação', String(error));
    } finally {
      executando.value = false;
    }
  };

  const ORDEM_COMANDOS = [
    TIPO_COMANDO.INSTALAR.valor,
    TIPO_COMANDO.INICIAR.valor,
    TIPO_COMANDO.BUILDAR.valor,
    TIPO_COMANDO.ABRIR_NA_IDE.valor
  ];

  const ordenarComandos = (comandos: string[]): string[] => {
    return [...comandos].sort((a, b) => {
      const idxA = ORDEM_COMANDOS.indexOf(a);
      const idxB = ORDEM_COMANDOS.indexOf(b);
      return (idxA === -1 ? 999 : idxA) - (idxB === -1 ? 999 : idxB);
    });
  };

  const CHAVE_ACOES_SELECIONADAS = 'AcoesSelecionadas';

  const construirPayloadSalvar = (pasta: IPasta): PayloadComando => {
    const projetosComComandos = pasta.projetos.filter(
      (p: any) => p.comandosSelecionados && p.comandosSelecionados.length > 0
    );

    return {
      diretorio: pasta.diretorio,
      repositorioId: pasta.repositorioId || '',
      projetos: projetosComComandos.map((p: any) => ({
        identificador: p.identificador,
        nome: p.nome,
        comandos: ordenarComandos(p.comandosSelecionados || []),
        identificadorRepositorioAgregado: p.identificadorRepositorioAgregado,
        nomeRepositorio: p.nomeRepositorio
      }))
    };
  };

  const salvarMarcacoesPasta = (
    pasta: IPasta,
    acoesDiretorio: string[] = []
  ): void => {
    const payload = construirPayloadSalvar(pasta);
    const payloadComDiretorioAcoes = {
      ...payload,
      diretorioAcoes: acoesDiretorio
    };

    const salvarNoLocalStorage = (valor: any[]): void => {
      localStorage.setItem(CHAVE_ACOES_SELECIONADAS, JSON.stringify(valor));
    };

    let acoes = consultarAcoesSelecionadas();

    if (!acoes?.length) {
      salvarNoLocalStorage([payloadComDiretorioAcoes]);
      return;
    }

    const indice = acoes.findIndex((a: any) => a.diretorio === pasta.diretorio);

    indice === -1
      ? acoes.push(payloadComDiretorioAcoes)
      : acoes.splice(indice, 1, payloadComDiretorioAcoes);

    salvarNoLocalStorage(acoes);
  };

  const consultarAcoesSelecionadas = (): any[] | null => {
    const acoes = localStorage.getItem(CHAVE_ACOES_SELECIONADAS);
    if (!acoes) return null;
    try {
      return JSON.parse(acoes);
    } catch {
      return null;
    }
  };

  const executarMenu = async (pasta: IPasta, menuId: string): Promise<void> => {
    const sep = featuresStore.pathSeparator;
    const dir = pasta.subdiretorio
      ? `${pasta.diretorio}${sep}${pasta.subdiretorio}`
      : pasta.diretorio;
    const payload: PayloadMenuComando = {
      diretorio: dir,
      repositorioId: pasta.repositorioId || '',
      comandoId: menuId
    };

    notificar('sucesso', 'Comando solicitado');

    try {
      await ComandosService.executarComandoMenu(payload);
    } catch (error) {
      console.error('Falha ao executar o menu: ', error);
      notificar('erro', 'Falha ao executar o menu', String(error));
    }
  };

  const executarMenusMultiplos = async (
    pasta: IPasta,
    menuIds: string[]
  ): Promise<void> => {
    if (!menuIds.length) return;

    notificar('sucesso', `${menuIds.length} comando(s) solicitado(s)`);

    try {
      const sep = featuresStore.pathSeparator;
      const dir = pasta.subdiretorio
        ? `${pasta.diretorio}${sep}${pasta.subdiretorio}`
        : pasta.diretorio;

      for (const menuId of menuIds) {
        const payload: PayloadMenuComando = {
          diretorio: dir,
          repositorioId: pasta.repositorioId || '',
          comandoId: menuId
        };
        await ComandosService.executarComandoMenu(payload);
      }
    } catch (error) {
      console.error('Falha ao executar os menus: ', error);
      notificar('erro', 'Falha ao executar os menus', String(error));
    }
  };

  const exibirCadastroPasta = (pasta: IPasta): void => {
    exibirModalPasta.value = true;
    Object.assign(pastaSelecionada.value, pasta);
  };

  const editarRepositorio = (repositorioId: string): void => {
    router.push({
      name: 'repositorios',
      query: { editar: repositorioId, origem: 'pastas' }
    });
  };

  const menusProjetos: MenuProjeto[] = [
    {
      identificador: 1,
      titulo: 'Desmarcar todos',
      icone: 'mdi-close-box-multiple-outline',
      acao: (projeto: any) => {
        projeto.comandosSelecionados = [];
      }
    },
    {
      identificador: 2,
      titulo: 'Abrir no Explorer',
      icone: 'mdi-folder-open',
      acao: (projeto: any) => {
        const sep = featuresStore.pathSeparator;
        const dir = `${pastaSelecionada.value.diretorio}${sep}${projeto.nomeRepositorio}${sep}${projeto.subdiretorio}`;
        const comando = featuresStore.isWindows
          ? `cd "${dir}"; explorer .; Exit;`
          : `cd "${dir}"; xdg-open .; Exit;`;
        executarComandoAvulso(comando);
      }
    },
    {
      identificador: 3,
      titulo: 'Abrir no Terminal',
      icone: 'mdi-console',
      acao: (projeto: any) => {
        const sep = featuresStore.pathSeparator;
        const dir = `${pastaSelecionada.value.diretorio}${sep}${projeto.nomeRepositorio}${sep}${projeto.subdiretorio}`;
        const comando = featuresStore.isWindows
          ? `cd ${dir}; pwsh.exe;`
          : `cd "${dir}";`;
        executarComandoAvulso(comando);
      }
    }
  ];

  const menusProjetoDisponiveis = (projeto: any): MenuProjeto[] => {
    let menus = [...menusProjetos];

    if (projeto.arquivoCoverage) {
      menus.push({
        identificador: 5,
        titulo: 'Abrir coverage',
        icone: 'mdi-file-chart',
        acao: (projeto: any) => {
          const sep = featuresStore.pathSeparator;
          const comando = `cd "${pastaSelecionada.value.diretorio}${sep}${projeto.nomeRepositorio}${sep}${projeto.arquivoCoverage}"`;
          executarComandoAvulso(comando);
        }
      });
    }

    return menus;
  };

  const executarComandoAvulso = async (comando: string): Promise<void> => {
    try {
      await ComandosService.executarComandoAvulso({
        comando
      });
      notificar('sucesso', 'Comando solicitado');
    } catch (error) {
      console.error('Falha ao executar o comando avulso: ', error);
      notificar('erro', 'Falha ao executar o comando', String(error));
    }
  };

  const atualizarIndicesPastas = async (): Promise<void> => {
    try {
      await PastasService.atualizarIndices(
        pastasNaoFixadas.value
          .filter((p: IPasta) => p.identificador)
          .map((p: IPasta, index: number) => ({
            identificador: p.identificador,
            indice: index
          }))
      );
    } catch (error) {
      console.error('Falha ao atualizar a ordem das pastas: ', error);
      notificar('erro', 'Falha ao atualizar a ordem das pastas');
    }
  };

  const toggleFixarPasta = async (pasta: IPasta): Promise<void> => {
    try {
      pasta.fixada
        ? await PastasService.desfixar(pasta.identificador)
        : await PastasService.fixar(pasta.identificador);
      await carregarPastas();
    } catch (error) {
      notificar('erro', 'Falha ao fixar/desafixar pasta');
    }
  };

  const atualizarOrdemFixadas = async (): Promise<void> => {
    try {
      await PastasService.reordenarFixadas(
        pastasFixadas.value.map((p: IPasta, index: number) => ({
          identificador: p.identificador,
          indice: index
        }))
      );
    } catch (error) {
      notificar('erro', 'Falha ao reordenar pastas fixadas');
    }
  };

  const toggleExpandirProjeto = async (projeto: any): Promise<void> => {
    const novoEstado = !projeto.expandido;

    try {
      await PastasService.atualizarExpandido({
        pastaId: pastaSelecionada.value.identificador || '',
        projetoId: projeto.identificador,
        expandido: novoEstado
      });

      projeto.expandido = novoEstado;
    } catch (error) {
      console.error(
        'Falha ao atualizar o estado expandido do projeto: ',
        error
      );
      notificar('erro', 'Falha ao atualizar o estado do projeto');
    }
  };

  const iconeAcaoMenu = computed(() => (comando: string) => {
    return comando === TIPO_COMANDO.ABRIR_NA_IDE.valor
      ? 'mdi-open-in-new'
      : 'mdi-flash';
  });

  const executarAcaoMenuAvulso = async (projeto: IProjeto, comando: string) => {
    const projetoComando = Object.assign({}, projeto);

    projetoComando.comandos = [comando];

    const payload: PayloadComando = {
      diretorio: pastaSelecionada.value.diretorio,
      repositorioId: pastaSelecionada.value.repositorioId || '',
      projetos: [projetoComando]
    };

    notificar('sucesso', 'Comando solicitado');

    try {
      await carregandoAsync(async () => {
        await ComandosService.executarComando(payload);
      });
    } catch (error) {
      console.error('Falha ao executar a acao: ', error);
      notificar('erro', 'Falha ao executar a ação', String(error));
    }
  };

  const abrirDiretorio = async (diretorio: string): Promise<void> => {
    try {
      await ComandosService.abrirDiretorio(diretorio);
      notificar('sucesso', 'Diretório aberto');
    } catch (error) {
      console.error('Falha ao abrir o diretório: ', error);
      notificar('erro', 'Falha ao abrir o diretório', String(error));
    }
  };

  const ocultarPasta = async (diretorio: string): Promise<void> => {
    try {
      await PastasService.ocultar(diretorio);
      pastas.value = pastas.value.filter(
        (p: IPasta) => p.diretorio !== diretorio
      );
      notificar('sucesso', 'Pasta ocultada');
      await pastasOcultas.value?.recarregar();
    } catch (error) {
      console.error('Falha ao ocultar pasta:', error);
      notificar('erro', 'Falha ao ocultar pasta');
    }
  };

  const excluirPasta = async (diretorio: string): Promise<void> => {
    const confirmado = confirm(
      `Tem certeza que deseja excluir permanentemente a pasta?\n\n${diretorio}\n\nEsta ação não pode ser desfeita.`
    );
    if (!confirmado) return;

    try {
      await PastasService.excluir(diretorio);
      pastas.value = pastas.value.filter(
        (p: IPasta) => p.diretorio !== diretorio
      );
      notificar('sucesso', 'Pasta excluída');
    } catch (error) {
      console.error('Falha ao excluir pasta:', error);
      notificar('erro', 'Falha ao excluir pasta', String(error));
    }
  };

  const reverterSkipWorktree = async (pasta: IPasta): Promise<void> => {
    const confirmado = confirm(
      `Remover skip-worktree de todos os arquivos?\n\n${pasta.diretorio}`
    );
    if (!confirmado) return;

    try {
      const resultados = await ComandosService.reverterSkipWorktree({
        diretorio: pasta.diretorio
      });
      const sucessos = resultados.filter(r => r.includes(': OK')).length;
      const falhas = resultados.filter(
        r =>
          !r.includes('OK') &&
          !r.includes('Nenhum') &&
          !r.includes('não é um repositório')
      );

      if (sucessos > 0)
        notificar('sucesso', `Skip-worktree revertido: ${sucessos} arquivo(s)`);

      if (resultados.length > 0 && sucessos === 0)
        notificar('aviso', resultados[0]);

      if (falhas.length > 0)
        notificar('erro', `${falhas.length} falha(s)`, falhas.join('\n'));
    } catch (error) {
      notificar('erro', 'Falha ao reverter skip-worktree', String(error));
    }
  };

  const abrirPastaNaIDE = async (
    pasta: IPasta,
    notificarUsuario = true
  ): Promise<boolean> => {
    try {
      if (!pasta.ideIdentificador) {
        if (notificarUsuario)
          notificar('aviso', 'Nenhuma IDE configurada para este repositório');
        return false;
      }

      let diretorioCompleto = pasta.diretorio;
      if (pasta.subdiretorio)
        diretorioCompleto += `${featuresStore.pathSeparator}${pasta.subdiretorio}`;

      const executar = async (): Promise<void> => {
        await ComandosService.abrirPastaIDE({
          diretorio: diretorioCompleto,
          ideIdentificador: pasta.ideIdentificador!,
          perfilVSCode: pasta.perfilVSCode,
          abrirWorkspace: pasta.abrirWorkspace
        });
      };

      notificarUsuario ? await carregandoAsync(executar) : await executar();

      if (notificarUsuario) notificar('sucesso', 'Abrindo pasta na IDE');
      return true;
    } catch (error) {
      if (!notificarUsuario) throw error;
      console.error('Falha ao abrir na IDE: ', error);
      notificar('erro', 'Falha ao abrir na IDE', String(error));
      return false;
    }
  };

  const abrirPastaKiroCli = async (
    pasta: IPasta,
    notificarUsuario = true
  ): Promise<boolean> => {
    try {
      if (!pasta.cliComando) {
        if (notificarUsuario)
          notificar('aviso', 'Nenhuma CLI configurada para este repositório');
        return false;
      }

      let diretorio = pasta.diretorio;
      if (pasta.subdiretorio)
        diretorio += `${featuresStore.pathSeparator}${pasta.subdiretorio}`;

      const comandoCli = pasta.cliComandoComplementar
        ? `${pasta.cliComando} ${pasta.cliComandoComplementar}`
        : pasta.cliComando;

      const comando = `cd "${diretorio}"; ${comandoCli}`;
      await ComandosService.executarComandoAvulso({
        comando,
        perfilTerminal: pasta.perfilTerminal,
        githubToken: pasta.githubToken,
        complementoTerminal: pasta.complementoTerminal
      });
      if (notificarUsuario) notificar('sucesso', `Abrindo ${comandoCli}`);
      return true;
    } catch (error) {
      if (!notificarUsuario) throw error;
      notificar('erro', 'Falha ao abrir CLI', String(error));
      return false;
    }
  };
</script>

<style scoped>
  .altura-limitada {
    height: calc(100dvh - 140px);
    overflow: auto;
  }

  .altura-acoes {
    height: calc(100dvh - 140px);
  }

  .corpo-acoes {
    overflow: auto;
  }

  :deep(.v-switch .v-label) {
    padding-left: 16px;
  }

  :deep(.v-switch .v-input__append .v-icon) {
    color: rgb(var(--v-theme-primary));
  }

  .drag-area {
    min-height: 50px;
  }
</style>
