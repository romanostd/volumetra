import { expect, test } from '@playwright/test';
import {
  clickableGlobalIds,
  highlightedCount,
  modelReady,
  openExample,
  pointsByGlobalId,
  showTakeoff,
} from './viewer';

const HOUSE_SIGN_SHOWN_ONLY_WHEN_CHOSEN = '1kRPPrPK119PBys6QizW2g';

test.use({ locale: 'pt-BR' });

test('one click on the home page opens a model', async ({ page }) => {
  await page.goto('/');
  await page.getByRole('link', { name: 'Explorar exemplo' }).click();

  await modelReady(page);
  await expect(page.getByRole('heading', { level: 1 })).toHaveText('Casa térrea');
});

for (const { id, assembliesWithoutGeometry } of [
  { id: 'house', assembliesWithoutGeometry: ['IfcRoof'] },
  { id: 'building', assembliesWithoutGeometry: ['IfcRamp', 'IfcRoof', 'IfcStair'] },
  { id: 'missing-data', assembliesWithoutGeometry: ['IfcChimney', 'IfcRoof'] },
  { id: 'federated', assembliesWithoutGeometry: ['IfcRoof'] },
] as const) {
  test(`every element of "${id}" is in the 3D model`, async ({ page }) => {
    const elements = await openExample(page, id);
    const roof = page.getByLabel('Esconder o telhado');
    if (await roof.isVisible()) await roof.setChecked(false);

    await expect
      .poll(async () => {
        const inModel = new Set(await clickableGlobalIds(page));
        const missing = elements.filter(
          (element) =>
            !inModel.has(element.globalId) &&
            element.globalId !== HOUSE_SIGN_SHOWN_ONLY_WHEN_CHOSEN,
        );
        return [...new Set(missing.map((element) => element.type))].sort();
      })
      .toEqual(assembliesWithoutGeometry);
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
  const line = '[data-line="model/ba33aded90ed7721"]';
  const points = await pointsByGlobalId(page);
  if (!points[wall]) throw new Error('A vista inicial precisa mostrar a parede.');

  await page.mouse.click(...points[wall]);
  await expect(page.getByTestId('costs')).toContainText('R$');
  await expect(page.locator('tbody.current')).toHaveCount(1);
  await expect(page.locator('tbody.current')).toContainText('house left');

  await page.getByRole('button', { name: 'Ver a linha no orçamento' }).click();
  await expect(page.locator(line)).toBeFocused();
  await page.keyboard.press('Enter');
  await expect(page.locator(line)).toHaveAttribute('aria-pressed', 'true');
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

test('several models open together, and what repeats counts once', async ({ page }) => {
  await openExample(page, 'federated');
  await expect(page.getByText('18 de 33 elementos com quantidade confiável')).toBeVisible();
  const repetitions = page.getByTestId('repetitions');
  await expect(repetitions).toContainText('4 elementos estão em mais de um arquivo');

  await repetitions.locator('summary').click();
  await expect(repetitions.getByRole('listitem').filter({ hasText: 'chimney' })).toContainText(
    'conta em Arquitetura; repetido em Estrutura e Climatização',
  );
  await repetitions.getByRole('button', { name: 'house - chimney' }).click();

  await expect(page.getByText('3 elementos escolhidos.')).toBeVisible();
  await expect.poll(() => highlightedCount(page)).toBeGreaterThan(0);
});

test('one budget covers several models, and a selection may cross them', async ({ page }) => {
  await openExample(page, 'federated');
  await expect(page.getByTestId('budget-total')).toHaveText(/R\$\s37\.602,24/);
  await expect(page.getByTestId('budget-coverage')).toHaveText('11 de 32 elementos com custo');

  const innerWall = page.getByRole('button', { name: /house - inner wall/ });
  await expect(innerWall).toContainText('Estrutura');
  await innerWall.click();
  await expect(page.getByTestId('model')).toBeHidden();
  await expect.poll(() => highlightedCount(page)).toBe(1);

  await page.getByRole('radio', { name: 'Materiais' }).check();
  await page.getByRole('radio', { name: 'Só a seleção (1)' }).check();
  await expect(page.getByTestId('estimate-total')).toHaveText(/R\$\s2\.856,04/);
});

test('a hidden model leaves the 3D and stays in the totals', async ({ page }) => {
  await openExample(page, 'federated');
  const before = (await clickableGlobalIds(page)).length;

  await page.getByRole('checkbox', { name: 'Paisagismo' }).uncheck();

  await expect(page.getByTestId('hidden-models')).toHaveText(
    'Fora do 3D, mas ainda nos quantitativos e no total: Paisagismo.',
  );
  await expect.poll(async () => (await clickableGlobalIds(page)).length).toBeLessThan(before);
  await expect(page.getByText('18 de 33 elementos com quantidade confiável')).toBeVisible();

  await page.getByRole('button', { name: 'Mostrar só Estrutura' }).click();
  await expect(page.getByTestId('hidden-models')).toContainText(
    'Arquitetura, Climatização e Paisagismo',
  );
  await page.getByRole('button', { name: 'Mostrar todos' }).click();
  await expect(page.getByTestId('hidden-models')).toBeHidden();
});

test('Ctrl adds elements to the selection', async ({ page }) => {
  await openExample(page, 'federated');
  await page.getByRole('radio', { name: 'Quantitativos' }).check();
  await page.locator('summary', { hasText: 'Parede' }).click();
  await page.locator('.line').first().click();
  await page.locator('.element').first().click();
  await expect(page.getByTestId('model')).toHaveText('Arquitetura');
  await page.locator('.line').last().click();
  await page.locator('.element').first().click();

  await page
    .locator('.element')
    .last()
    .click({ modifiers: ['Control'] });

  await expect(page.getByText('2 elementos escolhidos.')).toBeVisible();
});
