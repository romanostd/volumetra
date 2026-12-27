import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { I18n } from '../i18n/i18n';
import { SinapiUpload } from './sinapi-upload';

describe('SinapiUpload', () => {
  let fixture: ComponentFixture<SinapiUpload>;
  let requests: HttpTestingController;
  const loaded: string[] = [];
  const host = () => fixture.nativeElement as HTMLElement;

  async function send() {
    const input = host().querySelector('input');
    Object.defineProperty(input, 'files', { value: [new File(['x'], 'SINAPI.zip')] });
    input?.dispatchEvent(new Event('change'));
    await fixture.whenStable();
    host().querySelector('button')?.click();
    return requests.expectOne((request) => request.url.endsWith('/api/cost-references'));
  }

  beforeEach(async () => {
    loaded.length = 0;
    TestBed.configureTestingModule({ providers: [provideHttpClientTesting()] });
    TestBed.inject(I18n).language.set('pt-BR');
    requests = TestBed.inject(HttpTestingController);
    fixture = TestBed.createComponent(SinapiUpload);
    fixture.componentInstance.loaded.subscribe((id) => loaded.push(id));
    await fixture.whenStable();
  });

  it('sends the file with the state and the basis, and tells which reference was read', async () => {
    const request = await send();
    const form = request.request.body as FormData;
    request.flush({ id: 'sinapi-sp-2026-11' });

    expect([form.get('state'), form.get('basis')]).toEqual(['SP', 'WithoutRelief']);
    expect(loaded).toEqual(['sinapi-sp-2026-11']);
  });

  it('explains why a file was refused', async () => {
    const request = await send();
    request.flush({ code: 'not-sinapi' }, { status: 422, statusText: 'Unprocessable' });
    await fixture.whenStable();

    expect(host().querySelector('[role="alert"]')?.textContent).toContain(
      'não é a planilha mensal do SINAPI',
    );
    expect(loaded).toEqual([]);
  });
});
