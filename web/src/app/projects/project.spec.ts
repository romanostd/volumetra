import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { By } from '@angular/platform-browser';
import { provideRouter } from '@angular/router';
import { EMPTY, of } from 'rxjs';
import { I18n } from '../i18n/i18n';
import { ImportView, ImportsApi } from '../imports/imports-api';
import { LocalModels } from '../imports/local-models';
import { ModelImport } from './model-import';
import { Project } from './project';
import { ProjectView } from './projects-api';

const URL = '/api/projects/p';

const file = (id: string, status: ImportView['status']): ImportView => ({
  id,
  fileName: `${id}.ifc`,
  sizeBytes: 1,
  status,
  progress: 0,
  failure: status === 'Failed' ? 'Unreadable' : null,
  elements: null,
  problems: 0,
  outdated: false,
  expiresAt: '2026-12-28T00:00:00Z',
});

const project = (...models: ImportView[]): ProjectView => ({
  id: 'p',
  name: 'Casa',
  models,
  countRepetitions: false,
  expiresAt: '2026-12-28T00:00:00Z',
});

describe('Project', () => {
  const walls = file('arquitetura', 'Completed');
  const broken = file('estrutura', 'Failed');
  let fixture: ComponentFixture<Project>;
  let http: HttpTestingController;

  beforeEach(() => {
    const views = new Map([walls, broken].map((view) => [view.id, view]));
    TestBed.configureTestingModule({
      providers: [
        provideRouter([]),
        provideHttpClient(),
        provideHttpClientTesting(),
        {
          provide: ImportsApi,
          useValue: { follow: (id: string) => of(views.get(id)), list: () => EMPTY },
        },
        { provide: LocalModels, useValue: { open: () => Promise.resolve(null) } },
      ],
    });
    TestBed.inject(I18n).language.set('pt-BR');
    http = TestBed.inject(HttpTestingController);
    fixture = TestBed.createComponent(Project);
    fixture.componentRef.setInput('id', 'p');
    fixture.detectChanges();
  });

  const host = () => fixture.nativeElement as HTMLElement;

  it('gives no totals while a file was not read, and lets the person leave it out', async () => {
    http.expectOne(URL).flush(project(walls, broken));
    await vi.waitFor(() => {
      fixture.detectChanges();
      expect(host().textContent).toContain('Não foi possível ler as quantidades');
    });
    http.expectNone(`${URL}/takeoff`);
    http.expectNone(`${URL}/budget`);

    const leaveOut = [...host().querySelectorAll('button')].find((button) =>
      button.textContent.includes('Continuar sem estrutura.ifc'),
    );
    leaveOut?.click();
    const saving = http.expectOne({ method: 'PUT', url: URL });
    expect(saving.request.body).toEqual({
      name: 'Casa',
      modelIds: ['arquitetura'],
      countRepetitions: false,
    });
    saving.flush(project(walls));

    await vi.waitFor(() => {
      fixture.detectChanges();
      http.expectOne(`${URL}/takeoff`);
    });
    http.expectOne(`${URL}/budget`);
    expect(host().textContent).not.toContain('estrutura.ifc');
  });

  it('offers the import while empty, and saves the models that arrive', async () => {
    http.expectOne(URL).flush(project());
    const panel = await vi.waitFor(() => {
      fixture.detectChanges();
      const found = fixture.debugElement.query(By.directive(ModelImport));
      expect(found).not.toBeNull();
      return found.componentInstance as ModelImport;
    });
    http.expectNone(`${URL}/takeoff`);

    panel.imported.emit([walls, walls]);

    const saving = http.expectOne({ method: 'PUT', url: URL });
    expect(saving.request.body).toEqual({
      name: 'Casa',
      modelIds: ['arquitetura'],
      countRepetitions: false,
    });
  });

  it('asks before deleting the project', async () => {
    http.expectOne(URL).flush(project(walls));
    const press = async (label: string) => {
      await vi.waitFor(() => {
        fixture.detectChanges();
        const button = [...host().querySelectorAll('button')].find(
          ({ textContent }) => textContent.trim() === label,
        );
        expect(button).toBeDefined();
        button?.click();
      });
    };

    await press('Apagar o projeto');
    http.expectNone({ method: 'DELETE', url: URL });
    await press('Apagar');

    http.expectOne({ method: 'DELETE', url: URL });
  });

  it('says so when the project expired', async () => {
    http.expectOne(URL).flush('', { status: 404, statusText: 'Not Found' });

    await vi.waitFor(() => {
      fixture.detectChanges();
      expect(host().textContent).toContain('Este projeto não está mais disponível.');
    });
  });
});
