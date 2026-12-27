import { DOCUMENT, Injectable, computed, effect, inject, signal } from '@angular/core';
import type { Material } from '../takeoff/takeoff';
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
  private readonly meterFormat = computed(
    () =>
      new Intl.NumberFormat(this.language(), {
        minimumFractionDigits: 2,
        maximumFractionDigits: 2,
      }),
  );
  private readonly dateFormat = computed(
    () => new Intl.DateTimeFormat(this.language(), { dateStyle: 'short', timeStyle: 'short' }),
  );

  private readonly moneyFormat = computed(
    () => new Intl.NumberFormat(this.language(), { style: 'currency', currency: 'BRL' }),
  );
  private readonly monthFormat = computed(
    () => new Intl.DateTimeFormat(this.language(), { month: 'long', year: 'numeric' }),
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

  meters(value: number): string {
    return `${this.meterFormat().format(value)} m`;
  }

  /** Só formata: quem calcula é a API, em decimal. */
  money(value: number): string {
    return this.moneyFormat().format(value);
  }

  /** @param month Ano e mês, como "2026-11". */
  month(month: string): string {
    const [year, number] = month.split('-').map(Number);
    return this.monthFormat().format(new Date(year, number - 1));
  }

  megabytes(bytes: number): string {
    return `${this.number(Math.round((bytes / 1024 / 1024) * 10) / 10)} MB`;
  }

  dateTime(iso: string): string {
    return this.dateFormat().format(new Date(iso));
  }

  /** Sem tradução, mostra o nome do próprio IFC. */
  typeName(type: string): string {
    return this.messages().types[type] ?? type;
  }

  /** Espessura em milímetros, como se lê num projeto. */
  material({ name, thickness }: Material): string {
    return thickness ? `${name}, ${this.number(thickness * 1000)} mm` : name;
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
