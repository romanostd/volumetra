import { expect, Page } from '@playwright/test';
import type { ExampleId } from '../src/app/examples/examples';
import type { IfcViewer } from '../src/app/model-viewer/ifc-viewer';
import type { ModelTakeoff, TakeoffElement } from '../src/app/takeoff/takeoff';

type AngularDebug = { getComponent(element: Element): { viewer: IfcViewer } };

export async function openExample(page: Page, id: ExampleId): Promise<TakeoffElement[]> {
  const takeoff = page.waitForResponse(`**/examples/${id}/takeoff.json`);
  await page.goto(`/explore/${id}`);
  await modelReady(page);
  return ((await (await takeoff).json()) as ModelTakeoff).elements;
}

export async function modelReady(page: Page): Promise<void> {
  await expect(page.locator('app-model-viewer')).toHaveAttribute('data-state', 'ready', {
    timeout: 60_000,
  });
}

/** Lê o viewer pela API de depuração do Angular, que só existe no build de desenvolvimento. */
export function clickableGlobalIds(page: Page): Promise<string[]> {
  return page.evaluate(() => {
    const { ng } = window as unknown as { ng: AngularDebug };
    return ng.getComponent(document.querySelector('app-model-viewer')!).viewer.clickableGlobalIds();
  });
}

export function highlightedCount(page: Page): Promise<number> {
  return page.evaluate(async () => {
    const { ng } = window as unknown as { ng: AngularDebug };
    const { viewer } = ng.getComponent(document.querySelector('app-model-viewer')!);
    return (await viewer['opened']!.model.getHighlightItemIds()).length;
  });
}

/** Varre o canvas e devolve um ponto da tela onde cada elemento está visível. */
export async function pointsByGlobalId(
  page: Page,
  gridSize = 24,
): Promise<Record<string, [number, number]>> {
  return page.evaluate(async (steps) => {
    const { ng } = window as unknown as { ng: AngularDebug };
    const element = document.querySelector('app-model-viewer')!;
    const { viewer } = ng.getComponent(element);
    const { left, top, width, height } = element.getBoundingClientRect();
    const points: Record<string, [number, number]> = {};
    for (let row = 1; row < steps; row++) {
      for (let column = 1; column < steps; column++) {
        // O evento de clique traz coordenadas inteiras; na borda, a fração muda o elemento.
        const x = Math.round(left + (width * column) / steps);
        const y = Math.round(top + (height * row) / steps);
        const id = await viewer.pick(x, y);
        if (id) points[id] ??= [x, y];
      }
    }
    return points;
  }, gridSize);
}

export async function showTakeoff(page: Page): Promise<void> {
  await page.getByRole('radio', { name: 'Quantitativos' }).check();
}
