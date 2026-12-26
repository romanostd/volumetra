import { ComponentFixture, TestBed } from '@angular/core/testing';
import { BuildingElement } from '../examples/building-element';
import { I18n } from '../i18n/i18n';
import { ElementPanel } from './element-panel';

const wall: BuildingElement = {
  globalId: '1AQAupaRP1txwK1AGiN61V',
  type: 'IfcWall',
  name: 'Parede da frente',
  quantities: [
    { set: 'Base', name: 'NetSideArea', value: 6.346324, unit: 'm²', conflicting: false },
    { set: 'Base', name: 'Length', value: 1800, unit: null, conflicting: false },
  ],
};

describe('ElementPanel', () => {
  let fixture: ComponentFixture<ElementPanel>;

  async function show(globalId: string | null, element?: BuildingElement): Promise<string> {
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

  it('shows identity and quantities with their units', async () => {
    const text = await show(wall.globalId, wall);

    expect(text).toContain('Parede IfcWall');
    expect(text).toContain('Parede da frente');
    expect(text).toContain(wall.globalId);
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

  it('shows conflicting values together, without choosing one', async () => {
    const volume = { set: 'Base', name: 'NetVolume', unit: 'm³', conflicting: true };

    const text = await show(wall.globalId, {
      ...wall,
      quantities: [
        { ...volume, value: 1269264935 },
        { ...volume, value: 1.25 },
      ],
    });

    expect(text).toContain('1.269.264.935 m³');
    expect(text).toContain('1,25 m³');
    expect(text).toContain('o arquivo traz valores diferentes');
    expect(fixture.nativeElement.querySelectorAll('tbody tr')).toHaveLength(1);
  });

  it('explains when the clicked item is not a building element, such as the site', async () => {
    expect(await show(wall.globalId)).toContain('não é um elemento da construção');
  });
});
