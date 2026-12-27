import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { RouterLink, RouterOutlet } from '@angular/router';
import { I18n } from './i18n/i18n';
import { MESSAGES } from './i18n/messages';

@Component({
  selector: 'app-root',
  imports: [RouterLink, RouterOutlet],
  changeDetection: ChangeDetectionStrategy.OnPush,
  styleUrl: './app.css',
  template: `
    <header>
      <a class="brand" routerLink="/" [attr.aria-label]="i18n.messages().home.link">
        <img src="icon.svg" alt="" width="28" height="28" />
        Volumetra
      </a>
      <a class="source" href="https://github.com/romanostd/volumetra">
        {{ i18n.messages().home.source }}
      </a>
      @for (language of i18n.languages; track language) {
        <button
          type="button"
          [lang]="language"
          [attr.aria-pressed]="language === i18n.language()"
          (click)="i18n.language.set(language)"
        >
          {{ catalog[language].languageName }}
        </button>
      }
    </header>
    <router-outlet />
  `,
})
export class App {
  protected readonly i18n = inject(I18n);
  protected readonly catalog = MESSAGES;
}
