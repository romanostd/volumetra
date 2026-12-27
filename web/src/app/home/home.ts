import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { RouterLink } from '@angular/router';
import { EXAMPLES, exampleFile } from '../examples/examples';
import { I18n } from '../i18n/i18n';

@Component({
  selector: 'app-home',
  imports: [RouterLink],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './home.html',
  styleUrl: './home.css',
})
export class Home {
  protected readonly i18n = inject(I18n);
  protected readonly examples = EXAMPLES;
  protected readonly file = exampleFile;
}
