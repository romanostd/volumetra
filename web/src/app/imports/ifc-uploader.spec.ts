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

  function uploaderAnswering(answer: Observable<UploadEvent>): IfcUploader {
    TestBed.configureTestingModule({
      providers: [
        IfcUploader,
        { provide: ImportsApi, useValue: { upload: () => answer } },
        { provide: LocalModels, useValue: { save } },
      ],
    });
    return TestBed.inject(IfcUploader);
  }

  beforeEach(() => save.mockClear());

  it('keeps the file in the browser once the API accepts it', async () => {
    const accepted = { id: 'a', expiresAt: '2026-12-28T00:00:00Z' } as ImportView;
    const uploader = uploaderAnswering(of({ sent: 1 }, { accepted }));

    expect(await uploader.upload(IFC)).toBe('a');
    expect(save).toHaveBeenCalledWith('a', IFC, accepted.expiresAt);
    expect(uploader.step()).toBeNull();
  });

  it('refuses a large file without sending it', async () => {
    const uploader = uploaderAnswering(throwError(() => new Error('must not be sent')));

    expect(await uploader.upload(IFC, 10)).toBeNull();
    expect(uploader.problem()).toEqual({ code: 'too-large' });
  });

  it('says which line the API refused', async () => {
    const error = new HttpErrorResponse({ status: 422, error: { code: 'malformed', line: 7 } });
    const uploader = uploaderAnswering(throwError(() => error));

    expect(await uploader.upload(IFC)).toBeNull();
    expect(uploader.problem()).toEqual({ code: 'malformed', line: 7 });
    expect(uploader.step()).toBeNull();
  });
});
