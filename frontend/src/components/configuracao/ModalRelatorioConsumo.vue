<template>
  <ModalPadrao
    v-model="exibirModal"
    titulo="Relatório de consumo"
    textoBotaoPrimario="Gerar"
    textoBotaoSecundario="Fechar"
    iconeBotaoPrimario="mdi-file-chart-outline"
    iconeBotaoSecundario="mdi-close"
    larguraMinima="420px"
    larguraMaxima="500px"
    :desabilitarBotaoPrimario="
      !usoStore.diaSelecionado || usoStore.gerandoRelatorio
    "
    :desabilitarBotaoSecundario="usoStore.gerandoRelatorio"
    :acaoBotaoPrimario="gerarRelatorio"
    :acaoBotaoSecundario="fechar"
  >
    <v-select
      v-model="usoStore.diaSelecionado"
      label="Data"
      :items="diasDisponiveis"
      :loading="carregandoDias"
      no-data-text="Nenhum dia registrado"
      hide-details
    />
  </ModalPadrao>
</template>

<script setup lang="ts">
  import { computed } from 'vue';
  import ModalPadrao from '@/components/comum/ModalPadrao.vue';
  import { useUsoStore } from '@/stores/uso';
  import { notificar } from '@/utils/eventBus';

  interface Props {
    carregandoDias?: boolean;
  }

  withDefaults(defineProps<Props>(), {
    carregandoDias: false
  });

  const exibirModal = defineModel<boolean>({ default: false });

  const usoStore = useUsoStore();

  const diasDisponiveis = computed(() =>
    usoStore.dias.map(dia => ({
      title: new Date(`${dia.data}T12:00:00`).toLocaleDateString('pt-BR'),
      value: dia.data
    }))
  );

  const gerarRelatorio = async (): Promise<void> => {
    try {
      await usoStore.gerarRelatorio();
      notificar(
        'sucesso',
        'Relatório gerado',
        usoStore.ultimoRelatorio?.caminho ?? ''
      );
      fechar();
    } catch (error: any) {
      notificar('erro', 'Falha ao gerar relatório', error.message);
    }
  };

  const fechar = (): void => {
    exibirModal.value = false;
  };
</script>
