import { HttpClient, HttpResourceRequest } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { visitorId } from '../imports/visitor-id';
import { Budget, BudgetChoice, CostReference, SinapiBasis } from './budget';

declare const API_URL: string;

const REFERENCES = `${API_URL}/api/cost-references`;

@Injectable({ providedIn: 'root' })
export class BudgetsApi {
  private readonly http = inject(HttpClient);
  private readonly headers = { 'X-Visitor': visitorId() };

  budget(importId: string): HttpResourceRequest {
    return { url: budgetUrl(importId), headers: this.headers };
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

  setItem(importId: string, choice: BudgetChoice): Observable<Budget> {
    return this.http.put<Budget>(`${budgetUrl(importId)}/items`, choice, { headers: this.headers });
  }

  removeItem(importId: string, line: string, composition: string): Observable<Budget> {
    return this.http.delete<Budget>(`${budgetUrl(importId)}/items`, {
      headers: this.headers,
      params: { line, composition },
    });
  }

  setReference(importId: string, reference: string): Observable<Budget> {
    return this.http.put<Budget>(
      `${budgetUrl(importId)}/reference`,
      { reference },
      { headers: this.headers },
    );
  }
}

function budgetUrl(importId: string): string {
  return `${API_URL}/api/imports/${importId}/budget`;
}
