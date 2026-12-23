<template>
  <section class="painel-esportivo">
    <div class="painel-esportivo-acoes">
      <v-btn
        class="painel-esportivo-acao"
        icon
        variant="plain"
        size="small"
        :ripple="false"
        title="Atualizar tela"
        @click="atualizarPagina"
      >
        <v-icon size="20">mdi-refresh</v-icon>
      </v-btn>

      <v-btn
        v-if="suportaTelaCheia"
        class="painel-esportivo-acao"
        icon
        variant="plain"
        size="small"
        :ripple="false"
        :title="tituloTelaCheia"
        @click="alternarTelaCheia"
      >
        <v-icon size="20">{{ iconeTelaCheia }}</v-icon>
      </v-btn>
    </div>

    <article class="painel-esportivo-instrumento">
      <div class="painel-esportivo-cpu-nome">{{ cpuNome }}</div>

      <div class="painel-esportivo-cpu-instrumento">
        <ContaGiros
          titulo="CPU"
          :valor="cpuPercentualExibido"
          cor="#74d94b"
          :animacao-entrada="animacaoEntradaAtiva"
          :detalhes="detalhesCpu"
          clicavel
          @animacao-entrada-concluida="registrarConclusaoAnimacao"
          @clicar="abrirModalProcessos('cpu')"
        />
      </div>
    </article>

    <aside class="painel-esportivo-centro">
      <span class="painel-esportivo-centro-rotulo">SISTEMA</span>
      <strong class="painel-esportivo-sistema">{{ sistemaOperacional }}</strong>
      <div class="painel-esportivo-divisor" />
      <span class="painel-esportivo-centro-rotulo">DISCO</span>
      <strong
        class="painel-esportivo-disco-disponivel"
        :style="{ color: corDisco }"
      >
        {{ discoDisponivelTexto }}
      </strong>
      <span class="painel-esportivo-disco-capacidade">
        {{ discoUsadaTexto }} em uso de {{ discoTotalTexto }}
      </span>
      <div class="painel-esportivo-disco-barra">
        <div
          class="painel-esportivo-disco-barra-preenchida"
          :style="{ width: discoBarraLargura, background: corDisco }"
        />
      </div>
      <span class="painel-esportivo-disco-temperatura">
        <v-icon
          size="14"
          color="#ff9f12"
        >
          mdi-thermometer
        </v-icon>
        {{ discoTemperaturaTexto }}
      </span>
      <div class="painel-esportivo-disco-io">
        <span class="painel-esportivo-disco-io-item">
          <v-icon
            size="13"
            color="#ff9f12"
          >
            mdi-eye
          </v-icon>
          {{ discoLeituraTexto }}
        </span>
        <span class="painel-esportivo-disco-io-item">
          <v-icon
            size="13"
            color="#74d94b"
          >
            mdi-pencil
          </v-icon>
          {{ discoEscritaTexto }}
        </span>
        <span class="painel-esportivo-disco-io-item">
          <v-icon
            size="13"
            color="#4bc3ff"
          >
            mdi-pulse
          </v-icon>
          {{ discoAtividadeTexto }}
        </span>
        <span class="painel-esportivo-disco-io-item">
          <v-icon
            size="13"
            color="#cfd4d5"
          >
            mdi-timer-outline
          </v-icon>
          {{ discoLatenciaTexto }}
        </span>
      </div>
      <template v-if="exibirSwap">
        <span class="painel-esportivo-centro-rotulo">SWAP</span>
        <strong class="painel-esportivo-swap-valores">
          {{ swapUsadaTexto }} / {{ swapTotalTexto }}
        </strong>
      </template>
      <div class="painel-esportivo-divisor" />
      <span class="painel-esportivo-centro-rotulo">REDE</span>
      <div class="painel-esportivo-rede">
        <span class="painel-esportivo-rede-item">
          <v-icon
            size="14"
            color="#74d94b"
          >
            mdi-arrow-up
          </v-icon>
          {{ redeUploadTexto }}
        </span>
        <span class="painel-esportivo-rede-item">
          <v-icon
            size="14"
            color="#ff9f12"
          >
            mdi-arrow-down
          </v-icon>
          {{ redeDownloadTexto }}
        </span>
      </div>
    </aside>

    <article class="painel-esportivo-instrumento">
      <div
        v-if="ramVelocidadeTexto"
        class="painel-esportivo-ram-velocidade"
      >
        {{ ramVelocidadeTexto }}
      </div>

      <ContaGiros
        titulo="RAM"
        :valor="ramPercentualExibido"
        cor="#ff9f12"
        :animacao-entrada="animacaoEntradaAtiva"
        :detalhes="detalhesRam"
        clicavel
        @animacao-entrada-concluida="registrarConclusaoAnimacao"
        @clicar="abrirModalProcessos('ram')"
      />
    </article>

    <ModalTopProcessos
      v-model="modalProcessosAberto"
      :tipo="modalProcessosTipo"
    />
  </section>
