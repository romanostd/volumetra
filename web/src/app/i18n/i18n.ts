import { DOCUMENT, Injectable, computed, effect, inject, signal } from '@angular/core';
import { readPreference, savePreference } from '../browser/preferences';
import type { Material } from '../takeoff/takeoff';
import { Language, MESSAGES } from './messages';

const STORAGE_KEY = 'volumetra.language';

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

  private readonly listFormat = computed(() => new Intl.ListFormat(this.language()));

  constructor() {
    effect(() => {
      this.document.documentElement.lang = this.language();
      savePreference(STORAGE_KEY, this.language());
    });
  }

  number(value: number): string {
    return this.numberFormat().format(value);
  }

  meters(value: number): string {
    return `${this.meterFormat().format(value)} m`;
  }

  list(items: readonly string[]): string {
    return this.listFormat().format(items);
  }

  money(value: number): string {
    return this.moneyFormat().format(value);
  }

  month(yearAndMonth: string): string {
    const [year, number] = yearAndMonth.split('-').map(Number);
    return this.monthFormat().format(new Date(year, number - 1));
  }

  megabytes(bytes: number): string {
    return `${this.number(Math.round((bytes / 1024 / 1024) * 10) / 10)} MB`;
  }

  dateTime(iso: string): string {
    return this.dateFormat().format(new Date(iso));
  }

  typeName(type: string): string {
    return this.messages().types[type] ?? type;
  }

  material({ name, thickness: meters }: Material): string {
    return meters ? `${name}, ${this.number(meters * 1000)} mm` : name;
  }

  quantityName(name: string): string {
    return this.messages().quantities[name] ?? name;
  }
}

function initialLanguage(): Language {
  const saved = readPreference(STORAGE_KEY);
  if (saved && saved in MESSAGES) return saved as Language;
  return navigator.language.toLowerCase().startsWith('pt') ? 'pt-BR' : 'en';
}
