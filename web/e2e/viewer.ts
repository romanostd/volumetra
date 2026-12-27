import { expect, Page } from '@playwright/test';
import type { ExampleId } from '../src/app/examples/examples';
import type { IfcViewer } from '../src/app/model-viewer/ifc-viewer';
import type { ProjectTakeoff, TakeoffElement } from '../src/app/takeoff/takeoff';

type AngularDebug = { getComponent(element: Element): { viewer: IfcViewer } };

export async function openExample(page: Page, id: ExampleId): Promise<TakeoffElement[]> {
  const takeoff = page.waitForResponse(`**/examples/${id}/takeoff.json`);
  await page.goto(`/explore/${id}`);
  await modelReady(page);
  const { models } = (await (await takeoff).json()) as ProjectTakeoff;
  return models.flatMap((model) => model.takeoff.elements);
}

export async function modelReady(page: Page): Promise<void> {
  await expect(page.locator('app-model-viewer')).toHaveAttribute('data-state', 'ready', {
    timeout: 60_000,
  });
}

export async function clickableGlobalIds(page: Page): Promise<string[]> {
  return page.evaluate(async () => {
    const { ng } = window as unknown as { ng: AngularDebug };
    const { viewer } = ng.getComponent(document.querySelector('app-model-viewer')!);
    return (await viewer.clickableElements()).map(({ globalId }) => globalId);
  });
}

export function highlightedCount(page: Page): Promise<number> {
  return page.evaluate(async () => {
    const { ng } = window as unknown as { ng: AngularDebug };
    const { viewer } = ng.getComponent(document.querySelector('app-model-viewer')!);
    const highlighted = await Promise.all(
      viewer.visibleModels.map(({ model }) => model.getHighlightItemIds()),
    );
    return highlighted.flat().length;
  });
}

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
        const x = Math.round(left + (width * column) / steps);
        const y = Math.round(top + (height * row) / steps);
        if (!document.elementFromPoint(x, y)?.closest('.canvas')) continue;
        const picked = await viewer.pick(x, y);
        if (picked) points[picked.globalId] ??= [x, y];
      }
    }
    return points;
  }, gridSize);
}

export async function openTab(
  page: Page,
  name: 'Orçamento' | 'Materiais' | 'Quantitativos' | 'Modelos',
): Promise<void> {
  await page.getByRole('radio', { name }).check();
}

export async function showTakeoff(page: Page): Promise<void> {
  await openTab(page, 'Quantitativos');
}
