<template>
  <v-dialog
    v-model="exibirModal"
    fullscreen
    @keydown.esc="fechar"
  >
    <v-card class="d-flex flex-column fill-height">
      <v-toolbar
        color="surface"
        border="b"
        density="comfortable"
      >
        <v-icon class="ml-4 mr-2">mdi-history</v-icon>
        <v-toolbar-title>Comandos executados</v-toolbar-title>
        <v-spacer />
        <div class="mr-2">
          <IconeComTooltip
            icone="mdi-close"
            texto="Fechar"
            :acao="fechar"
            :top="false"
            bottom
          />
        </div>
      </v-toolbar>

      <v-card-text
        class="d-flex flex-column ga-4 pa-4 flex-grow-1 overflow-hidden"
      >
        <div class="d-flex flex-wrap ga-4 flex-grow-0">
          <v-text-field
            v-model="dataFiltro"
            label="Data"
            type="date"
            clearable
            hide-details
            class="campo-data flex-grow-0"
          />
          <v-text-field
            v-model="pesquisa"
            label="Pesquisar"
            placeholder="Filtrar por data, status ou comando..."
            prepend-inner-icon="mdi-magnify"
            clearable
            hide-details
            autocomplete="off"
            class="flex-grow-1"
          />
        </div>

        <v-data-table
          :headers="colunas"
          :items="itensFiltrados"
          :loading="carregando"
          :items-per-page="50"
          :items-per-page-options="[25, 50, 100, 250]"
          fixed-header
          density="compact"
          height="calc(100dvh - 230px)"
          loading-text="Carregando histórico..."
          no-data-text="Nenhum comando encontrado"
          items-per-page-text="Itens por página"
        >
          <template #[`item.data`]="{ item }">
            <span class="text-no-wrap text-body-2">{{ item.data || '-' }}</span>
          </template>

          <template #[`item.status`]="{ item }">
            <v-chip
              v-if="item.status"
              :color="obterCorStatus(item.status)"
              size="small"
              variant="tonal"
              class="text-no-wrap"
            >
              {{ item.status }}
            </v-chip>
            <span
              v-else
              class="text-body-2"
            >
              -
            </span>
          </template>

          <template #[`item.descricao`]="{ item }">
            <span class="descricao-comando text-body-2">
              {{ item.descricao }}
            </span>
          </template>

          <template #[`item.acoes`]="{ item }">
            <IconeComTooltip
              icone="mdi-content-copy"
              texto="Copiar linha"
              :acao="() => copiarLinha(item)"
            />
          </template>
        </v-data-table>
      </v-card-text>
    </v-card>
  </v-dialog>
</template>

<script setup lang="ts">
  import { computed, ref } from 'vue';
  import type { IHistoricoComando } from '@/types';
  import { notificar } from '@/utils/eventBus';
  import IconeComTooltip from '@/components/comum/botao/IconeComTooltip.vue';

  interface Props {
    itens: IHistoricoComando[];
    carregando?: boolean;
  }

  const props = withDefaults(defineProps<Props>(), {
    carregando: false
  });

  const exibirModal = defineModel<boolean>({ default: false });

  const obterDataAtual = (): string => {
    const agora = new Date();
    const ano = agora.getFullYear();
    const mes = String(agora.getMonth() + 1).padStart(2, '0');
    const dia = String(agora.getDate()).padStart(2, '0');
    return `${ano}-${mes}-${dia}`;
  };

  const pesquisa = ref<string>('');
  const dataFiltro = ref<string | null>(obterDataAtual());

  const colunas = [
    { title: 'Data', key: 'data', align: 'start', width: '170px' },
    { title: 'Status', key: 'status', align: 'start', width: '210px' },
    { title: 'Descrição', key: 'descricao', align: 'start' },
    {
      title: 'Ações',
      key: 'acoes',
      align: 'center',
      width: '80px',
      sortable: false
    }
  ] as const;

  const CORES_STATUS: Record<string, string> = {
    OK: 'success',
    ERRO: 'error',
    IGNORADO: 'warning',
    RESUMO: 'info',
    SOLICITADO: 'primary'
  };

  const itensFiltrados = computed<IHistoricoComando[]>(() => {
    const termo = (pesquisa.value ?? '').trim().toLowerCase();
    const data = (dataFiltro.value ?? '').trim();

    return props.itens.filter(item => {
      if (data && !item.data.startsWith(data)) return false;
      if (!termo) return true;
      return item.linhaOriginal.toLowerCase().includes(termo);
    });
  });

  const obterCorStatus = (status: string): string => {
    const statusNormalizado = status.toUpperCase();
    const chave = Object.keys(CORES_STATUS).find(prefixo =>
      statusNormalizado.includes(prefixo)
    );
    return chave ? CORES_STATUS[chave] : 'secondary';
  };

  const copiarLinha = async (item: IHistoricoComando): Promise<void> => {
    if (!navigator.clipboard?.writeText) {
      notificar(
        'erro',
        'Falha ao copiar linha',
        'Área de transferência indisponível neste contexto.'
      );
      return;
    }

    try {
      await navigator.clipboard.writeText(item.linhaOriginal);
      notificar('sucesso', 'Linha copiada para a área de transferência');
    } catch (error) {
      console.error('Erro ao copiar linha do histórico:', error);
      notificar('erro', 'Falha ao copiar linha');
    }
  };

  const fechar = (): void => {
    pesquisa.value = '';
    dataFiltro.value = obterDataAtual();
    exibirModal.value = false;
  };
</script>

<style scoped>
  .campo-data {
    width: 190px;
  }

  .descricao-comando {
    word-break: break-word;
    white-space: pre-wrap;
    font-family: monospace;
  }
</style>
