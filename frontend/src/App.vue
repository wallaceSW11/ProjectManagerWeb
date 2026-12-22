<template>
  <v-overlay
    v-if="!ehMonitoramento"
    v-model="exibirCarregando"
    class="d-flex flex-column align-center justify-center text-center"
    persistent
    scrim="#121212dd"
    opacity=".9"
  >
    <div
      v-if="exibirConteudoCarregando"
      class="bg-surface rounded-xl px-8 py-6 d-flex flex-column align-center"
    >
      <div class="d-flex align-center mb-3">
        <img
          :src="logo"
          width="24px"
          height="24px"
        />
        <h2 class="ml-2text-h5 font-weight-bold">Project Manager Web</h2>
      </div>

      <v-progress-circular
        indeterminate
        color="primary"
        size="32"
        width="6"
        class="mb-4"
      />

      <span class="text-subtitle-1 font-italic">
        {{ mensagem }}
      </span>
    </div>
  </v-overlay>

  <SnackbarNotificacao />

  <v-app>
    <v-app-bar v-if="!ehMonitoramento">
      <v-app-bar-title>
        <img
          :src="logo"
          width="20px"
        />
        Project Manager Web
      </v-app-bar-title>

      <div class="d-flex align-center">
        <v-btn
          class="text-none"
          @click="exibirModalClone = true"
        >
          <v-icon
            class="pr-2"
            color="primary"
          >
            mdi-git
          </v-icon>
          Clonar
        </v-btn>
        <v-btn
          class="text-none"
          :to="{ name: 'pastas' }"
        >
          <v-icon
            class="pr-2"
            color="primary"
          >
            mdi-folder
          </v-icon>
          Pastas
        </v-btn>
        <v-btn
          class="text-none"
          :to="{ name: 'repositorios' }"
        >
          <v-icon
            class="pr-2"
            color="primary"
          >
            mdi-source-repository
          </v-icon>
          Repositórios
        </v-btn>
        <v-btn
          class="text-none"
          :to="{ name: 'ides' }"
        >
          <v-icon
            class="pr-2"
            color="primary"
          >
            mdi-application-cog
          </v-icon>
          IDEs
        </v-btn>
        <v-btn
          v-if="featuresStore.iis"
          class="text-none"
          @click="exibirModalSites = true"
        >
          <v-icon
            class="pr-2"
            color="primary"
          >
            mdi-web
          </v-icon>
          Sites IIS
        </v-btn>
        <v-menu v-if="featuresStore.deploy">
          <template v-slot:activator="{ props }">
            <v-btn
              class="text-none"
              v-bind="props"
            >
              <v-icon
                class="pr-2"
                color="success"
              >
                mdi-cloud-upload
              </v-icon>
              Deploy
              <v-icon>mdi-menu-down</v-icon>
            </v-btn>
          </template>
          <v-list>
            <v-list-item :to="{ name: 'sites-iis' }">
              <v-list-item-title>
                <v-icon
                  size="small"
                  class="mr-2"
                  color="primary"
                >
                  mdi-cog-box
                </v-icon>
                Gerenciar sites
              </v-list-item-title>
            </v-list-item>
            <v-divider
              v-if="sitesParaDeploy.length > 0"
              class="my-1"
            />
            <v-list-item
              v-for="site in sitesParaDeploy"
              :key="site.identificador"
              @click="dispararDeploy(site)"
            >
              <v-list-item-title>
                <v-icon
                  size="small"
                  class="mr-2"
                >
                  mdi-rocket-launch
                </v-icon>
                Atualizar {{ site.titulo }}
              </v-list-item-title>
            </v-list-item>
            <v-list-item
              v-if="sitesParaDeploy.length === 0"
              disabled
            >
              <v-list-item-title class="text-grey">
                Nenhum site cadastrado
              </v-list-item-title>
            </v-list-item>
          </v-list>
        </v-menu>

        <v-divider
          vertical
          class="mx-2"
          style="height: 32px; align-self: center"
        />

        <v-tooltip
          text="Comandos executados"
          location="bottom"
        >
          <template #activator="{ props }">
            <v-btn
              icon
              v-bind="props"
              @click="abrirHistoricoComandos"
            >
              <v-icon color="primary">mdi-history</v-icon>
            </v-btn>
          </template>
        </v-tooltip>

        <v-tooltip
          text="Gerar relatório de consumo"
          location="bottom"
        >
          <template #activator="{ props }">
            <v-btn
              icon
              v-bind="props"
              @click="abrirModalRelatorioConsumo"
            >
              <v-icon color="primary">mdi-file-chart-outline</v-icon>
            </v-btn>
          </template>
        </v-tooltip>

        <v-btn
          icon
          :to="{ name: 'configuracao' }"
        >
          <v-icon color="primary">mdi-cog</v-icon>
        </v-btn>

        <v-menu
          v-model="menuAtualizacaoAberto"
          :close-on-content-click="false"
        >
          <template v-slot:activator="{ props }">
            <v-btn
              icon
              v-bind="props"
              :loading="versaoStore.carregando"
            >
              <v-badge
                v-if="versaoStore.temAtualizacao"
                dot
                color="error"
              >
                <v-icon color="primary">mdi-download</v-icon>
              </v-badge>
              <v-icon
                v-else
                color="primary"
              >
                mdi-download
              </v-icon>
            </v-btn>
          </template>

          <v-list density="compact">
            <v-list-item v-if="versaoStore.versaoAtual">
              <v-list-item-title class="text-body-2">
                Versão atual:
                <strong>{{ versaoStore.versaoAtual }}</strong>
              </v-list-item-title>
            </v-list-item>

            <v-list-item v-if="versaoStore.carregando">
              <v-list-item-title class="text-body-2 text-grey">
                <v-icon
                  size="small"
                  class="mr-1"
                >
                  mdi-loading mdi-spin
                </v-icon>
                Verificando...
              </v-list-item-title>
            </v-list-item>

            <v-list-item v-if="versaoStore.temAtualizacao">
              <v-list-item-title
                class="text-body-2 text-success font-weight-bold"
              >
                <v-icon
                  size="small"
                  class="mr-1"
                  color="success"
                >
                  mdi-alert
                </v-icon>
                Nova versão: {{ versaoStore.versaoNova }}
              </v-list-item-title>
            </v-list-item>

            <v-divider class="my-1" />

            <v-list-item
              v-if="versaoStore.temAtualizacao"
              @click.stop="atualizarAgora"
            >
              <v-list-item-title class="text-body-2">
                <v-icon
                  size="small"
                  class="mr-1"
                  color="success"
                >
                  mdi-update
                </v-icon>
                Atualizar agora
              </v-list-item-title>
            </v-list-item>

            <v-list-item
              @click.stop="
                menuAtualizacaoAberto = true;
                verificarAtualizacaoManual();
              "
            >
              <v-list-item-title class="text-body-2">
                <v-icon
                  size="small"
                  class="mr-1"
                >
                  mdi-refresh
                </v-icon>
                Verificar atualizações
              </v-list-item-title>
            </v-list-item>
          </v-list>
        </v-menu>
      </div>
    </v-app-bar>

    <v-main>
      <router-view />
    </v-main>
  </v-app>

  <CloneGit v-model="exibirModalClone" />
  <SitesGerenciamento v-model="exibirModalSites" />
  <ModalHistoricoComandos
    v-model="exibirHistoricoComandos"
    :itens="historicoComandos"
    :carregando="carregandoHistorico"
  />
  <ModalRelatorioConsumo
    v-model="exibirModalRelatorioConsumo"
    :carregando-dias="carregandoDiasRelatorio"
  />
