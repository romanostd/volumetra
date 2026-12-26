export interface Quantity {
  set: string;
  name: string;
  value: number;
  unit: string | null;
  /** O arquivo grava a mesma quantidade mais de uma vez, com valores diferentes. */
  conflicting: boolean;
}

export interface BuildingElement {
  globalId: string;
  type: string;
  name: string | null;
  quantities: Quantity[];
}
