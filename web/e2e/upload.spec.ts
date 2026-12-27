import { Page, expect as base, test } from '@playwright/test';
import { readFile } from 'node:fs/promises';
import { clickableGlobalIds, modelReady, showTakeoff } from './viewer';

test.use({ locale: 'pt-BR' });

const sample = 'public/sample.ifc';

const COLD_API_TIMEOUT_MS = 20_000;
const expect = base.configure({ timeout: COLD_API_TIMEOUT_MS });

test('an uploaded file opens in 3D with the quantities the API read', async ({ page }) => {
  await page.goto('/');
  await page.getByRole('link', { name: 'Testar com o meu IFC' }).click();
  await expect(page.getByText('Restam 10 envios.')).toBeVisible();
  await page.getByLabel('Escolher arquivos IFC').setInputFiles(sample);

  await expect(page.getByRole('heading', { level: 1 })).toHaveText('sample.ifc');
  await expect(page.getByText('8 de 13 elementos com quantidade confiável')).toBeVisible();
  await modelReady(page);

  await showTakeoff(page);
  await page.locator('summary', { hasText: 'Parede' }).click();
  await page.locator('.line').first().click();
  await page.locator('.element').first().click();
  await expect(page.getByTestId('quantities')).toContainText('mm');
  expect(await clickableGlobalIds(page)).toContain(
    await page.getByTestId('global-id').textContent(),
  );
});

test('reloading keeps the upload, and sending it again does not use another one', async ({
  page,
}) => {
  await page.goto('/upload');
  await page.getByRole('button', { name: 'Enviar o arquivo de exemplo' }).click();
  await modelReady(page);
  const address = page.url();

  await page.reload();
  await modelReady(page);
  await expect(page.getByText('8 de 13 elementos com quantidade confiável')).toBeVisible();

  await page.goto('/upload');
  await expect(page.getByText('Restam 9 envios.')).toBeVisible();
  await page.getByRole('button', { name: 'Enviar o arquivo de exemplo' }).click();
  await expect(page).toHaveURL(address);
});

test('a file read by an older version asks to be sent again', async ({ page }) => {
  await page.route('**/api/imports/*/events', async (route) => {
    const response = await route.fetch();
    const body = (await response.text()).replaceAll('"outdated":false', '"outdated":true');
    await route.fulfill({ response, body });
  });
  await page.goto('/upload');
  await page.getByRole('button', { name: 'Enviar o arquivo de exemplo' }).click();

  await expect(page.getByText('lido por uma versão anterior')).toBeVisible();
  await expect(page.getByText('Não foi possível carregar')).toBeHidden();
});

test('the upload is seen only by the browser that sent it', async ({ page, browser }) => {
  await page.goto('/upload');
  await page.getByRole('button', { name: 'Enviar o arquivo de exemplo' }).click();
  await modelReady(page);

  const other = await browser.newPage({ locale: 'pt-BR' });
  await other.goto(page.url());

  await expect(other.getByText('Este envio não está mais disponível.')).toBeVisible();
  await other.close();
});

test('a refused file says why and lets the person choose another', async ({ page }) => {
  const ifc = (await readFile(sample)).toString();
  const send = (content: string) =>
    page
      .getByLabel('Escolher arquivos IFC')
      .setInputFiles({ name: 'a.ifc', mimeType: '', buffer: Buffer.from(content) });
  await page.goto('/upload');

  await send('não é um ifc');
  await expect(page.getByRole('alert')).toContainText('não é um IFC');
  await send(ifc.slice(0, ifc.length / 2));
  await expect(page.getByRole('alert')).toContainText('está incompleto');
  await send(ifc.replace('DATA;', 'DATA;\n#99999=IFCWALL((1;'));
  await expect(page.getByRole('alert')).toContainText('erro de escrita na linha');
  await expect(page.getByText('Restam 10 envios.')).toBeVisible();
});

test('while the API does not answer, the page says it is waking up and then recovers', async ({
  page,
}) => {
  let asleep = true;
  await page.route('**/api/imports', (route) => (asleep ? route.abort() : route.continue()));
  await page.goto('/upload');
  await expect(page.getByText('Acordando o servidor.')).toBeVisible();

  asleep = false;

  await expect(page.getByText('Restam 10 envios.')).toBeVisible();
});

