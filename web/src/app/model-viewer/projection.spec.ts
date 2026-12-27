import { PerspectiveCamera } from 'three';
import { projectionOf } from './projection';

describe('projectionOf', () => {
  const camera = new PerspectiveCamera(60, 2, 0.1, 100);
  camera.updateMatrixWorld();
  const project = projectionOf(camera, 800, 400);

  it('puts what is straight ahead in the middle of the view', () => {
    expect(project([0, 0, -5])).toEqual({ x: 400, y: 200 });
  });

  it('puts higher points closer to the top', () => {
    expect(project([0, 1, -5])?.y).toBeLessThan(200);
  });

  it('leaves out what is behind the camera', () => {
    expect(project([0, 0, 5])).toBeNull();
  });
});
