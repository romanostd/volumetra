import { DecimalPipe } from '@angular/common';
import { httpResource } from '@angular/common/http';
import { ChangeDetectionStrategy, Component, input } from '@angular/core';
import { apiUrl } from '../api-url';
import { BuildingElement } from './building-element';

@Component({
  selector: 'app-element-panel',
  imports: [DecimalPipe],
  changeDetection: ChangeDetectionStrategy.OnPush,
  styleUrl: './element-panel.css',
  template: `
    <h2>Elemento</h2>
    <div aria-live="polite">
      @if (!globalId()) {
        <p>Clique num elemento do modelo para ver os dados.</p>
      } @else if (element.isLoading()) {
        <p>Carregando…</p>
      } @else if (element.statusCode() === 404) {
        <p>Este item não é um elemento da construção.</p>
      } @else if (element.error()) {
        <p role="alert">Não foi possível ler este elemento.</p>
        <button type="button" (click)="element.reload()">Tentar de novo</button>
      } @else if (element.value(); as found) {
        <dl>
          <dt>GlobalId</dt>
          <dd data-testid="global-id">{{ found.globalId }}</dd>
          <dt>Tipo</dt>
          <dd data-testid="type">{{ found.type }}</dd>
          <dt>Nome</dt>
          <dd data-testid="name">{{ found.name ?? 'sem nome' }}</dd>
        </dl>
        <h3>Quantidades</h3>
        @if (found.quantities.length) {
          <table data-testid="quantities">
            <thead>
              <tr>
                <th scope="col">Medida</th>
                <th scope="col">Valor</th>
              </tr>
            </thead>
            <tbody>
              @for (quantity of found.quantities; track $index) {
                <tr>
                  <th scope="row">{{ quantity.name }}</th>
                  <td>
                    {{ quantity.value | number: '1.0-3' }} {{ quantity.unit ?? '(sem unidade)' }}
                  </td>
                </tr>
              }
            </tbody>
          </table>
        } @else {
          <p data-testid="no-quantity">sem quantidade</p>
        }
      }
    </div>
  `,
})
export class ElementPanel {
  readonly globalId = input.required<string | null>();

  protected readonly element = httpResource<BuildingElement>(() => {
    const id = this.globalId();
    return id ? apiUrl(`/api/elements/${encodeURIComponent(id)}`) : undefined;
  });
}
