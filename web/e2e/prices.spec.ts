import { Page, expect as base, test } from '@playwright/test';
import { newProject } from './project';
import { workbook } from './spreadsheet';

test.use({ locale: 'pt-BR' });

const expect = base.configure({ timeout: 20_000 });

const COMPOSITION_HEADER = ['Grupo', 'Código da Composição', 'Descrição', 'Unidade'];
const PARTS_HEADER = [
  'Grupo',
  'Código da Composição',
  'Tipo Item',
  'Código do Item',
  'Descrição',
  'Unidade',
  'Coeficiente',
];

const INVENTED_SINAPI = workbook({
  CSD: {
    3: ['Mês de Referência:', '11/2026'],
    4: ['Data de emissão:', '11/12/2026'],
    9: [null, null, null, null, 'SP'],
    10: [...COMPOSITION_HEADER, 'Custo (R$)', '%AS'],
    11: ['Paredes', 101, 'PAREDE INVENTADA PARA TESTE', 'M2', 100, 0],
  },
  ISD: {
    10: ['Classificação', 'Código do Insumo', 'Descrição do Insumo', 'Unidade'],
    11: ['MATERIAL', 1, 'BLOCO INVENTADO', 'UN'],
  },
  Analítico: {
    10: PARTS_HEADER,
    12: ['Paredes', 101, 'INSUMO', 1, 'BLOCO INVENTADO', 'UN', 13],
  },
});

test('prices from a spreadsheet replace the invented ones and reach the materials', async ({
  page,
}) => {
  await openSample(page);
  await sendPrices(page, 'SINAPI_Referência_2026_11.xlsx', INVENTED_SINAPI);
  await expect(page.getByText(/SINAPI SP/).first()).toBeVisible();

  await page
    .getByRole('button', { name: 'Adicionar composição a house - outer wall - house left' })
    .last()
    .click();
  await page.getByLabel('Procurar composição por nome ou código').fill('inventada');
  await page.getByRole('radio', { name: /PAREDE INVENTADA/ }).check();
  await page.getByRole('button', { name: 'Confirmar' }).click();

  await expect(page.getByTestId('budget-total')).not.toHaveText(/R\$\s0,00/);
  await page.getByRole('radio', { name: 'Materiais' }).check();
  await expect(page.getByText('BLOCO INVENTADO')).toBeVisible();
});

test('a file that is not the price table is refused with the reason', async ({ page }) => {
  await openSample(page);

  await sendPrices(page, 'outra.xlsx', Buffer.from('texto'));

  await expect(page.getByRole('alert')).toContainText('não é a planilha mensal do SINAPI');
});

async function openSample(page: Page): Promise<void> {
  await newProject(page);
  await page.getByRole('button', { name: 'Enviar o arquivo de exemplo' }).click();
  await expect(page.getByTestId('budget-total')).toHaveText(/R\$\s0,00/);
}

async function sendPrices(page: Page, name: string, buffer: Buffer): Promise<void> {
  await page.locator('summary', { hasText: 'Mudar a tabela de preços' }).click();
  const form = page.locator('app-sinapi-upload');
  await form.locator('summary').click();
  await form.getByLabel('Arquivo da Caixa').setInputFiles({ name, mimeType: '', buffer });
  await form.getByRole('button', { name: 'Ler os preços' }).click();
}
