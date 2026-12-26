import { expect, test } from '@playwright/test';
import type { BuildingElement } from '../src/app/element-panel/building-element';
import { clickableGlobalIds, openModel, pointsByGlobalId } from './viewer';

test('front and back read the same GlobalIds from the same file', async ({ page, request }) => {
  const elements: BuildingElement[] = await (await request.get('/api/elements')).json();
  await openModel(page);

  const front = (await clickableGlobalIds(page)).sort();
  const back = elements.map((element) => element.globalId);
  const onlyInBack = elements.filter((element) => !front.includes(element.globalId));

  expect(front.length).toBeGreaterThan(0);
  expect(front.filter((id) => !back.includes(id))).toEqual([]);
  // Telhado e chaminé são conjuntos: a geometria está nas partes, que têm GlobalId próprio.
  expect(onlyInBack.map((element) => element.type).sort()).toEqual(['IfcChimney', 'IfcRoof']);
});

test('clicking a wall shows its data, and an element without quantity says so', async ({
  page,
  request,
}) => {
  const elements: BuildingElement[] = await (await request.get('/api/elements')).json();
  await openModel(page);
  const points = await pointsByGlobalId(page);
  const visible = elements.filter((element) => points[element.globalId]);
  const wall = visible.find((element) => element.type === 'IfcWall');
  const bare = visible.find((element) => element.quantities.length === 0);
  if (!wall || !bare) throw new Error('A vista inicial precisa mostrar os dois casos.');

  await page.mouse.click(...points[wall.globalId]);
  await expect(page.getByTestId('global-id')).toHaveText(wall.globalId);
  await expect(page.getByTestId('type')).toHaveText('IfcWall');
  await expect(page.getByTestId('name')).toHaveText(wall.name!);
  await expect(page.getByTestId('quantities')).toContainText(/NetSideArea\s*[\d.,]+ m²/);

  await page.mouse.click(...points[bare.globalId]);
  await expect(page.getByTestId('global-id')).toHaveText(bare.globalId);
  await expect(page.getByTestId('no-quantity')).toHaveText('sem quantidade');
});
