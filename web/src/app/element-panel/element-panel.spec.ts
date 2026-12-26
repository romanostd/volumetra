import { registerLocaleData } from '@angular/common';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import localePt from '@angular/common/locales/pt';
import { LOCALE_ID } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { BuildingElement } from './building-element';
import { ElementPanel } from './element-panel';

registerLocaleData(localePt);

const wall: BuildingElement = {
  globalId: '1AQAupaRP1txwK1AGiN61V',
  type: 'IfcWall',
  name: 'Parede da frente',
  quantities: [
    { set: 'Qto_WallBaseQuantities', name: 'NetSideArea', value: 6.346324, unit: 'm²' },
    { set: 'Qto_WallBaseQuantities', name: 'Length', value: 1800, unit: null },
  ],
};

describe('ElementPanel', () => {
  let fixture: ComponentFixture<ElementPanel>;
  let http: HttpTestingController;

  const text = () => (fixture.nativeElement as HTMLElement).textContent?.replace(/\s+/g, ' ');

  async function select(globalId: string | null): Promise<void> {
    fixture.componentRef.setInput('globalId', globalId);
    TestBed.tick();
  }

  async function respond(element: BuildingElement): Promise<void> {
    http.expectOne(`/api/elements/${encodeURIComponent(element.globalId)}`).flush(element);
    await fixture.whenStable();
  }

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [
        provideHttpClient(),
        provideHttpClientTesting(),
        { provide: LOCALE_ID, useValue: 'pt-BR' },
      ],
    });
    fixture = TestBed.createComponent(ElementPanel);
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  it('asks for a click and sends no request while nothing is selected', async () => {
    await select(null);

    expect(text()).toContain('Clique num elemento');
  });

  it('shows identity and quantities with their units', async () => {
    await select(wall.globalId);
    await respond(wall);

    expect(text()).toContain('1AQAupaRP1txwK1AGiN61V');
    expect(text()).toContain('IfcWall');
    expect(text()).toContain('Parede da frente');
    expect(text()).toContain('6,346 m²');
    expect(text()).toContain('1.800 (sem unidade)');
  });

  it('says "sem quantidade" when the file has none', async () => {
    await select(wall.globalId);
    await respond({ ...wall, quantities: [] });

    expect(text()).toContain('sem quantidade');
  });

  it('escapes the "$" that GlobalIds may contain', async () => {
    const id = '3wdauVJT5Fx9drrREiDqA$';
    await select(id);
    await respond({ ...wall, globalId: id });

    expect(text()).toContain(id);
  });

  it('explains when the clicked item is not a building element, such as the site', async () => {
    await select(wall.globalId);
    http
      .expectOne(`/api/elements/${wall.globalId}`)
      .flush({ status: 404 }, { status: 404, statusText: 'Not Found' });
    await fixture.whenStable();

    expect(text()).toContain('não é um elemento da construção');
  });

  it('offers a retry when the API fails', async () => {
    await select(wall.globalId);
    http
      .expectOne(`/api/elements/${wall.globalId}`)
      .flush(null, { status: 503, statusText: 'Unavailable' });
    await fixture.whenStable();

    expect(text()).toContain('Não foi possível ler este elemento');
    expect(text()).toContain('Tentar de novo');
  });
});
