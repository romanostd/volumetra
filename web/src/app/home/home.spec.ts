import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { I18n } from '../i18n/i18n';
import { visitorId } from '../imports/visitor-id';
import { Home } from './home';

describe('Home', () => {
  function open() {
    TestBed.configureTestingModule({
      providers: [provideRouter([]), provideHttpClient(), provideHttpClientTesting()],
    });
    TestBed.inject(I18n).language.set('pt-BR');
    const fixture = TestBed.createComponent(Home);
    fixture.detectChanges();
    return { fixture, http: TestBed.inject(HttpTestingController) };
  }

  beforeEach(() => localStorage.clear());

  it('does not wake the API for someone who never created a project', async () => {
    const { fixture, http } = open();
    await fixture.whenStable();

    http.expectNone('/api/projects');
    expect(fixture.nativeElement.textContent).not.toContain('Seus projetos');
    expect(fixture.nativeElement.textContent).toContain('Casa térrea');
  });

  it('lists the projects of whoever came back', async () => {
    visitorId();
    const { fixture, http } = open();
    await vi.waitFor(() =>
      http.expectOne('/api/projects').flush([{ id: 'p', name: 'Casa da praia', models: [] }]),
    );
    await fixture.whenStable();

    const link = fixture.nativeElement.querySelector('a[href="/projects/p"]');
    expect(link.textContent).toContain('Casa da praia');
    expect(link.textContent).toContain('Nenhum modelo ainda');
  });
});
