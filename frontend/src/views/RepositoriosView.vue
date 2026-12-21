<template>
  <v-container>
    <v-row no-gutters>
      <v-col cols="12">
        <div class="d-flex justify-space-between">
          <div>
            <h1>Repositórios</h1>
          </div>
        </div>
      </v-col>

      <v-col cols="12">
        <div class="d-flex justify-space-between align-center py-2">
          <BotaoTerciario
            v-if="!emModoCadastroEdicao"
            @click="prepararParaCadastro()"
            texto="Adicionar"
            icone="mdi-plus"
          />
        </div>
      </v-col>

      <v-col cols="12">
        <div>
          <v-tabs-window
            v-model="paginaPrincipal"
            class="altura-limitada"
          >
            <v-tabs-window-item>
              <ListaRepositorios
                :model-value="repositorios"
                @update:model-value="atualizarRepositorios"
                @editar="mudarParaEdicao"
                @excluir="excluirRepositorio"
                @duplicar="duplicarRepositorio"
                @ordenado="aoOrdenar"
              />
            </v-tabs-window-item>

            <v-tabs-window-item>
              <v-tabs v-model="paginaCadastro">
                <v-tab>Geral</v-tab>
                <v-tab>Tarefas</v-tab>
                <v-tab>IDE / Terminal</v-tab>
                <v-tab>Projetos</v-tab>
                <v-tab>Menu de contexo</v-tab>
                <v-tab>Perfis de Marcação</v-tab>
              </v-tabs>

              <v-tabs-window v-model="paginaCadastro">
                <v-tabs-window-item>
                  <div class="conteudo-aba">
                    <RepositorioCadastro
                      ref="repositorioCadastroRef"
                      v-model="repositorioSelecionado"
                      :repositorios="repositorios"
                      class="pt-4"
                    />
                  </div>
                </v-tabs-window-item>
                <v-tabs-window-item>
                  <div class="conteudo-aba">
                    <TarefasCadastro
                      v-model="repositorioSelecionado"
                      class="pt-4"
                    />
                  </div>
                </v-tabs-window-item>
                <v-tabs-window-item>
                  <div class="conteudo-aba">
                    <IDETerminalCadastro
                      v-model="repositorioSelecionado"
                      class="pt-4"
                    />
                  </div>
                </v-tabs-window-item>
                <v-tabs-window-item>
                  <div class="conteudo-aba">
                    <ProjetoCadastro v-model="repositorioSelecionado" />
                  </div>
                </v-tabs-window-item>
                <v-tabs-window-item>
                  <div class="conteudo-aba">
                    <MenuCadastro
                      v-model="repositorioSelecionado"
                      class="pt-4"
                    />
                  </div>
                </v-tabs-window-item>
                <v-tabs-window-item>
                  <div class="conteudo-aba">
                    <PerfilMarcacaoCadastro
                      v-model="repositorioSelecionado"
                      :repositorios="repositorios"
                      class="pt-4"
                    />
                  </div>
                </v-tabs-window-item>
              </v-tabs-window>
            </v-tabs-window-item>
          </v-tabs-window>
        </div>
      </v-col>

      <v-col
        cols="12"
        v-if="!emModoInicial"
      >
        <div class="d-flex align-center justify-end">
          <div>
            <BotaoPrimario
              @click="salvarAlteracoes"
              texto="Salvar"
              icone="mdi-check"
            />
            <BotaoSecundario
              @click="descartarAlteracoes"
              texto="Cancelar"
              icone="mdi-cancel"
            />
          </div>
        </div>
      </v-col>
    </v-row>
  </v-container>
</template>