test('a budget is built by confirming compositions, and it survives a reload', async ({ page }) => {
  await page.goto('/upload');
  await page.getByRole('button', { name: 'Enviar o arquivo de exemplo' }).click();
  const total = page.getByTestId('budget-total');
  await expect(total).toHaveText(/R\$\s0,00/);

  await addComposition(page, 'house - outer wall - house left', 'alvenaria');
  await expect(total).not.toHaveText(/R\$\s0,00/);
  await expect(page.getByTestId('budget-coverage')).toHaveText('1 de 12 elementos com custo');
  const saved = await total.textContent();

  await page.reload();
  await expect(total).toHaveText(saved!);
  await page.getByRole('button', { name: /^Remover/ }).click();
  await expect(total).toHaveText(/R\$\s0,00/);
});

test('files of the same building open as one project', async ({ page }) => {
  await page.goto('/upload');
  await page
    .getByLabel('Escolher arquivos IFC')
    .setInputFiles([sample, 'public/sample-structural.ifc']);

  await expect(page).toHaveURL(/\/projects\//);
  await expect(page.getByRole('heading', { level: 1 })).toHaveText('sample + sample-structural');
  await modelReady(page);
  const repetitions = page.getByTestId('repetitions');
  await expect(repetitions).toContainText('contam uma vez');

  await repetitions.locator('summary').click();
  await page.getByLabel('Contar em todos os arquivos').check();
  await expect(repetitions).toContainText('contam em todos');
  await page.reload();
  await expect(repetitions).toContainText('contam em todos');

  await page.goto('/upload');
  await expect(page.getByText('Restam 8 envios.')).toBeVisible();
  await expect(page.getByRole('link', { name: 'sample + sample-structural' })).toBeVisible();
});

test('a project has one budget, which warns when a line leaves it', async ({ page }) => {
  await page.goto('/upload');
  await page
    .getByLabel('Escolher arquivos IFC')
    .setInputFiles([sample, 'public/sample-structural.ifc']);
  const total = page.getByTestId('budget-total');
  await expect(total).toHaveText(/R\$\s0,00/);

  await addComposition(page, 'house - inner wall', 'reboco');
  await expect(total).toHaveText(/R\$\s592,06/);

  const repetitions = page.getByTestId('repetitions');
  await repetitions.locator('summary').click();
  const countAll = page.getByLabel('Contar em todos os arquivos');
  await countAll.check();
  await expect(repetitions).toContainText('contam em todos');
  await addComposition(page, 'house - chimney', 'alumínio');
  await expect(total).toHaveText(/R\$\s2\.057,56/);

  await countAll.uncheck();
  await expect(page.getByTestId('without-line')).toContainText('Janela de alumínio');
  await expect(total).toHaveText(/R\$\s592,06/);
  await page.reload();
  await page.getByRole('button', { name: 'Remover Janela de alumínio' }).click();
  await expect(page.getByTestId('without-line')).toBeHidden();
  await expect(total).toHaveText(/R\$\s592,06/);
});

test('earlier uploads can be opened together', async ({ page }) => {
  await page.goto('/upload');
  await page.getByRole('button', { name: 'Enviar três modelos da mesma casa' }).click();
  await expect(page).toHaveURL(/\/projects\//);
  await page.goto('/upload');
  const together = page.getByRole('button', { name: 'Abrir juntos' });
  await expect(together).toBeDisabled();

  await page.getByLabel('Juntar casa-exemplo-climatizacao.ifc').check();
  await page.getByLabel('Juntar casa-exemplo.ifc').check();
  await together.click();

  await expect(page.getByRole('heading', { level: 1 })).toHaveText(
    'casa-exemplo-climatizacao + casa-exemplo',
  );
  await modelReady(page);
});

async function addComposition(page: Page, line: string, search: string): Promise<void> {
  await page
    .getByRole('button', { name: `Adicionar composição a ${line}` })
    .last()
    .click();
  await page.getByLabel('Procurar composição por nome ou código').fill(search);
  await page
    .getByRole('radio', { name: new RegExp(search, 'i') })
    .first()
    .check();
  await page.getByRole('button', { name: 'Confirmar' }).click();
}
