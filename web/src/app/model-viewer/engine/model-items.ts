import type { FragmentsModel } from '@thatopen/fragments';
import type { Box3 } from 'three';

const SPACES = /^IFCSPACE$/;
const BUILDING_LANDMARKS = [/^IFCWINDOW$/, /^IFC(WALL|WALLSTANDARDCASE)$/];

export async function hideSpaces(model: FragmentsModel): Promise<void> {
  await model.setVisible(await idsOfCategory(model, SPACES), false);
}

export async function buildingBounds(model: FragmentsModel): Promise<Box3 | null> {
  for (const landmark of BUILDING_LANDMARKS) {
    const ids = await idsOfCategory(model, landmark);
    if (ids.length) return model.getMergedBox(ids);
  }
  return null;
}

export async function localIdsOf(
  model: FragmentsModel,
  globalIds: readonly string[],
): Promise<number[]> {
  if (!globalIds.length) return [];
  const ids = await model.getLocalIdsByGuids([...globalIds]);
  return ids.filter((id) => id !== null);
}

export async function paintableIdsOf(
  model: FragmentsModel,
  globalIds: readonly string[],
): Promise<number[]> {
  const ids = await localIdsOf(model, globalIds);
  if (!ids.length) return [];
  const withGeometry = new Set(await model.getItemsIdsWithGeometry());
  const paintable = ids.filter((id) => withGeometry.has(id));
  const assemblies = ids.filter((id) => !withGeometry.has(id));
  const parts = assemblies.length ? await model.getItemsChildren(assemblies) : [];
  return [...paintable, ...parts];
}

export async function visibleGlobalIds(model: FragmentsModel): Promise<string[]> {
  const [withGeometry, visible] = await Promise.all([
    model.getItemsIdsWithGeometry(),
    model.getItemsByVisibility(true),
  ]);
  const visibleIds = new Set(visible);
  const guids = await model.getGuidsByLocalIds(withGeometry.filter((id) => visibleIds.has(id)));
  return guids.filter((guid) => guid !== null);
}

async function idsOfCategory(model: FragmentsModel, category: RegExp): Promise<number[]> {
  return Object.values(await model.getItemsOfCategories([category])).flat();
}