<script setup lang="ts">
  import { computed, nextTick, onMounted, reactive, ref } from 'vue';
  import { useRoute, useRouter } from 'vue-router';
  import type { IRepositorio } from '@/types';
  import ListaRepositorios from '../components/repositorios/ListaRepositorios.vue';
  import RepositorioCadastro from '../components/repositorios/RepositorioCadastro.vue';
  import IDETerminalCadastro from '../components/repositorios/IDETerminalCadastro.vue';
  import RepositorioModel from '../models/RepositorioModel';
  import ProjetoModel from '@/models/ProjetoModel';
  import MenuModel from '@/models/MenuModel';
  import PerfilMarcacaoModel from '@/models/PerfilMarcacaoModel';
  import RepositoriosService from '../services/RepositoriosService';
  import MenuCadastro from '@/components/repositorios/MenuCadastro.vue';
  import ProjetoCadastro from '../components/repositorios/ProjetoCadastro.vue';
  import PerfilMarcacaoCadastro from '@/components/repositorios/PerfilMarcacaoCadastro.vue';
  import TarefasCadastro from '@/components/repositorios/TarefasCadastro.vue';
  import { carregandoAsync, notificar } from '@/utils/eventBus';
  import { MODO_OPERACAO } from '@/constants/geral-constants';

  const route = useRoute();
  const router = useRouter();

  const repositorios = reactive<IRepositorio[]>([]);
  const repositorioSelecionado = ref<IRepositorio>(new RepositorioModel());
  const paginaPrincipal = ref<number>(0);
  const paginaCadastro = ref<number>(0);
  const camposObrigatoriosPreenchidos = ref<boolean>(true);
  const voltarParaPastas = ref<boolean>(false);
  const repositorioCadastroRef = ref<{
    focarUrl: () => void;
    formRepositorio: { resetValidation: () => void };
  } | null>(null);

  const atualizarRepositorios = (
    repositoriosAtualizados: IRepositorio[]
  ): void => {
    repositorios.splice(0, repositorios.length, ...repositoriosAtualizados);
  };

  onMounted(async () => {
    await preencherRepositorios();
    const editarId = route.query.editar;
    if (typeof editarId !== 'string' || !editarId) return;
    const aberto = mudarParaEdicao(editarId);
    if (aberto) voltarParaPastas.value = route.query.origem === 'pastas';
    router.replace({ name: 'repositorios' });
  });

  const preencherRepositorios = async (): Promise<void> => {
    try {
      const resposta = await carregandoAsync(async () => {
        return await RepositoriosService.getRepositorios();
      });

      Object.assign(
        repositorios,
        resposta.map((r: any) => new RepositorioModel(r))
      );
    } catch (error) {
      console.error('Falha ao obter os relatorios:', error);
    }
  };

  const aoOrdenar = async (
    repositoriosOrdenados: IRepositorio[]
  ): Promise<void> => {
    try {
      const indices = repositoriosOrdenados.map((r, index) => ({
        identificador: r.identificador,
        indice: index
      }));

      await RepositoriosService.atualizarOrdem(indices);

      notificar('sucesso', 'Ordem salva');
    } catch (error) {
      console.error('Falha ao salvar ordem:', error);
      notificar('erro', 'Falha ao salvar a ordem');
    }
  };

  let modoOperacao = ref<string>(MODO_OPERACAO.INICIAL.valor);

  const emModoInicial = computed(
    () => modoOperacao.value === MODO_OPERACAO.INICIAL.valor
  );
  const emModoCadastro = computed(
    () => modoOperacao.value === MODO_OPERACAO.NOVO.valor
  );
  const emModoEdicao = computed(
    () => modoOperacao.value === MODO_OPERACAO.EDICAO.valor
  );
  const emModoCadastroEdicao = computed(
    () => emModoCadastro.value || emModoEdicao.value
  );

  const irParaListagem = (): void => {
    if (voltarParaPastas.value) {
      voltarParaPastas.value = false;
      router.push({ name: 'pastas' });
      return;
    }

    paginaPrincipal.value = 0;
    modoOperacao.value = MODO_OPERACAO.INICIAL.valor;
  };

  const irParaCadastro = (): void => {
    paginaCadastro.value = 0;
    paginaPrincipal.value = 1;
  };

  const mudarParaEdicao = (identificador: string): boolean => {
    const repo = repositorios.find(
      r => r.identificador.toLowerCase() === identificador.toLowerCase()
    );

    if (!repo) {
      notificar('erro', 'Repositorio nao encontrado');
      return false;
    }

    modoOperacao.value = MODO_OPERACAO.EDICAO.valor;
    Object.assign(repositorioSelecionado.value, new RepositorioModel(repo));
    irParaCadastro();
    return true;
  };

  const duplicarRepositorio = (repo: IRepositorio): void => {
    modoOperacao.value = MODO_OPERACAO.NOVO.valor;
    Object.assign(
      repositorioSelecionado.value,
      new RepositorioModel({
        ...repo,
        identificador: '',
        projetos: (repo.projetos || []).map(
          (p: any) => new ProjetoModel({ ...p, identificador: '' })
        ),
        menus: (repo.menus || []).map(
          (m: any) => new MenuModel({ ...m, identificador: '' })
        ),
        perfis: (repo.perfis || []).map(
          (p: any) => new PerfilMarcacaoModel({ ...p, identificador: '' })
        ),
        codigosTarefa: (repo.codigosTarefa || []).map((t: any) => ({
          ...t,
          identificador: crypto.randomUUID()
        }))
      })
    );
    irParaCadastro();
    nextTick(() => repositorioCadastroRef.value?.focarUrl());
  };

  const prepararParaCadastro = (): void => {
    modoOperacao.value = MODO_OPERACAO.NOVO.valor;
    limparCampos();
    irParaCadastro();
    nextTick(() => repositorioCadastroRef.value?.focarUrl());
  };

  const formularioValido = (): boolean => {
    return camposObrigatoriosPreenchidos.value;
  };

  const salvarAlteracoes = async (): Promise<void> => {
    if (!formularioValido()) return;

    try {
      emModoCadastro.value
        ? await criarRepositorio()
        : await atualizarRepositorio();
    } catch (error) {
      console.error('Falha ao salvar alteracoes: ', error);
      notificar('erro', 'Falha ao salvar alteracoes');
    }
  };

  const criarRepositorio = async (): Promise<void> => {
    try {
      await RepositoriosService.adicionarRepositorio(
        repositorioSelecionado.value
      );
      repositorios.push(new RepositorioModel(repositorioSelecionado.value));
      limparCampos();
      notificar('sucesso', 'Repositório cadastrado');
      irParaCadastro();
      nextTick(() => {
        repositorioCadastroRef.value?.formRepositorio.resetValidation();
        repositorioCadastroRef.value?.focarUrl();
      });
    } catch (error: any) {
      const msg = extrairMensagemErro(error);
      notificar('erro', 'Falha ao criar repositório', msg);
    }
  };

  const extrairMensagemErro = (error: any): string => {
    if (error?.response?.data) {
      const data = error.response.data;
      if (data.errors) {
        const erros = Object.entries(data.errors)
          .map(
            ([campo, mensagens]) =>
              `${campo}: ${(mensagens as string[]).join(', ')}`
          )
          .join('\n');
        if (erros) return erros;
      }
      if (data.title) return data.title;
      if (typeof data === 'string') return data;
    }
    return error?.message || 'Erro desconhecido';
  };

  const atualizarRepositorio = async (): Promise<void> => {
    try {
      await RepositoriosService.atualizarRepositorio(
        repositorioSelecionado.value
      );

      const indice = repositorios.findIndex(
        r => r.identificador === repositorioSelecionado.value.identificador
      );

      indice !== -1 &&
        Object.assign(repositorios[indice], repositorioSelecionado.value);

      limparCampos();
      notificar('sucesso', 'Repositório atualizado');
      irParaListagem();
    } catch (error: any) {
      const msg = extrairMensagemErro(error);
      notificar('erro', 'Falha ao atualizar repositório', msg);
    }
  };

  const excluirRepositorio = async (item: IRepositorio): Promise<void> => {
    const confirmDelete = confirm(
      `Deseja excluir o repositorio "${item.titulo}"?`
    );

    if (!confirmDelete) return;

    try {
      await RepositoriosService.excluirRepositorio(item);
      const indice = repositorios.findIndex(
        r => r.identificador === item.identificador
      );
      indice !== -1 && repositorios.splice(indice, 1);

      notificar('sucesso', 'Repositorio excluido');
    } catch (error) {
      console.error('Falha ao excluir repositorio' + error);
      notificar('erro', 'Falha ao excluir repositorio');
    }
  };

  const descartarAlteracoes = (): void => {
    limparCampos();
    irParaListagem();
  };

  const limparCampos = (): void => {
    Object.assign(repositorioSelecionado.value, new RepositorioModel());
  };
</script>

<style scoped>
  .altura-limitada {
    height: calc(100dvh - 220px);
    overflow: auto;
  }

  .conteudo-aba {
    height: calc(100dvh - 320px);
    overflow: auto;
  }
</style>
