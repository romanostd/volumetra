import { Page, expect, test } from '@playwright/test';

const SLEEPING_API_TIMEOUT_MS = 120_000;

test('an example opens in 3D with its budget', async ({ page }) => {
  await page.goto('explore/house');

  await modelReady(page);
  await expect(page.getByTestId('budget-total')).toContainText('R$');
});

test('a file goes to the API and comes back measured', async ({ page }) => {
  test.skip(!process.env['API_EXPECTED'], 'There is no published API');
  await page.goto('projects/new');
  await page.getByLabel('Nome do projeto').fill('Teste da publicação');
  await page.getByRole('button', { name: 'Criar novo projeto' }).click();
  await expect(page.getByText(/Restam? \d+ envios?/)).toBeVisible({
    timeout: SLEEPING_API_TIMEOUT_MS,
  });

  await page.getByRole('button', { name: 'Enviar o arquivo de exemplo' }).click();

  await expect(page.getByText('8 de 13 elementos com quantidade confiável')).toBeVisible({
    timeout: SLEEPING_API_TIMEOUT_MS,
  });
  await modelReady(page);
  await page.locator('summary', { hasText: 'Gerenciar o projeto' }).click();
  await page.getByRole('button', { name: 'Apagar o projeto' }).click();
  await page.getByRole('button', { name: 'Apagar', exact: true }).click();
  await expect(page.getByRole('heading', { name: 'Projetos prontos' })).toBeVisible();
});

async function modelReady(page: Page): Promise<void> {
  await expect(page.locator('app-model-viewer')).toHaveAttribute('data-state', 'ready', {
    timeout: 60_000,
  });
}
