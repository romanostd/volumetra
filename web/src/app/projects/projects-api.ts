import { HttpClient, HttpResourceRequest } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import type { components } from '../api/contract';
import { retryWhileAway } from '../imports/retry-while-away';
import { visitorId } from '../imports/visitor-id';

export type ProjectView = components['schemas']['ProjectView'];
export type ProjectDefinition = components['schemas']['ProjectDefinition'];

declare const API_URL: string;

export const MAX_NAME_LENGTH = 100;
export const MAX_MODELS = 10;

const PROJECTS = `${API_URL}/api/projects`;

@Injectable({ providedIn: 'root' })
export class ProjectsApi {
  private readonly http = inject(HttpClient);

  private get headers(): { 'X-Visitor': string } {
    return { 'X-Visitor': visitorId() };
  }

  list(): Observable<ProjectView[]> {
    return this.http
      .get<ProjectView[]>(PROJECTS, { headers: this.headers })
      .pipe(retryWhileAway(5));
  }

  find(id: string): Observable<ProjectView> {
    return this.http
      .get<ProjectView>(`${PROJECTS}/${id}`, { headers: this.headers })
      .pipe(retryWhileAway(5));
  }

  save(id: string, definition: ProjectDefinition): Observable<ProjectView> {
    return this.http
      .put<ProjectView>(`${PROJECTS}/${id}`, definition, { headers: this.headers })
      .pipe(retryWhileAway(5));
  }

  delete(id: string): Observable<null> {
    return this.http
      .delete<null>(`${PROJECTS}/${id}`, { headers: this.headers })
      .pipe(retryWhileAway(5));
  }

  takeoff(id: string): HttpResourceRequest {
    return { url: `${PROJECTS}/${id}/takeoff`, headers: this.headers };
  }
}
