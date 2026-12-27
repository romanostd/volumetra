import { Injectable, computed, signal } from '@angular/core';
import { ElementRef, elementKey } from './element-ref';

@Injectable()
export class ElementSelection {
  private readonly byKey = signal<ReadonlyMap<string, ElementRef>>(new Map());

  readonly items = computed<readonly ElementRef[]>(() => [...this.byKey().values()]);
  readonly last = computed<ElementRef | null>(() => this.items().at(-1) ?? null);

  has(element: ElementRef): boolean {
    return this.byKey().has(elementKey(element));
  }

  replace(elements: readonly ElementRef[]): void {
    this.byKey.set(new Map(elements.map((element) => [elementKey(element), element])));
  }

  toggle(element: ElementRef): void {
    this.byKey.update((current) => {
      const next = new Map(current);
      if (!next.delete(elementKey(element))) next.set(elementKey(element), element);
      return next;
    });
  }

  clear(): void {
    this.byKey.set(new Map());
  }
}
