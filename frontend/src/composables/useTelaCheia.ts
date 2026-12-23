import {
  computed,
  onBeforeUnmount,
  onMounted,
  ref,
  type ComputedRef,
  type Ref
} from 'vue';

interface ElementoComWebkit {
  webkitRequestFullscreen?: () => Promise<void>;
}

interface DocumentoComWebkit {
  webkitExitFullscreen?: () => Promise<void>;
  webkitFullscreenElement?: Element | null;
}

interface UseTelaCheiaReturn {
  emTelaCheia: Ref<boolean>;
  suportaTelaCheia: ComputedRef<boolean>;
  entrarTelaCheia: () => Promise<void>;
  sairTelaCheia: () => Promise<void>;
  alternarTelaCheia: () => Promise<void>;
}

const estaEmTelaCheia = (): boolean => {
  const documento = document as DocumentoComWebkit;
  return Boolean(
    document.fullscreenElement || documento.webkitFullscreenElement
  );
};

export function useTelaCheia(): UseTelaCheiaReturn {
  const emTelaCheia = ref(false);

  const atualizarEstado = (): void => {
    emTelaCheia.value = estaEmTelaCheia();
  };

  const entrarTelaCheia = async (): Promise<void> => {
    if (estaEmTelaCheia()) return;

    const raiz = document.documentElement as HTMLElement & ElementoComWebkit;
    const entrar =
      raiz.requestFullscreen?.bind(raiz) ??
      raiz.webkitRequestFullscreen?.bind(raiz);

    await entrar?.();
    atualizarEstado();
  };

  const sairTelaCheia = async (): Promise<void> => {
    if (!estaEmTelaCheia()) return;

    const documento = document as DocumentoComWebkit;
    const sair =
      document.exitFullscreen?.bind(document) ??
      documento.webkitExitFullscreen?.bind(documento);

    await sair?.();
    atualizarEstado();
  };

  const alternarTelaCheia = async (): Promise<void> => {
    await (estaEmTelaCheia() ? sairTelaCheia() : entrarTelaCheia());
  };

  const suportaTelaCheia = computed(() => {
    const raiz = document.documentElement as HTMLElement & ElementoComWebkit;
    return Boolean(raiz.requestFullscreen || raiz.webkitRequestFullscreen);
  });

  onMounted(() => {
    atualizarEstado();
    document.addEventListener('fullscreenchange', atualizarEstado);
    document.addEventListener('webkitfullscreenchange', atualizarEstado);
  });

  onBeforeUnmount(() => {
    document.removeEventListener('fullscreenchange', atualizarEstado);
    document.removeEventListener('webkitfullscreenchange', atualizarEstado);
  });

  return {
    emTelaCheia,
    suportaTelaCheia,
    entrarTelaCheia,
    sairTelaCheia,
    alternarTelaCheia
  };
}
