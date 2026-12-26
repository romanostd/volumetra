import { TestBed } from '@angular/core/testing';
import { BuildingElement } from '../examples/building-element';
import { I18n } from '../i18n/i18n';
import { ElementList } from './element-list';

const element = (globalId: string, type: string, measured: boolean): BuildingElement => ({
  globalId,
  type,
  name: `nome ${globalId}`,
  quantities: measured
    ? [{ set: 'Base', name: 'Length', value: 1, unit: 'mm', conflicting: false }]
    : [],
});

describe('ElementList', () => {
  it('groups by translated type, counts what is missing and emits the chosen element', async () => {
    TestBed.inject(I18n).language.set('pt-BR');
    const fixture = TestBed.createComponent(ElementList);
    fixture.componentRef.setInput('elements', [
      element('a', 'IfcWindow', true),
      element('b', 'IfcWall', true),
      element('c', 'IfcWallStandardCase', false),
    ]);
    fixture.componentRef.setInput('selectedId', 'c');
    const chosen: string[] = [];
    fixture.componentInstance.selected.subscribe((id) => chosen.push(id));
    await fixture.whenStable();
    const host = fixture.nativeElement as HTMLElement;
    const summaries = [...host.querySelectorAll('summary')].map((summary) =>
      summary.textContent.replace(/\s+/g, ' ').trim(),
    );

    expect(summaries).toEqual(['Janela1', 'Parede1 sem quantidade2']);
    expect(host.querySelector('li')).toBeNull();

    const walls = host.querySelectorAll('details')[1];
    walls.open = true;
    walls.dispatchEvent(new Event('toggle'));
    await fixture.whenStable();
    const buttons = [...walls.querySelectorAll('button')];
    buttons[0].click();

    expect(buttons.map((button) => button.getAttribute('aria-pressed'))).toEqual(['false', 'true']);
    expect(chosen).toEqual(['b']);
  });
});
