import { ComponentFixture, TestBed } from '@angular/core/testing';
import { I18n } from '../i18n/i18n';
import { Budget } from './budget';
import { MaterialList } from './material-list';

const budget: Budget = {
  reference: {
    id: 'r',
    source: 'Teste',
    state: 'SP',
    month: '2026-11',
    basis: '',
    credit: 'Tabela inventada',
    url: 'https://example.com',
    isFictional: true,
  },
  items: [
    {
      model: 'm',
      line: 'a',
      code: '123',
      description: 'Alvenaria',
      unit: 'm²',
      unitCost: 100,
      measure: 'NetSideArea',
      factor: 1,
      quantity: 3,
      total: 300,
      issue: null,
      elements: 2,
      measuredElements: 2,
      elementCosts: { a: 100, b: 200 },
      elementQuantities: { a: 1, b: 2 },
      suggestedFrom: null,
      inputs: [
        { input: { code: 'I1', description: 'Bloco', unit: 'un', kind: 'Material' }, quantity: 13 },
        { input: { code: 'I2', description: 'Pedreiro', unit: 'h', kind: 'Labor' }, quantity: 1 },
      ],
    },
  ],
  total: 300,
  costedElements: 2,
  elements: 2,
};

describe('MaterialList', () => {
  let fixture: ComponentFixture<MaterialList>;
  const host = () => fixture.nativeElement as HTMLElement;
  const read = (selector: string) =>
    host().querySelector(selector)?.textContent.replace(/\s+/g, ' ').trim();
  const scopes = () => [...host().querySelectorAll<HTMLInputElement>('input')];

  beforeEach(async () => {
    TestBed.inject(I18n).language.set('pt-BR');
    fixture = TestBed.createComponent(MaterialList);
    fixture.componentRef.setInput('budget', budget);
    fixture.componentRef.setInput('selection', []);
    await fixture.whenStable();
  });

  it('lists what the whole building needs, and keeps labor apart', () => {
    expect(read('[data-testid="estimate-total"]')).toBe('R$ 300,00');
    expect([read('tbody th'), read('tbody td')]).toEqual(['Bloco I1', '39 un']);
    expect(read('summary')).toBe('Mão de obra, equipamentos e outros: 1');
    expect(read('.fictional')).toBe('Tabela inventada');
    expect(scopes().map((scope) => scope.disabled)).toEqual([false, true]);
  });

  it('follows the selection only when asked to, and returns to the whole when it is cleared', async () => {
    fixture.componentRef.setInput('selection', [{ modelId: 'm', globalId: 'a' }]);
    await fixture.whenStable();
    expect(read('tbody td')).toBe('39 un');

    scopes()[1].click();
    await fixture.whenStable();
    expect([read('[data-testid="estimate-total"]'), read('tbody td')]).toEqual([
      'R$ 100,00',
      '13 un',
    ]);

    fixture.componentRef.setInput('selection', []);
    await fixture.whenStable();
    expect([read('tbody td'), scopes()[0].checked]).toEqual(['39 un', true]);
  });
});
