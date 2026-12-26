import { expect, Page } from '@playwright/test';
import type { IfcViewer } from '../src/app/model-viewer/ifc-viewer';

type AngularDebug = { getComponent(element: Element): { viewer: IfcViewer } };

export async function openModel(page: Page): Promise<void> {
  await page.goto('/');
  await expect(page.locator('app-model-viewer')).toHaveAttribute('data-state', 'ready', {
    timeout: 30_000,
  });
}

/** Lê o viewer pela API de depuração do Angular, que só existe no build de desenvolvimento. */
export function clickableGlobalIds(page: Page): Promise<string[]> {
  return page.evaluate(() => {
    const { ng } = window as unknown as { ng: AngularDebug };
    return ng.getComponent(document.querySelector('app-model-viewer')!).viewer.clickableGlobalIds();
  });
}

/** Varre o canvas e devolve um ponto da tela onde cada elemento está visível. */
export async function pointsByGlobalId(page: Page): Promise<Record<string, [number, number]>> {
  return page.evaluate(async () => {
    const { ng } = window as unknown as { ng: AngularDebug };
    const element = document.querySelector('app-model-viewer')!;
    const { viewer } = ng.getComponent(element);
    const { left, top, width, height } = element.getBoundingClientRect();
    const points: Record<string, [number, number]> = {};
    const steps = 24;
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
  });
}
