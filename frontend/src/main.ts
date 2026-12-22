import { createApp } from 'vue';
import { createPinia } from 'pinia';
import './style.css';
import App from './App.vue';
import router from './router';
import { vuetify } from './plugins/vuetify';
import { useConfiguracaoStore } from './stores/configuracao';

import BotaoPrimario from './components/comum/botao/BotaoPrimario.vue';
import BotaoSecundario from './components/comum/botao/BotaoSecundario.vue';
import BotaoTerciario from './components/comum/botao/BotaoTerciario.vue';
import ModalPadrao from './components/comum/ModalPadrao.vue';
import IconeComTooltip from './components/comum/botao/IconeComTooltip.vue';

function registrarServiceWorker(): void {
  if (!import.meta.env.PROD || !('serviceWorker' in navigator)) return;

  const tinhaController = Boolean(navigator.serviceWorker.controller);
  let recarregando = false;

  navigator.serviceWorker.addEventListener('controllerchange', () => {
    if (!tinhaController || recarregando) return;
    recarregando = true;
    window.location.reload();
  });

  window.addEventListener('load', async () => {
    try {
      const registration = await navigator.serviceWorker.register('/sw.js', {
        scope: '/',
        updateViaCache: 'none'
      });

      document.addEventListener('visibilitychange', () => {
        if (document.visibilityState === 'visible')
          registration.update().catch(() => undefined);
      });
    } catch (error) {
      console.error('Falha ao registrar service worker:', error);
    }
  });
}

async function initApp(): Promise<void> {
  registrarServiceWorker();

  const app = createApp(App);
  const pinia = createPinia();

  app.use(pinia);
  app.use(router);
  app.use(vuetify);

  app.component('BotaoPrimario', BotaoPrimario);
  app.component('BotaoSecundario', BotaoSecundario);
  app.component('BotaoTerciario', BotaoTerciario);
  app.component('ModalPadrao', ModalPadrao);
  app.component('IconeComTooltip', IconeComTooltip);

  const configuracaoStore = useConfiguracaoStore();
  await configuracaoStore.carregarConfiguracao();

  app.mount('#app');
}

initApp();