</template>

<script setup>
  import { computed, onBeforeUnmount, onMounted, ref } from 'vue';
  import { useRoute } from 'vue-router';
  import logo from '@/assets/logo.svg';
  import SnackbarNotificacao from '@/components/comum/SnackbarNotificacao.vue';
  import CloneGit from '@/components/clone/CloneGit.vue';
  import eventBus, { notificar } from '@/utils/eventBus';
  import SitesGerenciamento from '@/components/sites/SitesGerenciamento.vue';
  import ModalHistoricoComandos from '@/components/configuracao/ModalHistoricoComandos.vue';
  import ModalRelatorioConsumo from '@/components/configuracao/ModalRelatorioConsumo.vue';
  import ComandosService from '@/services/ComandosService';
  import { UX_CONFIG } from '@/constants/geral-constants';
  import { useSiteIISStore } from '@/stores/siteIIS';
  import { useFeaturesStore } from '@/stores/features';
  import { useUsoStore } from '@/stores/uso';
  import { useVersaoStore } from '@/stores/useVersaoStore';

  const route = useRoute();
  const ehMonitoramento = computed(() => route.name === 'monitoramento');

  const exibirModalClone = ref(false);
  const exibirModalSites = ref(false);
  const exibirHistoricoComandos = ref(false);
  const historicoComandos = ref([]);
  const carregandoHistorico = ref(false);
  const exibirModalRelatorioConsumo = ref(false);
  const carregandoDiasRelatorio = ref(false);

  const featuresStore = useFeaturesStore();
  const siteIISStore = useSiteIISStore();
  const usoStore = useUsoStore();
  const versaoStore = useVersaoStore();
  const sitesParaDeploy = ref([]);

  const abrirHistoricoComandos = async () => {
    exibirHistoricoComandos.value = true;
    carregandoHistorico.value = true;

    try {
      historicoComandos.value = await ComandosService.obterHistorico();
    } catch (error) {
      notificar('erro', 'Falha ao carregar histórico', error.message);
    } finally {
      carregandoHistorico.value = false;
    }
  };

  const abrirModalRelatorioConsumo = async () => {
    exibirModalRelatorioConsumo.value = true;
    carregandoDiasRelatorio.value = true;

    try {
      await usoStore.carregarDias();
    } catch (error) {
      notificar('erro', 'Falha ao carregar dias', error.message);
    } finally {
      carregandoDiasRelatorio.value = false;
    }
  };

  const carregarSitesParaDeploy = async () => {
    try {
      await siteIISStore.carregarSites();
      sitesParaDeploy.value = siteIISStore.sites;
    } catch (error) {
      console.error('Erro ao carregar sites:', error);
    }
  };

  // Expor função para recarregar sites (para ser chamada após salvar)
  window.recarregarSitesParaDeploy = carregarSitesParaDeploy;

  const dispararDeploy = async site => {
    try {
      await siteIISStore.dispararDeploy(site.identificador);
      // O acompanhamento será feito via janela do PowerShell
    } catch (error) {
      console.error('Erro ao disparar deploy:', error);
    }
  };

  const atualizarAgora = async () => {
    const versaoAnterior = versaoStore.versaoAtual;

    try {
      await versaoStore.atualizarAplicacao();
    } catch {
      notificar('erro', 'Falha ao iniciar atualização');
      return;
    }

    notificar(
      'sucesso',
      'Atualização iniciada',
      'Acompanhe o progresso no terminal.'
    );

    notificar('aviso', 'Aguardando servidor reiniciar...');

    const aguardarReinicio = () => {
      return new Promise(resolve => {
        const maxTentativas = 60;
        const intervalo = 2000;
        let servidorFicouOffline = false;
        let tentativas = 0;

        const verificar = async () => {
          tentativas++;
          try {
            const resposta = await fetch('/api/versao', { cache: 'no-store' });
            if (resposta.ok) {
              const dados = await resposta.json();
              const versaoMudou =
                versaoAnterior &&
                dados?.versaoAtual &&
                dados.versaoAtual !== versaoAnterior;

              if (servidorFicouOffline || versaoMudou) {
                resolve(true);
                return;
              }
            }
          } catch {
            servidorFicouOffline = true;
          }

          if (tentativas >= maxTentativas) {
            resolve(false);
            return;
          }

          setTimeout(verificar, intervalo);
        };

        setTimeout(verificar, intervalo);
      });
    };

    const reiniciou = await aguardarReinicio();
    if (!reiniciou) {
      notificar(
        'aviso',
        'Servidor ainda não respondeu',
        'Acompanhe o terminal e recarregue a página ao concluir.'
      );
      return;
    }

    window.location.reload();
  };

  const verificarAtualizacaoManual = async () => {
    await versaoStore.verificarAtualizacao();
    if (versaoStore.erro)
      notificar('erro', 'Falha ao verificar atualizações', versaoStore.erro);
    else if (versaoStore.temAtualizacao)
      notificar('sucesso', `Nova versão disponível: ${versaoStore.versaoNova}`);
    else notificar('sucesso', 'Você está na versão mais recente');
  };

  const menuAtualizacaoAberto = ref(false);
  const exibirCarregando = ref(false);
  const exibirConteudoCarregando = ref(false);
  const mensagem = ref('Carregando...');
  let timeoutDelayCarregando = null;

  const handleCarregando = ({ exibir, texto }) => {
    exibirCarregando.value = exibir;
    mensagem.value = texto;

    if (exibir) {
      // Inicia o delay para mostrar o conteúdo
      timeoutDelayCarregando = setTimeout(() => {
        if (exibirCarregando.value) {
          exibirConteudoCarregando.value = true;
        }
      }, UX_CONFIG.DELAY_LOADING_MS);
    } else {
      // Cancela o timeout se o loading terminar antes do delay
      if (timeoutDelayCarregando) {
        clearTimeout(timeoutDelayCarregando);
        timeoutDelayCarregando = null;
      }
      exibirConteudoCarregando.value = false;
    }
  };

  onMounted(async () => {
    // Configura o listener do evento de carregamento
    eventBus.on('carregando', handleCarregando);

    await featuresStore.carregar();
    versaoStore.carregar();

    if (featuresStore.iis) {
      await carregarSitesParaDeploy();
    }
  });

  onBeforeUnmount(() => {
    eventBus.off('carregando', handleCarregando);

    // Limpa o timeout se ainda estiver ativo
    if (timeoutDelayCarregando) {
      clearTimeout(timeoutDelayCarregando);
      timeoutDelayCarregando = null;
    }
  });
</script>

<style>
  .v-main {
    overflow: hidden;
  }
</style>
