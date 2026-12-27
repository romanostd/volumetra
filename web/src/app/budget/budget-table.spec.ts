import { ComponentFixture, TestBed } from '@angular/core/testing';
import { I18n } from '../i18n/i18n';
import { ModelTakeoff, TakeoffLine } from '../takeoff/takeoff';
import { Budget, BudgetItem } from './budget';
import { BudgetTable } from './budget-table';

const line = (typeName: string, ...elementIds: string[]): TakeoffLine => ({
  type: 'IfcWall',
  typeName,
  materials: [],
  elementIds,
  totals: [],
});

const takeoff: ModelTakeoff = {
  elements: [],
  lines: [line('Parede 15 cm', 'a', 'b'), line('Parede 20 cm', 'c')],
};

const item: BudgetItem = {
  line: 'a',
  code: '123',
  description: 'Alvenaria',
  unit: 'm²',
  unitCost: 1000.5,
  measure: 'NetSideArea',
  factor: 2,
  quantity: 3,
  total: 3001.5,
  issue: null,
  elements: 2,
  measuredElements: 1,
  elementCosts: { a: 3001.5 },
  elementQuantities: {},
  inputs: null,
};

const budget = (...items: BudgetItem[]): Budget => ({
  reference: {
    id: 'r',
    source: 'Teste',
    state: 'SP',
    month: '2026-11',
    basis: 'sem desoneração',
    credit: 'Fonte',
    url: 'https://example.com',
    isFictional: false,
  },
  items,
  total: 3001.5,
  costedElements: 1,
  elements: 3,
});

describe('BudgetTable', () => {
  let fixture: ComponentFixture<BudgetTable>;
  const host = () => fixture.nativeElement as HTMLElement;
  const read = (selector: string) =>
    host().querySelector(selector)?.textContent.replace(/\s+/g, ' ').trim();

  beforeEach(() => {
    TestBed.inject(I18n).language.set('pt-BR');
    fixture = TestBed.createComponent(BudgetTable);
    fixture.componentRef.setInput('takeoff', takeoff);
    fixture.componentRef.setInput('budget', budget(item));
    fixture.componentRef.setInput('currentLine', undefined);
    fixture.componentRef.setInput('selectedLine', undefined);
  });

  it('shows how each cost was reached and what it does not cover', async () => {
    await fixture.whenStable();

    expect(read('[data-testid="budget-total"]')).toBe('R$ 3.001,50');
    expect(read('[data-testid="budget-coverage"]')).toBe('1 de 3 elementos com custo');
    expect(read('.reference')).toContain('Teste SP, novembro de 2026, sem desoneração');
    expect(read('.item')).toContain('3 m² × R$ 1.000,50');
    expect(read('.item')).toContain('Área líquida da face × 2');
    expect(read('.item')).toContain('Cobre só 1 de 2');
    expect(read('summary')).toBe('Linhas sem composição: 1');
    expect(host().querySelector('.small')).toBeNull();
  });

  it('gives the reason instead of a zero', async () => {
    fixture.componentRef.setInput(
      'budget',
      budget({ ...item, total: null, unitCost: null, issue: 'NoPrice', elementCosts: {} }),
    );
    await fixture.whenStable();

    expect(read('.item td:last-child')).toBe('sem preço nesta tabela');
  });

  it('links lines to the 3D in both directions', async () => {
    const chosen: string[] = [];
    fixture.componentInstance.lineSelected.subscribe((id) => chosen.push(id));
    fixture.componentRef.setInput('currentLine', 'a');
    await fixture.whenStable();

    expect(read('.current .line')).toContain('Parede 15 cm');
    host().querySelector<HTMLButtonElement>('.line')?.click();
    expect(chosen).toEqual(['a']);

    document.body.append(host());
    fixture.componentInstance.focusLine('c');
    await fixture.whenStable();
    expect(document.activeElement?.textContent).toContain('Parede 20 cm');
  });

  it('keeps the focus on the line whose item was removed', async () => {
    document.body.append(host());
    fixture.componentRef.setInput('editable', true);
    const removed: BudgetItem[] = [];
    fixture.componentInstance.removed.subscribe((value) => removed.push(value));
    await fixture.whenStable();

    host().querySelector<HTMLButtonElement>('[aria-label="Remover Alvenaria"]')?.click();
    fixture.componentRef.setInput('budget', budget());
    await fixture.whenStable();

    expect(removed).toEqual([item]);
    expect(document.activeElement?.textContent).toContain('Parede 15 cm');
  });
});
