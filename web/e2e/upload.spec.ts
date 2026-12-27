import { Page, expect as base, test } from '@playwright/test';
import { readFile } from 'node:fs/promises';
import { importIntoNewProject, newProject } from './project';
import { clickableGlobalIds, modelReady, openTab, showTakeoff } from './viewer';

test.use({ locale: 'pt-BR' });

const sample = 'public/sample.ifc';

const COLD_API_TIMEOUT_MS = 20_000;
const expect = base.configure({ timeout: COLD_API_TIMEOUT_MS });

test('a model imported into a new project opens in 3D with the quantities the API read', async ({
  page,
}) => {
  await page.goto('/');
  await page.getByRole('link', { name: 'Criar novo projeto' }).click();
  await page.getByLabel('Nome do projeto').fill('Casa da praia');
  await page.getByRole('button', { name: 'Criar novo projeto' }).click();
  await expect(page.getByText('Restam 10 envios.')).toBeVisible();
  await page.getByLabel('Escolher arquivos IFC').setInputFiles(sample);

  await expect(page.getByRole('heading', { level: 1 })).toHaveText('Casa da praia');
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

test('the project is still there after leaving, with its picture and its 3D', async ({ page }) => {
  await importIntoNewProject(page, sample);
  await modelReady(page);
  await expect.poll(() => savedPictures(page)).toBe(1);

  await page.goto('/');
  const project = page.getByRole('link', { name: 'Casa da praia' });
  await expect(project).toContainText('1 modelo');
  await expect(project.getByRole('presentation')).toBeVisible();
  await project.click();

  await modelReady(page);
  await expect(page.getByText('8 de 13 elementos com quantidade confiável')).toBeVisible();
});

test('importing a file again brings the 3D back without using another upload', async ({ page }) => {
  await importIntoNewProject(page, sample);
  await modelReady(page);
  await page.evaluate(() => caches.delete('volumetra-models'));
  await page.reload();
  await expect(page.getByText('Sem 3D neste navegador: sample.ifc.')).toBeVisible();

  await openTab(page, 'Modelos');
  await expect(page.getByText('Restam 9 envios.')).toBeVisible();
  await page.getByLabel('Escolher arquivos IFC').setInputFiles(sample);

  await modelReady(page);
  await openTab(page, 'Modelos');
  await expect(page.getByText('Restam 9 envios.')).toBeVisible();
});

test('a project grows, loses a model, changes its name and is deleted', async ({ page }) => {
  await importIntoNewProject(page, sample);
  await modelReady(page);
  await openTab(page, 'Modelos');
  await page.getByLabel('Escolher arquivos IFC').setInputFiles('public/sample-structural.ifc');
  await modelReady(page);
  await openTab(page, 'Modelos');
  await expect(page.getByTestId('repetitions')).toContainText('contam uma vez');

  await page.getByLabel('Nome do projeto').fill('Casa do campo');
  await page.getByRole('button', { name: 'Renomear' }).click();
  await expect(page.getByRole('heading', { level: 1 })).toHaveText('Casa do campo');

  await page.getByRole('button', { name: 'Remover sample-structural.ifc' }).click();
  await page.getByRole('button', { name: 'Apagar', exact: true }).click();
  await expect(page.getByTestId('repetitions')).toBeHidden();
  await modelReady(page);

  await openTab(page, 'Modelos');
  await page.getByRole('button', { name: 'Apagar o projeto' }).click();
  await page.getByRole('button', { name: 'Apagar', exact: true }).click();
  await expect(page).toHaveURL('/');
  await expect(page.getByRole('heading', { name: 'Projetos prontos' })).toBeVisible();
  await expect(page.getByRole('link', { name: 'Casa do campo' })).toBeHidden();
});

test('a file read by an older version asks to be sent again', async ({ page }) => {
  await page.route('**/api/imports/*/events', async (route) => {
    const response = await route.fetch();
    const body = (await response.text()).replaceAll('"outdated":false', '"outdated":true');
    await route.fulfill({ response, body });
  });
  await importIntoNewProject(page, sample);

  await expect(page.getByText('lido por uma versão anterior')).toBeVisible();
  await expect(page.getByText('Não foi possível carregar')).toBeHidden();
});

test('the project is seen only by the browser that created it', async ({ page, browser }) => {
  await importIntoNewProject(page, sample);
  await modelReady(page);

  const other = await browser.newPage({ locale: 'pt-BR' });
  await other.goto(page.url());

  await expect(other.getByText('Este projeto não está mais disponível.')).toBeVisible();
  await other.close();
});

test('a refused file says why and lets the person choose another', async ({ page }) => {
  const ifc = (await readFile(sample)).toString();
  const send = (content: string) =>
    page
      .getByLabel('Escolher arquivos IFC')
      .setInputFiles({ name: 'a.ifc', mimeType: '', buffer: Buffer.from(content) });
  await newProject(page);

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
  await newProject(page);
  await expect(page.getByText('Acordando o servidor.')).toBeVisible();

  asleep = false;

  await expect(page.getByText('Restam 10 envios.')).toBeVisible();
});

test('a budget is built by confirming compositions, and it survives a reload', async ({ page }) => {
  await importIntoNewProject(page, sample);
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

test('files of the same building are measured together', async ({ page }) => {
  await importIntoNewProject(page, [sample, 'public/sample-structural.ifc']);

  await modelReady(page);
  await openTab(page, 'Modelos');
  const repetitions = page.getByTestId('repetitions');
  await expect(repetitions).toContainText('contam uma vez');

  await repetitions.locator('summary').click();
  await page.getByLabel('Contar em todos os arquivos').check();
  await expect(repetitions).toContainText('contam em todos');
  await page.reload();
  await openTab(page, 'Modelos');
  await expect(repetitions).toContainText('contam em todos');
});

test('a project has one budget, which warns when a line leaves it', async ({ page }) => {
  await importIntoNewProject(page, [sample, 'public/sample-structural.ifc']);
  const total = page.getByTestId('budget-total');
  await expect(total).toHaveText(/R\$\s0,00/);

  await addComposition(page, 'house - inner wall', 'reboco');
  await expect(total).toHaveText(/R\$\s592,06/);

  await openTab(page, 'Modelos');
  const repetitions = page.getByTestId('repetitions');
  await repetitions.locator('summary').click();
  const countAll = page.getByLabel('Contar em todos os arquivos');
  await countAll.check();
  await expect(repetitions).toContainText('contam em todos');
  await openTab(page, 'Orçamento');
  await page.locator('summary', { hasText: 'Linhas sem composição' }).click();
  await addComposition(page, 'house - chimney', 'alumínio');
  await expect(total).toHaveText(/R\$\s2\.057,56/);

  await openTab(page, 'Modelos');
  await repetitions.locator('summary').click();
  await countAll.uncheck();
  await expect(repetitions).toContainText('contam uma vez');
  await openTab(page, 'Orçamento');
  await expect(page.getByTestId('without-line')).toContainText('Janela de alumínio');
  await expect(total).toHaveText(/R\$\s592,06/);
  await page.reload();
  await page.getByRole('button', { name: 'Remover Janela de alumínio' }).click();
  await expect(page.getByTestId('without-line')).toBeHidden();
  await expect(total).toHaveText(/R\$\s592,06/);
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

function savedPictures(page: Page): Promise<number> {
  return page.evaluate(async () => {
    const saved = await (await caches.open('volumetra-models')).keys();
    return saved.filter(({ url }) => url.endsWith('.webp')).length;
  });
}
