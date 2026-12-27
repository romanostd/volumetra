import { HttpErrorResponse } from '@angular/common/http';
import { TestBed } from '@angular/core/testing';
import { Observable, of, throwError } from 'rxjs';
import { IfcUploader } from './ifc-uploader';
import { ImportView, ImportsApi, UploadEvent } from './imports-api';
import { LocalModels } from './local-models';

const CONTENT = 'ISO-10303-21;\nEND-ISO-10303-21;';
const IFC = Object.assign(new File([CONTENT], 'house.ifc'), {
  stream: () => new Response(CONTENT).body,
});

describe('IfcUploader', () => {
  const save = vi.fn(() => Promise.resolve());

  function uploaderAnswering(...answers: Observable<UploadEvent>[]): IfcUploader {
    TestBed.configureTestingModule({
      providers: [
        IfcUploader,
        { provide: ImportsApi, useValue: { upload: () => answers.shift() } },
        { provide: LocalModels, useValue: { save } },
      ],
    });
    return TestBed.inject(IfcUploader);
  }

  beforeEach(() => save.mockClear());

  it('keeps the file in the browser once the API accepts it', async () => {
    const accepted = { id: 'a' } as ImportView;
    const uploader = uploaderAnswering(of({ sent: 1 }, { accepted }));

    expect(await uploader.uploadAll([IFC])).toEqual([accepted]);
    expect(save).toHaveBeenCalledWith('a', IFC);
    expect(uploader.step()).toBeNull();
  });

  it('sends several files in order and counts a repeated one once', async () => {
    const [first, second] = ['a', 'b'].map((id) => ({ id }) as ImportView);
    const uploader = uploaderAnswering(
      ...[first, second, first].map((accepted) => of({ accepted })),
    );

    expect(await uploader.uploadAll([IFC, IFC, IFC])).toEqual([first, second]);
    expect(uploader.position()).toBeNull();
  });

  it('keeps the files sent before the one that was refused', async () => {
    const first = { id: 'a' } as ImportView;
    const refused = new HttpErrorResponse({ status: 429, error: { code: 'visitor-limit' } });
    const uploader = uploaderAnswering(
      of({ accepted: first }),
      throwError(() => refused),
    );

    expect(await uploader.uploadAll([IFC, IFC, IFC])).toEqual([first]);
    expect(uploader.problem()).toEqual({ code: 'visitor-limit', fileName: 'house.ifc' });
  });

  it('refuses a large file without sending it', async () => {
    const uploader = uploaderAnswering(throwError(() => new Error('must not be sent')));

    expect(await uploader.uploadAll([IFC], 10)).toEqual([]);
    expect(uploader.problem()).toEqual({ code: 'too-large', fileName: 'house.ifc' });
  });

  it('says which line the API refused', async () => {
    const error = new HttpErrorResponse({ status: 422, error: { code: 'malformed', line: 7 } });
    const uploader = uploaderAnswering(throwError(() => error));

    expect(await uploader.uploadAll([IFC])).toEqual([]);
    expect(uploader.problem()).toEqual({ code: 'malformed', line: 7, fileName: 'house.ifc' });
    expect(uploader.step()).toBeNull();
  });
});
