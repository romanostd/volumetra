import { expect, test } from '@playwright/test';
import {
  clickableGlobalIds,
  highlightedCount,
  modelReady,
  openExample,
  pointsByGlobalId,
  showTakeoff,
} from './viewer';

test.use({ locale: 'pt-BR' });

test('one click on the home page opens a model', async ({ page }) => {
  await page.goto('/');
  await page.getByRole('link', { name: 'Explorar exemplo' }).click();

  await modelReady(page);
  await expect(page.getByRole('heading', { level: 1 })).toHaveText('Casa térrea');
});

// O 3D vem do conversor em JavaScript e as quantidades, do .NET: só o GlobalId liga os dois.
for (const { id, withoutGeometry } of [
  { id: 'house', withoutGeometry: ['IfcRoof'] },
  { id: 'building', withoutGeometry: ['IfcRamp', 'IfcRoof', 'IfcStair'] },
  { id: 'missing-data', withoutGeometry: ['IfcChimney', 'IfcRoof'] },
] as const) {
  test(`every element of "${id}" is in the 3D model`, async ({ page }) => {
    const elements = await openExample(page, id);
    const roof = page.getByLabel('Esconder o telhado');
    if (await roof.isVisible()) await roof.setChecked(false);

    // O letreiro da casa só aparece se for escolhido na lista.
    const sign = '1kRPPrPK119PBys6QizW2g';
    await expect
      .poll(async () => {
        const inModel = new Set(await clickableGlobalIds(page));
        const missing = elements.filter(
          (element) => !inModel.has(element.globalId) && element.globalId !== sign,
        );
        return [...new Set(missing.map((element) => element.type))].sort();
      })
      // Conjuntos: a geometria está nas partes, que têm GlobalId próprio.
      .toEqual(withoutGeometry);
  });
}

test('clicking shows the data, and an element without quantity says so', async ({ page }) => {
  const elements = await openExample(page, 'missing-data');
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
  await expect(page.getByTestId('materials')).toHaveText('stone_sand-lime');

  await page.mouse.click(...points[bare.globalId]);
  await expect(page.getByTestId('global-id')).toHaveText(bare.globalId);
  await expect(page.getByTestId('no-quantity')).toHaveText('sem quantidade');
});

test('a wall that Revit measured twice shows which volume counts and why', async ({ page }) => {
  await openExample(page, 'house');
  await showTakeoff(page);
  await page.locator('summary', { hasText: 'Parede' }).click();
  const line = page.getByRole('row', { name: 'Yttervägg Paroc' });
  await expect(line).toContainText('Betong, 540 mm');
  await expect(line).toContainText('4 un');
  await expect(line).toContainText('65,148 m³');

  await line.getByRole('button').click();
  await page.locator('.element').first().click();

  const volumes = page.getByTestId('quantities').getByRole('row', { name: 'NetVolume' });
  await expect(volumes.nth(0)).toContainText(/25,11 m³\s*entra no total/);
  await expect(volumes.nth(1)).toContainText(/30\.932\.711\.431,217 m³\s*recusado/);
});

test('clicking the terrain does not select the building standing on it', async ({ page }) => {
  const elements = await openExample(page, 'building');
  const known = new Set(elements.map((element) => element.globalId));
  const points = await pointsByGlobalId(page, 4);
  const terrain = Object.keys(points).find((globalId) => !known.has(globalId));
  if (!terrain) throw new Error('A vista inicial precisa mostrar o terreno.');

  await page.mouse.click(...points[terrain]);

  await expect(page.getByText('Este item não é um elemento da construção.')).toBeVisible();
  await expect.poll(() => highlightedCount(page)).toBe(1);
});

test('choosing a roof made of parts highlights the parts', async ({ page }) => {
  await openExample(page, 'missing-data');
  await showTakeoff(page);

  await page.locator('summary', { hasText: 'Telhado' }).click();
  await page.getByRole('button', { name: 'house - roof', expanded: false }).click();
  await page.locator('.element', { hasText: 'house - roof' }).click();

  await expect.poll(() => highlightedCount(page)).toBeGreaterThan(1);
});

test('an element can be chosen with the keyboard alone', async ({ page }) => {
  await openExample(page, 'missing-data');
  await showTakeoff(page);

  await page.locator('summary', { hasText: 'Parede' }).focus();
  await page.keyboard.press('Enter');
  await expect(page.locator('.line').first()).toBeVisible();
  await page.keyboard.press('Tab');
  await page.keyboard.press('Enter');
  await expect(page.locator('.element').first()).toBeVisible();
  await page.keyboard.press('Tab');
  await page.keyboard.press('Enter');

  await expect(page.getByTestId('type')).toHaveText('IfcWall');
});

test('changing the language keeps the model open', async ({ page }) => {
  await openExample(page, 'missing-data');
  await page.locator('app-model-viewer').evaluate((viewer) => (viewer.id = 'same'));

  await page.getByRole('button', { name: 'English' }).click();

  await expect(page.getByRole('heading', { level: 1 })).toHaveText('House with missing data');
  await expect(page.locator('html')).toHaveAttribute('lang', 'en');
  await expect(page.locator('app-model-viewer#same')).toHaveAttribute('data-state', 'ready');
});

test('a missing file shows an error instead of an endless wait', async ({ page }) => {
  await page.route('**/examples/house/*', (route) => route.abort());
  await page.goto('/explore/house');

  await expect(page.getByText('Não foi possível abrir o modelo.')).toBeVisible();
  await expect(page.getByText('Não foi possível carregar os quantitativos.')).toBeVisible();
});

test('budget and 3D select each other', async ({ page }) => {
  await openExample(page, 'missing-data');
  const wall = '0OfZwWc8j9QP5uX8xPTxDH';
  const points = await pointsByGlobalId(page);
  if (!points[wall]) throw new Error('A vista inicial precisa mostrar a parede.');

  await page.mouse.click(...points[wall]);
  await expect(page.getByTestId('costs')).toContainText('R$');
  await expect(page.locator('tbody.current')).toHaveCount(1);
  await expect(page.locator('tbody.current')).toContainText('house left');

  await page.getByRole('button', { name: 'Ver a linha no orçamento' }).click();
  await expect(page.locator(`[data-line="${wall}"]`)).toBeFocused();
  await page.keyboard.press('Enter');
  await expect(page.locator(`[data-line="${wall}"]`)).toHaveAttribute('aria-pressed', 'true');
  await expect.poll(() => highlightedCount(page)).toBe(1);
});

test('a budget line highlights all of its elements', async ({ page }) => {
  await openExample(page, 'house');

  await page.getByRole('button', { name: 'Yttervägg Paroc' }).click();

  await expect(page.getByText('Linha destacada no 3D: 4 un.')).toBeVisible();
  await expect.poll(() => highlightedCount(page)).toBe(4);
});

test('materials cover the whole building or only what is selected', async ({ page }) => {
  await openExample(page, 'house');
  await page.locator('.line').first().click();
  await page.getByRole('radio', { name: 'Materiais' }).check();
  const doors = page.getByRole('row', { name: /Porta de madeira/ });
  const steel = page.getByRole('row', { name: /Aço para armação/ });
  await expect(steel).toBeVisible();

  await page.getByRole('radio', { name: 'Só a seleção (6)' }).check();
  await expect(doors).toContainText('6 un');
  await expect(steel).toBeHidden();
  await expect(page.getByTestId('estimate-total')).toHaveText(/R\$\s6\.720,00/);
});
