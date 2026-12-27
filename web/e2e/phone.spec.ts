import { devices, expect, test } from '@playwright/test';
import { modelReady } from './viewer';

const { viewport, userAgent, isMobile, hasTouch } = devices['Pixel 7'];
test.use({ viewport, userAgent, isMobile, hasTouch, locale: 'pt-BR' });

for (const address of ['/', '/projects/new', '/explore/house']) {
  test(`${address} fits a phone without scrolling sideways`, async ({ page }) => {
    await page.goto(address);
    await expect(page.getByRole('heading', { level: 1 })).toBeVisible();

    const overflow = await page.evaluate(
      () => document.documentElement.scrollWidth - document.documentElement.clientWidth,
    );
    expect(overflow).toBeLessThanOrEqual(0);
  });
}

test('a tap on the 3D shows the element', async ({ page }) => {
  await page.goto('/explore/house');
  await modelReady(page);
  const { x, y, width, height } = (await page.locator('app-model-viewer .canvas').boundingBox())!;

  await page.touchscreen.tap(x + width / 2, y + height / 2);

  await expect(page.getByTestId('global-id')).toBeVisible();
});
