import { HttpClient, HttpResourceRequest } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { visitorId } from '../imports/visitor-id';
import { Budget, BudgetChoice, BudgetItem, CostReference, SinapiBasis } from './budget';

declare const API_URL: string;

const REFERENCES = `${API_URL}/api/cost-references`;

export interface BudgetOwner {
  readonly kind: 'imports' | 'projects';
  readonly id: string;
}

@Injectable({ providedIn: 'root' })
export class BudgetsApi {
  private readonly http = inject(HttpClient);
  private readonly headers = { 'X-Visitor': visitorId() };

  budget(owner: BudgetOwner): HttpResourceRequest {
    return { url: budgetUrl(owner), headers: this.headers };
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

  setItem(owner: BudgetOwner, choice: BudgetChoice): Observable<Budget> {
    return this.http.put<Budget>(`${budgetUrl(owner)}/items`, choice, { headers: this.headers });
  }

  removeItem(owner: BudgetOwner, { model, line, code }: BudgetItem): Observable<Budget> {
    return this.http.delete<Budget>(`${budgetUrl(owner)}/items`, {
      headers: this.headers,
      params: { model, line, composition: code },
    });
  }

  setReference(owner: BudgetOwner, reference: string): Observable<Budget> {
    return this.http.put<Budget>(
      `${budgetUrl(owner)}/reference`,
      { reference },
      { headers: this.headers },
    );
  }
}

function budgetUrl({ kind, id }: BudgetOwner): string {
  return `${API_URL}/api/${kind}/${id}/budget`;
}
