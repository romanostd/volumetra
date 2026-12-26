export interface Quantity {
  set: string;
  name: string;
  value: number;
  unit: string | null;
}

export interface BuildingElement {
  globalId: string;
  type: string;
  name: string | null;
  quantities: Quantity[];
}
