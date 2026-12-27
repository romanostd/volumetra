import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { I18n } from '../i18n/i18n';
import { SinapiPublication } from './sinapi-publication';

describe('SinapiPublication', () => {
  let fixture: ComponentFixture<SinapiPublication>;
  let requests: HttpTestingController;
  const host = () => fixture.nativeElement as HTMLElement;

  async function publish() {
    const input = host().querySelector('input');
    Object.defineProperty(input, 'files', { value: [new File(['x'], 'SINAPI.zip')] });
    input?.dispatchEvent(new Event('change'));
    await fixture.whenStable();
    host().querySelector('button')?.click();
    return requests.expectOne((request) => request.url.endsWith('/api/cost-references/months'));
  }

  beforeEach(async () => {
    TestBed.configureTestingModule({ providers: [provideHttpClientTesting()] });
    TestBed.inject(I18n).language.set('pt-BR');
    requests = TestBed.inject(HttpTestingController);
    fixture = TestBed.createComponent(SinapiPublication);
    await fixture.whenStable();
  });

  it('publishes the file and tells what is now available', async () => {
    const request = await publish();
    request.flush({ month: '2026-11', compositions: 10757, tables: 81 });
    await fixture.whenStable();

    expect(host().querySelector('[role="status"]')?.textContent).toContain(
      'SINAPI de novembro de 2026, com 10.757 composições',
    );
  });

  it('explains a browser that may not publish and shows its code, not its identity', async () => {
    const request = await publish();
    const visitor = request.request.headers.get('X-Visitor') ?? '';
    request.flush({ code: 'not-publisher' }, { status: 403, statusText: 'Forbidden' });
    await fixture.whenStable();

    expect(host().querySelector('[role="alert"]')?.textContent).toContain('não está autorizado');
    expect(host().querySelector('code')?.textContent).toMatch(/^[0-9a-f]{64}$/);
    expect(host().textContent).not.toContain(visitor);
  });
});
