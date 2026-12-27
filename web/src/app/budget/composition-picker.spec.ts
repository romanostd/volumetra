import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { I18n } from '../i18n/i18n';
import { BudgetChoice, Composition } from './budget';
import { CompositionPicker } from './composition-picker';

const compositions: Composition[] = [
  { code: '1', description: 'Alvenaria', unit: 'm²', unitCost: 10 },
  { code: '2', description: 'Porta', unit: 'un', unitCost: null },
];

describe('CompositionPicker', () => {
  let fixture: ComponentFixture<CompositionPicker>;
  const host = () => fixture.nativeElement as HTMLElement;
  const find = <T extends Element>(selector: string) => {
    const found = host().querySelector<T>(selector);
    if (!found) throw new Error(`Faltou ${selector}`);
    return found;
  };
  const button = () => find<HTMLButtonElement>('.confirm');

  beforeEach(async () => {
    TestBed.configureTestingModule({ providers: [provideHttpClientTesting()] });
    TestBed.inject(I18n).language.set('pt-BR');
    fixture = TestBed.createComponent(CompositionPicker);
    fixture.componentRef.setInput('reference', 'r');
    fixture.componentRef.setInput('line', {
      id: 'l',
      model: { id: 'm' },
      type: 'IfcWall',
      typeName: null,
      materials: [],
      elementIds: ['a', 'b'],
      totals: [
        { name: 'NetSideArea', value: 1, unit: 'm²', elements: 1 },
        { name: 'GrossSideArea', value: 1, unit: 'm²', elements: 1 },
      ],
    });
    fixture.detectChanges();
    const request = TestBed.inject(HttpTestingController).expectOne((sent) =>
      sent.url.endsWith('/api/cost-references/r/compositions'),
    );
    expect(request.request.params.getAll('unit')).toEqual(['m²', 'un']);
    request.flush(compositions);
    await fixture.whenStable();
  });

  it('adds nothing until the person chooses and confirms', async () => {
    const confirmed: BudgetChoice[] = [];
    fixture.componentInstance.confirmed.subscribe((choice) => confirmed.push(choice));
    expect(button().disabled).toBe(true);

    find<HTMLInputElement>('input[type="radio"]').click();
    await fixture.whenStable();
    const select = find<HTMLSelectElement>('select');
    select.value = 'GrossSideArea';
    select.dispatchEvent(new Event('change'));
    const factor = find<HTMLInputElement>('input[type="number"]');
    factor.value = '2';
    factor.dispatchEvent(new Event('input'));
    await fixture.whenStable();
    expect(confirmed).toEqual([]);
    button().click();

    expect(confirmed).toEqual([
      { model: 'm', line: 'l', composition: '1', measure: 'GrossSideArea', factor: 2 },
    ]);
  });

  it('refuses a multiplier out of range', async () => {
    find<HTMLInputElement>('input[type="radio"]').click();
    await fixture.whenStable();
    for (const value of ['0', '101', '']) {
      const factor = find<HTMLInputElement>('input[type="number"]');
      factor.value = value;
      factor.dispatchEvent(new Event('input'));
      await fixture.whenStable();
      expect(button().disabled).toBe(true);
    }
  });

  it('says when the table has no price', () => {
    expect(host().textContent).toContain('sem preço nesta tabela');
  });
});
