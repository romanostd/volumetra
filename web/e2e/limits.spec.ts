import { expect, test } from '@playwright/test';

test.use({ locale: 'pt-BR' });

const refusals = {
  'visitor-limit': 'passa do que você ainda pode enviar',
  'network-limit': 'A sua rede atingiu o limite',
  'daily-limit': 'O site atingiu o limite de envios de hoje',
  'too-many-requests': 'Foram muitos envios seguidos',
};

for (const [code, reason] of Object.entries(refusals)) {
  test(`an upload refused by "${code}" says why`, async ({ page }) => {
    await page.route('**/api/imports', (route) =>
      route.request().method() === 'POST'
        ? route.fulfill({ status: 429, contentType: 'application/problem+json', json: { code } })
        : route.continue(),
    );
    await page.goto('/upload');

    await page.getByRole('button', { name: 'Enviar o arquivo de exemplo' }).click();

    await expect(page.getByRole('alert')).toContainText(reason);
  });
}
