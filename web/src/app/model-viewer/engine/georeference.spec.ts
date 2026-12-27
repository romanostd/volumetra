import { Matrix4, Vector3 } from 'three';
import { Georeference, georeferenceShift } from './georeference';

function map(eastings: number, northings: number, degrees = 0, height = 0): Georeference {
  const angle = (degrees * Math.PI) / 180;
  return {
    name: 'EPSG:31983',
    mapUnit: 'METRE',
    mapConversion: {
      eastings,
      northings,
      orthogonalHeight: height,
      xAxisAbscissa: Math.cos(angle),
      xAxisOrdinate: Math.sin(angle),
      scale: 1,
    },
  };
}

function moved(point: Vector3, base: Georeference, other: Georeference, origin = new Vector3()) {
  const result = point
    .clone()
    .applyMatrix4(georeferenceShift(base, other, origin) ?? new Matrix4());
  return result.toArray().map((value) => Math.round(value * 1e6) / 1e6 + 0);
}

describe('georeferenceShift', () => {
  it('moves a model by the distance between the two map origins', () => {
    expect(moved(new Vector3(1, 2, 3), map(1000, 2000), map(1010, 2020, 0, 5))).toEqual([
      11, 7, -17,
    ]);
  });

  it('uses the axes of the first model', () => {
    expect(moved(new Vector3(), map(0, 0, 90), map(0, 10, 90))).toEqual([10, 0, 0]);
  });

  it('turns a model whose axes point elsewhere', () => {
    expect(moved(new Vector3(1, 0, 0), map(0, 0), map(0, 0, 90))).toEqual([0, 0, -1]);
  });

  it('turns around the origin of the file, wherever it is in the scene', () => {
    const origin = new Vector3(100, 0, 0);
    expect(moved(new Vector3(101, 0, 0), map(0, 0), map(0, 0, 90), origin)).toEqual([100, 0, -1]);
  });

  it('gives up when the files do not share a coordinate system', () => {
    const base = map(0, 0);
    expect(georeferenceShift(base, null, new Vector3())).toBeNull();
    expect(georeferenceShift(base, { ...base, name: 'EPSG:4326' }, new Vector3())).toBeNull();
    expect(georeferenceShift(base, { ...base, mapUnit: 'FOOT' }, new Vector3())).toBeNull();
    expect(georeferenceShift(base, { ...base, mapConversion: null }, new Vector3())).toBeNull();
  });
});
