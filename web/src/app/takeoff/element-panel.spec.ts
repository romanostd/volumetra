import { ComponentFixture, TestBed } from '@angular/core/testing';
import { BudgetItem } from '../budget/budget';
import { I18n } from '../i18n/i18n';
import { ElementPanel } from './element-panel';
import { TakeoffElement } from './takeoff';

const wall: TakeoffElement = {
  globalId: '1AQAupaRP1txwK1AGiN61V',
  type: 'IfcWall',
  name: 'Parede da frente',
  typeName: 'Parede 20 cm',
  materials: [
    { name: 'Reboco', thickness: 0.02 },
    { name: 'Tijolo', thickness: null },
  ],
  measuredInParts: false,
  quantities: [
    { set: 'Base', name: 'NetSideArea', value: 6.346324, unit: 'm²', used: true, issue: null },
    { set: 'Base', name: 'Length', value: 1800, unit: null, used: false, issue: 'NoUnit' },
  ],
};

describe('ElementPanel', () => {
  let fixture: ComponentFixture<ElementPanel>;

  async function show(globalId: string | null, element?: TakeoffElement): Promise<string> {
    fixture.componentRef.setInput('globalId', globalId);
    fixture.componentRef.setInput('element', element);
    await fixture.whenStable();
    return (fixture.nativeElement as HTMLElement).textContent.replace(/\s+/g, ' ');
  }

  beforeEach(() => {
    TestBed.inject(I18n).language.set('pt-BR');
    fixture = TestBed.createComponent(ElementPanel);
  });

  it('asks for a choice while nothing is selected', async () => {
    expect(await show(null)).toContain('Clique num elemento');
  });

  it('shows identity, material and quantities with their units', async () => {
    const text = await show(wall.globalId, wall);

    expect(text).toContain('Parede IfcWall');
    expect(text).toContain('Parede da frente');
    expect(text).toContain(wall.globalId);
    expect(text).toContain('Parede 20 cm');
    expect(text).toMatch(/Reboco, 20 mm\s*Tijolo/);
    expect(text).toContain('Área líquida da face NetSideArea');
    expect(text).toContain('6,346 m²');
    expect(text).toContain('1.800 (sem unidade)');
  });

  it('follows the chosen language, in words and in number format', async () => {
    TestBed.inject(I18n).language.set('en');

    const text = await show(wall.globalId, wall);

    expect(text).toContain('Net side area');
    expect(text).toContain('6.346 m²');
  });

  it('says "sem quantidade" when the file has none', async () => {
    expect(await show(wall.globalId, { ...wall, quantities: [] })).toContain('sem quantidade');
  });

  it('shows the refused value with the reason, after the one that counts', async () => {
    const volume = { set: 'Base', name: 'NetVolume', unit: 'm³' };

    const text = await show(wall.globalId, {
      ...wall,
      quantities: [
        { ...volume, value: 1269264935, used: false, issue: 'ContradictsDimensions' },
        { ...volume, value: 1.25, used: true, issue: null },
      ],
    });

    expect(text).toMatch(
      /1,25 m³\s*entra no total.*1\.269\.264\.935 m³\s*recusado: não bate com as dimensões/,
    );
  });

  it('says so when every value was refused', async () => {
    expect(await show(wall.globalId, { ...wall, quantities: [wall.quantities[1]] })).toContain(
      'nenhuma quantidade confiável',
    );
  });

  it('points to the parts when the quantities are there', async () => {
    const text = await show(wall.globalId, { ...wall, quantities: [], measuredInParts: true });

    expect(text).toContain('estão nas partes');
    expect(text).not.toContain('sem quantidade');
  });

  it('explains when the clicked item is not a building element, such as the site', async () => {
    expect(await show(wall.globalId)).toContain('não é um elemento da construção');
  });

  it('says in which file a repeated element counts', async () => {
    fixture.componentRef.setInput('modelName', 'Estrutura');
    fixture.componentRef.setInput('countedIn', 'Arquitetura');
    const quantities = wall.quantities.map((quantity) => ({ ...quantity, used: false }));

    const text = await show(wall.globalId, { ...wall, quantities });

    expect(text).toMatch(/Arquivo\s*Estrutura/);
    expect(text).toContain('também está em Arquitetura');
    expect(text).not.toContain('nenhuma quantidade confiável');
  });

  it('counts the elements when several are chosen', async () => {
    fixture.componentRef.setInput('selectedCount', 3);

    expect(await show(wall.globalId, wall)).toContain('3 elementos escolhidos');
  });

  it('shows the cost of the element, or why it has none', async () => {
    const item = {
      line: 'line',
      code: '1',
      description: 'Alvenaria',
      elementCosts: { [wall.globalId]: 1234.5 } as Record<string, number>,
    } as BudgetItem;
    fixture.componentRef.setInput('line', 'line');
    fixture.componentRef.setInput('items', [item]);
    expect(await show(wall.globalId, wall)).toMatch(/Alvenaria\s*R\$\s1\.234,50/);

    fixture.componentRef.setInput('items', [{ ...item, elementCosts: {} }]);
    expect(await show(wall.globalId, wall)).toContain('não tem a quantidade usada');

    fixture.componentRef.setInput('items', []);
    expect(await show(wall.globalId, wall)).toContain('sem composição de custo');
  });
});
