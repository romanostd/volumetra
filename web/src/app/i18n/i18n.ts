import { DOCUMENT, Injectable, computed, effect, inject, signal } from '@angular/core';
import { Language, MESSAGES } from './messages';

const STORAGE_KEY = 'volumetra.language';

/** Troca o idioma sem recarregar, para não perder o modelo aberto. */
@Injectable({ providedIn: 'root' })
export class I18n {
  readonly languages = Object.keys(MESSAGES) as Language[];
  readonly language = signal<Language>(initialLanguage());
  readonly messages = computed(() => MESSAGES[this.language()]);

  private readonly document = inject(DOCUMENT);
  private readonly numberFormat = computed(
    () => new Intl.NumberFormat(this.language(), { maximumFractionDigits: 3 }),
  );

  constructor() {
    effect(() => {
      this.document.documentElement.lang = this.language();
      remember(this.language());
    });
  }

  number(value: number): string {
    return this.numberFormat().format(value);
  }

  /** Sem tradução, mostra o nome do próprio IFC. */
  typeName(type: string): string {
    return this.messages().types[type] ?? type;
  }

  quantityName(name: string): string {
    return this.messages().quantities[name] ?? name;
  }
}

function initialLanguage(): Language {
  const saved = recall();
  if (saved && saved in MESSAGES) return saved as Language;
  return navigator.language.toLowerCase().startsWith('pt') ? 'pt-BR' : 'en';
}

// O navegador pode bloquear o armazenamento; a escolha só deixa de ser lembrada.
function recall(): string | null {
  try {
    return localStorage.getItem(STORAGE_KEY);
  } catch {
    return null;
  }
}

function remember(language: Language): void {
  try {
    localStorage.setItem(STORAGE_KEY, language);
  } catch {
    return;
  }
}
