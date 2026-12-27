import { expect, Page, test } from '@playwright/test';
import { highlightedCount, openExample, pointsByGlobalId } from './viewer';

test.use({ locale: 'pt-BR' });

function tool(page: Page, name: string) {
  return page.getByRole('group', { name: 'Ferramentas do 3D' }).getByRole('button', { name });
}

test('the ruler measures between two clicks and leaves the selection alone', async ({ page }) => {
  const elements = await openExample(page, 'missing-data');
  const points = await pointsByGlobalId(page);
  const [first, second] = elements
    .filter(({ globalId, type }) => type === 'IfcWall' && points[globalId])
    .map(({ globalId }) => points[globalId]);

  await tool(page, 'Medir').click();
  await page.mouse.click(...first);
  await expect(page.getByText('Escolha o segundo ponto.')).toBeVisible();
  await page.mouse.click(...second);

  const measurements = page.getByRole('region', { name: 'Medir' });
  await expect(measurements.getByRole('listitem')).toHaveText(
    /^\s*\d+,\d{2} m\s*\d+,\d{2} m na horizontal, \d+,\d{2} m de altura\s*$/,
  );
  await expect(page.locator('app-measurement-overlay line')).toHaveCount(1);
  expect(await highlightedCount(page)).toBe(0);

  await page.getByRole('button', { name: 'Apagar as medidas' }).click();
  await expect(page.locator('app-measurement-overlay line')).toHaveCount(0);
});

test('a section lets the click reach what it uncovers', async ({ page }) => {
  await openExample(page, 'missing-data');
  const before = await pointsByGlobalId(page, 12);

  await tool(page, 'Cortar').click();
  const position = page.getByRole('slider', { name: 'Posição' });
  await position.focus();
  await page.keyboard.press('Home');
  await expect.poll(async () => Object.keys(await pointsByGlobalId(page, 12)).length).toBe(0);

  await page.getByLabel('Mostrar o outro lado').check();
  await expect
    .poll(async () => Object.keys(await pointsByGlobalId(page, 12)).sort())
    .toEqual(Object.keys(before).sort());
});

test('similar elements are selected and the rest fades', async ({ page }) => {
  const elements = await openExample(page, 'house');
  const points = await pointsByGlobalId(page, 8);
  const chosen = elements.find(
    ({ globalId, type }) => type.startsWith('IfcWall') && points[globalId],
  );
  if (!chosen) throw new Error('A vista inicial precisa mostrar uma parede.');
  await expect(tool(page, 'Similares')).toBeDisabled();

  await page.mouse.click(...points[chosen.globalId]);
  await tool(page, 'Similares').click();
  await expect.poll(() => highlightedCount(page)).toBe(4);

  await tool(page, 'Esmaecer').click();
  await expect(tool(page, 'Esmaecer')).toHaveAttribute('aria-pressed', 'true');
});

test('the 3D view works with the keyboard alone', async ({ page }) => {
  await openExample(page, 'house');
  await page.getByRole('application', { name: 'Modelo 3D' }).focus();

  await page.keyboard.press('ArrowDown');
  await page.keyboard.press('Enter');
  await expect.poll(() => highlightedCount(page)).toBeGreaterThan(0);

  await tool(page, 'Medir').focus();
  await page.keyboard.press('Enter');
  await page.getByRole('application', { name: 'Modelo 3D' }).focus();
  await page.keyboard.press('Enter');
  await expect(page.getByText('Escolha o segundo ponto.')).toBeVisible();
  for (let step = 0; step < 6; step++) await page.keyboard.press('ArrowRight');
  await page.keyboard.press('Enter');
  await expect(page.locator('app-measurement-overlay line')).toHaveCount(1);

  await page.keyboard.press('Escape');
  await expect(tool(page, 'Medir')).toHaveAttribute('aria-pressed', 'false');
});

test('reset brings back the opening view', async ({ page }) => {
  await openExample(page, 'missing-data');
  const before = await pointsByGlobalId(page, 12);
  await page.getByRole('application', { name: 'Modelo 3D' }).focus();
  for (let turn = 0; turn < 8; turn++) await page.keyboard.press('Shift+ArrowRight');
  await page.keyboard.press('Enter');
  await tool(page, 'Cortar').click();

  await tool(page, 'Resetar').click();

  await expect(tool(page, 'Cortar')).toHaveAttribute('aria-pressed', 'false');
  await expect.poll(() => highlightedCount(page)).toBe(0);
  await expect.poll(() => pointsByGlobalId(page, 12)).toEqual(before);
});

test('the tools work across federated models and in English', async ({ page }) => {
  await openExample(page, 'federated');
  await page.getByRole('button', { name: 'English' }).click();
  const tools = page.getByRole('group', { name: '3D tools' });

  await tools.getByRole('button', { name: 'Section' }).click();
  await expect(page.getByRole('slider', { name: 'Position' })).toHaveAttribute(
    'aria-valuetext',
    /^\d+\.\d{2} m$/,
  );
  await tools.getByRole('button', { name: 'Measure' }).click();
  await expect(page.getByText('Choose the first point.')).toBeVisible();
});
