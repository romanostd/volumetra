import { HttpClient, HttpResourceRequest } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { visitorId } from '../imports/visitor-id';
import {
  Budget,
  BudgetChoice,
  BudgetItem,
  CostReference,
  PublishedMonth,
  SinapiBasis,
} from './budget';

declare const API_URL: string;

const REFERENCES = `${API_URL}/api/cost-references`;

@Injectable({ providedIn: 'root' })
export class BudgetsApi {
  private readonly http = inject(HttpClient);
  private readonly headers = { 'X-Visitor': visitorId() };

  budget(project: string): HttpResourceRequest {
    return { url: budgetUrl(project), headers: this.headers };
  }

  references(): HttpResourceRequest {
    return { url: REFERENCES, headers: this.headers };
  }

  compositions(reference: string, search: string, unit: readonly string[]): HttpResourceRequest {
    return {
      url: `${REFERENCES}/${reference}/compositions`,
      params: { search, unit },
      headers: this.headers,
    };
  }

  uploadSinapi(file: File, state: string, basis: SinapiBasis): Observable<CostReference> {
    const form = new FormData();
    form.append('file', file, file.name);
    form.append('state', state);
    form.append('basis', basis);
    return this.http.post<CostReference>(REFERENCES, form, { headers: this.headers });
  }

  publishSinapi(file: File): Observable<PublishedMonth> {
    const form = new FormData();
    form.append('file', file, file.name);
    return this.http.post<PublishedMonth>(`${REFERENCES}/months`, form, { headers: this.headers });
  }

  setItem(project: string, choice: BudgetChoice): Observable<Budget> {
    return this.http.put<Budget>(`${budgetUrl(project)}/items`, choice, { headers: this.headers });
  }

  removeItem(project: string, { model, line, code }: BudgetItem): Observable<Budget> {
    return this.http.delete<Budget>(`${budgetUrl(project)}/items`, {
      headers: this.headers,
      params: { model, line, composition: code },
    });
  }

  confirmSuggestions(project: string): Observable<Budget> {
    return this.http.post<Budget>(`${budgetUrl(project)}/suggestions/confirmation`, null, {
      headers: this.headers,
    });
  }

  setReference(project: string, reference: string): Observable<Budget> {
    return this.http.put<Budget>(
      `${budgetUrl(project)}/reference`,
      { reference },
      { headers: this.headers },
    );
  }
}

function budgetUrl(project: string): string {
  return `${API_URL}/api/projects/${project}/budget`;
}