</template>

<script setup lang="ts">
  import { computed, onBeforeUnmount, onMounted, ref } from 'vue';
  import ContaGiros from '@/components/monitoramento/painel/ContaGiros.vue';
  import ModalTopProcessos from '@/components/monitoramento/ModalTopProcessos.vue';
  import { useMonitoramentoStore } from '@/stores/monitoramento';
  import { useTelaCheia } from '@/composables/useTelaCheia';
  import { ehDispositivoMovel } from '@/utils/dispositivoMovel';
  import { formatarDecimal } from '@/utils/formatarNumero';
  import type { TipoTopProcessos } from '@/types';

  const QUANTIDADE_CONTAGIROS = 2;
  const SWAP_PISO_BYTES = 100 * 1024 * 1024;
  const DISCO_LIVRE_LARANJA = 20;
  const DISCO_LIVRE_VERMELHO = 10;

  const monitoramentoStore = useMonitoramentoStore();
  const { emTelaCheia, suportaTelaCheia, entrarTelaCheia, alternarTelaCheia } =
    useTelaCheia();

  const modalProcessosAberto = ref(false);
  const modalProcessosTipo = ref<TipoTopProcessos>('cpu');

  const abrirModalProcessos = (tipo: TipoTopProcessos): void => {
    modalProcessosTipo.value = tipo;
    modalProcessosAberto.value = true;
  };

  const iconeTelaCheia = computed(() =>
    emTelaCheia.value ? 'mdi-fullscreen-exit' : 'mdi-fullscreen'
  );

  const tituloTelaCheia = computed(() =>
    emTelaCheia.value ? 'Sair da tela cheia' : 'Tela cheia'
  );

  const atualizarPagina = (): void => {
    window.location.reload();
  };

  const SELETOR_ACOES_PAINEL = '.painel-esportivo-acoes';
  let desmontado = false;
  let tentandoEntrarTelaCheia = false;

  const removerListenersPrimeiroToque = (): void => {
    document.removeEventListener('touchend', entrarNoPrimeiroToque);
    document.removeEventListener('click', entrarNoPrimeiroToque);
  };

  const clicarNasAcoes = (evento: Event): boolean =>
    evento.target instanceof Element &&
    Boolean(evento.target.closest(SELETOR_ACOES_PAINEL));

  const entrarNoPrimeiroToque = async (evento: Event): Promise<void> => {
    if (clicarNasAcoes(evento) || emTelaCheia.value) {
      removerListenersPrimeiroToque();
      return;
    }

    if (tentandoEntrarTelaCheia) return;

    tentandoEntrarTelaCheia = true;
    try {
      await entrarTelaCheia();
      if (emTelaCheia.value) removerListenersPrimeiroToque();
    } catch {
      return;
    } finally {
      tentandoEntrarTelaCheia = false;
    }
  };

  const registrarListenersPrimeiroToque = (): void => {
    if (desmontado) return;

    document.addEventListener('touchend', entrarNoPrimeiroToque);
    document.addEventListener('click', entrarNoPrimeiroToque);
  };

  const entrarTelaCheiaNoMovel = async (): Promise<void> => {
    if (!suportaTelaCheia.value || emTelaCheia.value || !ehDispositivoMovel())
      return;

    try {
      await entrarTelaCheia();
    } catch {
      registrarListenersPrimeiroToque();
      return;
    }

    if (!emTelaCheia.value) registrarListenersPrimeiroToque();
  };

  const conclusoesAnimacao = ref(0);
  const animacaoEntradaAtiva = ref(true);

  const registrarConclusaoAnimacao = (): void => {
    conclusoesAnimacao.value += 1;

    if (conclusoesAnimacao.value >= QUANTIDADE_CONTAGIROS)
      animacaoEntradaAtiva.value = false;
  };

  const formatarGb = (bytes: number | null): string =>
    bytes === null ? '--' : `${formatarDecimal(bytes / 1024 ** 3)} GB`;

  const formatarGbExibicao = (bytes: number | null): string => {
    if (animacaoEntradaAtiva.value) return '0 GB';

    return bytes === null ? '--' : formatarGb(bytes);
  };

  const formatarGbInteiroExibicao = (bytes: number | null): string => {
    if (animacaoEntradaAtiva.value) return '0 GB';
    if (bytes === null) return '--';

    return `${Math.round(bytes / 1024 ** 3)} GB`;
  };

  const formatarFrequencia = (mhz: number): string =>
    mhz >= 1000 ? `${(mhz / 1000).toFixed(2)} GHz` : `${Math.round(mhz)} MHz`;

  const cpuPercentual = computed(
    () => monitoramentoStore.snapshot?.cpuPercentual ?? null
  );

  const cpuPercentualExibido = computed(() =>
    animacaoEntradaAtiva.value ? null : cpuPercentual.value
  );

  const cpuNome = computed(() =>
    animacaoEntradaAtiva.value
      ? '--'
      : monitoramentoStore.snapshot?.cpuNome || '--'
  );

  const cpuFrequenciaTexto = computed(() => {
    if (animacaoEntradaAtiva.value) return '0 MHz';

    const mhz = monitoramentoStore.snapshot?.cpuFrequenciaMhz ?? null;

    if (mhz === null) return '--';

    return formatarFrequencia(mhz);
  });

  const cpuTemperaturaTexto = computed(() => {
    if (animacaoEntradaAtiva.value) return '0°C';

    const celsius = monitoramentoStore.snapshot?.cpuTemperaturaCelsius ?? null;

    return celsius === null ? '--' : `${Math.round(celsius)}°C`;
  });

  const ramUsadaBytes = computed(
    () => monitoramentoStore.snapshot?.ramUsadaBytes ?? null
  );

  const ramTotalBytes = computed(
    () => monitoramentoStore.snapshot?.ramTotalBytes ?? null
  );

  const ramPercentual = computed(() => {
    const usada = ramUsadaBytes.value;
    const total = ramTotalBytes.value;

    if (usada === null || total === null || total === 0) return null;

    return (usada / total) * 100;
  });

  const ramPercentualExibido = computed(() =>
    animacaoEntradaAtiva.value ? null : ramPercentual.value
  );

  const ramUsadaTexto = computed(() => formatarGbExibicao(ramUsadaBytes.value));
  const ramTotalTexto = computed(() => formatarGbExibicao(ramTotalBytes.value));

  const ramVelocidadeTexto = computed(() => {
    if (animacaoEntradaAtiva.value) return '';

    const mhz = monitoramentoStore.snapshot?.ramVelocidadeMhz ?? null;

    return mhz === null ? '' : `${Math.round(mhz)} MHz`;
  });

  const detalhesCpu = computed(() => [
    {
      icone: 'mdi-thermometer',
      cor: '#ff9f12',
      texto: cpuTemperaturaTexto.value
    },
    {
      icone: 'mdi-speedometer',
      cor: '#74d94b',
      texto: cpuFrequenciaTexto.value
    }
  ]);

  const detalhesRam = computed(() => [
    {
      icone: 'mdi-memory',
      cor: '#ff9f12',
      texto: ramUsadaTexto.value
    },
    {
      icone: 'mdi-memory',
      cor: '#899092',
      texto: ramTotalTexto.value
    }
  ]);

  const sistemaOperacional = computed(() =>
    animacaoEntradaAtiva.value
      ? '--'
      : monitoramentoStore.snapshot?.sistemaOperacional || '--'
  );

  const discoPercentualUso = computed(
    () => monitoramentoStore.snapshot?.discoPercentual ?? null
  );

  const discoUsadaBytes = computed(
    () => monitoramentoStore.snapshot?.discoUsadaBytes ?? null
  );

  const discoTotalBytes = computed(
    () => monitoramentoStore.snapshot?.discoTotalBytes ?? null
  );

  const discoDisponivelBytes = computed(
    () => monitoramentoStore.snapshot?.discoDisponivelBytes ?? null
  );

  const discoPercentualLivre = computed(() => {
    const disponivel = discoDisponivelBytes.value;
    const total = discoTotalBytes.value;

    if (disponivel === null || total === null || total === 0) return null;

    return (disponivel / total) * 100;
  });

  const corDisco = computed(() => {
    const livre = discoPercentualLivre.value;

    if (livre === null) return '#d2d7d7';
    if (livre < DISCO_LIVRE_VERMELHO) return '#ff3b30';
    if (livre < DISCO_LIVRE_LARANJA) return '#ff9f12';

    return '#74d94b';
  });

  const discoDisponivelTexto = computed(() => {
    if (animacaoEntradaAtiva.value) return '0 GB (0%)';

    const disponivel = discoDisponivelBytes.value;

    if (disponivel === null) return '--';

    const percentualUso = discoPercentualUso.value;
    const sufixoPercentual =
      percentualUso === null ? '' : ` (${Math.round(percentualUso)}%)`;

    return `${Math.round(disponivel / 1024 ** 3)} GB${sufixoPercentual}`;
  });

  const discoBarraLargura = computed(() => {
    if (animacaoEntradaAtiva.value) return '0%';

    const percentualUso = discoPercentualUso.value;

    if (percentualUso === null) return '0%';

    return `${Math.min(100, Math.max(0, percentualUso))}%`;
  });

  const discoUsadaTexto = computed(() =>
    formatarGbInteiroExibicao(discoUsadaBytes.value)
  );
  const discoTotalTexto = computed(() =>
    formatarGbInteiroExibicao(discoTotalBytes.value)
  );

  const discoTemperaturaTexto = computed(() => {
    if (animacaoEntradaAtiva.value) return '--';

    const celsius =
      monitoramentoStore.snapshot?.discoTemperaturaCelsius ?? null;

    return celsius === null ? '--' : `${Math.round(celsius)}°C`;
  });

  const discoLeituraBytesPorSegundo = computed(
    () => monitoramentoStore.snapshot?.discoLeituraBytesPorSegundo ?? null
  );

  const discoEscritaBytesPorSegundo = computed(
    () => monitoramentoStore.snapshot?.discoEscritaBytesPorSegundo ?? null
  );

  const discoAtividadePercentual = computed(
    () => monitoramentoStore.snapshot?.discoAtividadePercentual ?? null
  );

  const discoLatenciaLeituraMs = computed(
    () => monitoramentoStore.snapshot?.discoLatenciaLeituraMs ?? null
  );

  const formatarTaxaBytes = (bytesPorSegundo: number | null): string => {
    if (animacaoEntradaAtiva.value) return '--';
    if (bytesPorSegundo === null) return '--';

    const kb = bytesPorSegundo / 1024;

    return kb >= 1024
      ? `${formatarDecimal(kb / 1024)} MB/s`
      : `${formatarDecimal(kb)} KB/s`;
  };

  const discoLeituraTexto = computed(() =>
    formatarTaxaBytes(discoLeituraBytesPorSegundo.value)
  );

  const discoEscritaTexto = computed(() =>
    formatarTaxaBytes(discoEscritaBytesPorSegundo.value)
  );

  const discoAtividadeTexto = computed(() => {
    if (animacaoEntradaAtiva.value) return '--';

    const percentual = discoAtividadePercentual.value;

    return percentual === null ? '--' : `${Math.round(percentual)}%`;
  });

  const discoLatenciaTexto = computed(() => {
    if (animacaoEntradaAtiva.value) return '--';

    const latencia = discoLatenciaLeituraMs.value;

    return latencia === null ? '--' : `${formatarDecimal(latencia)} ms`;
  });

  const swapTotalBytes = computed(
    () => monitoramentoStore.snapshot?.swapTotalBytes ?? null
  );

  const swapUsadaBytes = computed(
    () => monitoramentoStore.snapshot?.swapUsadaBytes ?? null
  );

  const exibirSwap = computed(
    () =>
      !animacaoEntradaAtiva.value &&
      monitoramentoStore.plataforma === 'linux' &&
      swapTotalBytes.value !== null &&
      swapTotalBytes.value > 0 &&
      swapUsadaBytes.value !== null &&
      swapUsadaBytes.value >= SWAP_PISO_BYTES
  );

  const swapUsadaTexto = computed(() =>
    formatarGbExibicao(swapUsadaBytes.value)
  );
  const swapTotalTexto = computed(() =>
    formatarGbExibicao(swapTotalBytes.value)
  );

  const formatarRede = (bytesPorSegundo: number | null): string => {
    if (animacaoEntradaAtiva.value) return '--';
    if (bytesPorSegundo === null) return '--';

    const kbps = (bytesPorSegundo * 8) / 1000;

    return kbps >= 1000
      ? `${formatarDecimal(kbps / 1000)} Mbps`
      : `${formatarDecimal(kbps)} kbps`;
  };

  const redeUploadTexto = computed(() =>
    formatarRede(monitoramentoStore.snapshot?.redeUploadBytesPorSegundo ?? null)
  );

  const redeDownloadTexto = computed(() =>
    formatarRede(
      monitoramentoStore.snapshot?.redeDownloadBytesPorSegundo ?? null
    )
  );

  onMounted(() => {
    void entrarTelaCheiaNoMovel();
  });

  onBeforeUnmount(() => {
    desmontado = true;
    removerListenersPrimeiroToque();
  });
