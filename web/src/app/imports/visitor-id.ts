const STORAGE_KEY = 'volumetra.visitor';

/** Sessão anônima: um número sorteado neste navegador, que dá acesso só ao que ele enviou. */
export function visitorId(): string {
  const fresh = crypto.randomUUID();
  try {
    const saved = localStorage.getItem(STORAGE_KEY);
    if (saved) return saved;
    localStorage.setItem(STORAGE_KEY, fresh);
  } catch {
    // Com o armazenamento bloqueado, a sessão vale até fechar a página.
  }
  return fresh;
}
