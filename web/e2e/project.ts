import { Page } from '@playwright/test';

export async function newProject(page: Page): Promise<void> {
  await page.goto('/projects/new');
  await page.getByLabel('Nome do projeto').fill('Casa da praia');
  await page.getByRole('button', { name: 'Criar novo projeto' }).click();
  await page.getByLabel('Escolher arquivos IFC').waitFor({ state: 'attached' });
}

export async function importIntoNewProject(page: Page, files: string | string[]): Promise<void> {
  await newProject(page);
  await page.getByLabel('Escolher arquivos IFC').setInputFiles(files);
}