</script>

<style scoped>
  .painel-esportivo {
    flex: 1;
    position: relative;
    container-type: size;
    display: grid;
    grid-template-columns: minmax(0, 1fr) minmax(145px, 0.48fr) minmax(0, 1fr);
    align-items: center;
    overflow: hidden;
    color: #f3f4f4;
    background:
      radial-gradient(
        circle at 50% 50%,
        rgba(255, 255, 255, 0.035),
        transparent 48%
      ),
      linear-gradient(180deg, #101314 0%, #050708 100%);
  }

  .painel-esportivo::before {
    content: '';
    position: absolute;
    inset: 0;
    opacity: 0.08;
    pointer-events: none;
    background:
      repeating-linear-gradient(
        135deg,
        rgba(255, 255, 255, 0.07) 0 1px,
        transparent 1px 7px
      ),
      repeating-linear-gradient(
        45deg,
        rgba(255, 255, 255, 0.035) 0 1px,
        transparent 1px 7px
      );
  }

  .painel-esportivo-acoes {
    position: absolute;
    bottom: 4px;
    right: 4px;
    z-index: 4;
    display: flex;
    align-items: center;
  }

  .painel-esportivo-acao {
    color: #747c7e;
  }

  .painel-esportivo-instrumento {
    position: relative;
    z-index: 1;
    display: flex;
    align-items: center;
    justify-content: center;
    min-width: 0;
    min-height: 0;
  }

  .painel-esportivo-instrumento .conta-giros {
    transform: translateY(10px);
  }

  .painel-esportivo-cpu-nome,
  .painel-esportivo-ram-velocidade {
    position: absolute;
    z-index: 3;
    top: -6px;
    left: clamp(8px, 2vw, 28px);
    right: clamp(8px, 2vw, 28px);
    overflow: hidden;
    color: #cfd4d5;
    font-size: clamp(9px, 1.3vw, 14px);
    font-weight: 700;
    letter-spacing: 0.07em;
    text-align: center;
    text-overflow: ellipsis;
    text-transform: uppercase;
    white-space: nowrap;
  }

  .painel-esportivo-cpu-instrumento {
    display: flex;
    flex-direction: column;
    align-items: center;
    justify-content: center;
    width: 100%;
    min-width: 0;
    min-height: 0;
  }

  .painel-esportivo-centro {
    z-index: 1;
    display: flex;
    flex-direction: column;
    align-items: center;
    gap: clamp(4px, 0.9vh, 8px);
    padding: clamp(12px, 2.5vh, 24px) clamp(10px, 1.8vw, 22px);
    border: 1px solid rgba(255, 255, 255, 0.1);
    border-radius: 12px;
    background:
      linear-gradient(135deg, rgba(255, 255, 255, 0.04), transparent 40%),
      rgba(5, 7, 8, 0.76);
    box-shadow:
      inset 0 1px rgba(255, 255, 255, 0.06),
      0 14px 30px rgba(0, 0, 0, 0.28);
    text-align: center;
  }

  .painel-esportivo-centro-rotulo {
    color: #747c7e;
    font-size: clamp(8px, 1vw, 10px);
    font-weight: 700;
    letter-spacing: 0.14em;
  }

  .painel-esportivo-sistema {
    max-width: 100%;
    overflow: hidden;
    color: #edf0f0;
    font-size: clamp(10px, 1.4vw, 15px);
    font-weight: 600;
    text-overflow: ellipsis;
    white-space: nowrap;
  }

  .painel-esportivo-divisor {
    width: 100%;
    height: 1px;
    margin: clamp(3px, 0.8vh, 8px) 0;
    background: rgba(255, 255, 255, 0.11);
  }

  .painel-esportivo-disco-disponivel {
    font-size: clamp(18px, 2.5vw, 28px);
    font-variant-numeric: tabular-nums;
    white-space: nowrap;
  }

  .painel-esportivo-disco-barra {
    width: min(100%, 150px);
    height: 5px;
    border-radius: 3px;
    background: rgba(255, 255, 255, 0.1);
    overflow: hidden;
  }

  .painel-esportivo-disco-barra-preenchida {
    height: 100%;
    border-radius: 3px;
    transition: width 500ms ease;
  }

  .painel-esportivo-disco-capacidade {
    color: #899092;
    font-size: clamp(10px, 1.3vw, 14px);
    font-variant-numeric: tabular-nums;
    white-space: nowrap;
  }

  .painel-esportivo-disco-temperatura {
    display: inline-flex;
    align-items: center;
    gap: 4px;
    color: #a6adaf;
    font-size: clamp(10px, 1.3vw, 14px);
    font-variant-numeric: tabular-nums;
    white-space: nowrap;
  }

  .painel-esportivo-disco-io {
    display: grid;
    grid-template-columns: repeat(2, minmax(0, 1fr));
    width: min(100%, 150px);
    gap: 2px clamp(6px, 1vw, 12px);
    color: #a6adaf;
    font-size: clamp(9px, 1.15vw, 12px);
    font-variant-numeric: tabular-nums;
    white-space: nowrap;
  }

  .painel-esportivo-disco-io-item {
    display: inline-flex;
    align-items: center;
    justify-content: flex-start;
    gap: 3px;
    min-width: 0;
  }

  .painel-esportivo-swap-valores {
    color: #d2d7d7;
    font-size: clamp(12px, 1.5vw, 16px);
    font-variant-numeric: tabular-nums;
    white-space: nowrap;
  }

  .painel-esportivo-rede {
    display: grid;
    grid-template-columns: minmax(0, 1fr);
    width: min(100%, 70px);
    gap: 2px;
    color: #a6adaf;
    font-size: clamp(10px, 1.3vw, 14px);
    font-variant-numeric: tabular-nums;
    white-space: nowrap;
  }

  .painel-esportivo-rede-item {
    display: inline-flex;
    align-items: center;
    justify-content: flex-start;
    gap: 5px;
    min-width: 0;
  }

  @media (orientation: portrait) {
    .painel-esportivo {
      grid-template-columns: 1fr;
      grid-template-rows: repeat(3, minmax(0, 1fr));
      overflow-y: auto;
    }
  }
</style>
