import { TestBed } from '@angular/core/testing';
import { I18n } from '../i18n/i18n';
import { ModelTakeoff, TakeoffElement } from './takeoff';
import { TakeoffTable } from './takeoff-table';

const element = (globalId: string, type: string, used: boolean): TakeoffElement => ({
  globalId,
  type,
  name: `nome ${globalId}`,
  typeName: null,
  materials: [],
  quantities: [{ set: 'Base', name: 'NetVolume', value: 1, unit: 'm³', used, issue: null }],
  measuredInParts: false,
});

const takeoff: ModelTakeoff = {
  elements: [
    element('a', 'IfcWindow', true),
    element('b', 'IfcWall', true),
    element('c', 'IfcWallStandardCase', false),
  ],
  lines: [
    {
      type: 'IfcWindow',
      typeName: null,
      materials: [],
      elementIds: ['a'],
      totals: [{ name: 'NetVolume', value: 1, unit: 'm³', elements: 1 }],
    },
    {
      type: 'IfcWall',
      typeName: 'Parede 15 cm',
      materials: [{ name: 'Tijolo', thickness: 0.15 }],
      elementIds: ['b', 'c'],
      totals: [{ name: 'NetVolume', value: 1234.5, unit: 'm³', elements: 1 }],
    },
  ],
};

describe('TakeoffTable', () => {
  it('shows totals by type and material, what is missing, and emits the chosen element', async () => {
    TestBed.inject(I18n).language.set('pt-BR');
    const fixture = TestBed.createComponent(TakeoffTable);
    fixture.componentRef.setInput('takeoff', takeoff);
    fixture.componentRef.setInput('selectedId', 'c');
    const chosen: string[] = [];
    fixture.componentInstance.selected.subscribe((id) => chosen.push(id));
    await fixture.whenStable();
    const host = fixture.nativeElement as HTMLElement;
    const read = (node: Element | null) => node?.textContent.replace(/\s+/g, ' ').trim();
    const groups = [...host.querySelectorAll<HTMLDetailsElement>('.group')];

    expect(groups.map((group) => read(group.querySelector('summary')))).toEqual([
      'Janela1',
      'Parede1 sem quantidade confiável2',
    ]);
    expect(host.querySelector('table')).toBeNull();

    groups[1].open = true;
    groups[1].dispatchEvent(new Event('toggle'));
    await fixture.whenStable();
    const row = read(groups[1].querySelector('tbody tr'));

    expect(row).toContain('Parede 15 cm');
    expect(row).toContain('Tijolo, 150 mm');
    expect(row).toContain('2 un');
    expect(row).toContain('1.234,5 m³');
    expect(row).toContain('só 1 de 2');
    expect(host.querySelector('.element')).toBeNull();

    groups[1].querySelector<HTMLButtonElement>('.line')?.click();
    await fixture.whenStable();
    const buttons = [...groups[1].querySelectorAll<HTMLButtonElement>('.element')];
    buttons[0].click();

    expect(buttons.map((button) => button.getAttribute('aria-pressed'))).toEqual(['false', 'true']);
    expect(chosen).toEqual(['b']);
  });
});
