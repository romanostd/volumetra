import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { RouterLink } from '@angular/router';
import { EXAMPLES, exampleFile } from '../examples/examples';
import { I18n } from '../i18n/i18n';

@Component({
  selector: 'app-home',
  imports: [RouterLink],
  changeDetection: ChangeDetectionStrategy.OnPush,
  styleUrl: './home.css',
  template: `
    @let text = i18n.messages();
    <main>
      <section class="intro">
        <h1>{{ text.home.title }}</h1>
        <p>{{ text.home.intro }}</p>
        <a class="action" [routerLink]="['/explore', examples[0].id]">{{ text.home.open }}</a>
        <a class="secondary" routerLink="/upload">{{ text.home.upload }}</a>
      </section>
      <section class="examples" [attr.aria-label]="text.home.examples">
        @for (example of examples; track example.id) {
          <a [routerLink]="['/explore', example.id]">
            <img [src]="file(example.id, 'preview.webp')" alt="" width="1200" height="800" />
            <span class="measure" aria-hidden="true">
              <span [style.flex-grow]="example.withQuantity"></span>
              <span
                class="missing"
                [style.flex-grow]="example.elements - example.withQuantity"
              ></span>
            </span>
            <span class="coverage">
              {{ text.coverage(i18n.number(example.withQuantity), i18n.number(example.elements)) }}
            </span>
            <h2>{{ text.examples[example.id].name }}</h2>
            <p>{{ text.examples[example.id].description }}</p>
          </a>
        }
      </section>
    </main>
  `,
})
export class Home {
  protected readonly i18n = inject(I18n);
  protected readonly examples = EXAMPLES;
  protected readonly file = exampleFile;
}
