import CameraControls from 'camera-controls';
import {
  AmbientLight,
  Box3,
  Color,
  DirectionalLight,
  MathUtils,
  Matrix4,
  PerspectiveCamera,
  Plane,
  Quaternion,
  Raycaster,
  Scene,
  Sphere,
  Spherical,
  Vector2,
  Vector3,
  Vector4,
  WebGLRenderer,
} from 'three';
import { RenderWindow } from './render-window';

CameraControls.install({
  THREE: {
    Box3,
    MathUtils,
    Matrix4,
    Quaternion,
    Raycaster,
    Sphere,
    Spherical,
    Vector2,
    Vector3,
    Vector4,
  },
});

const BACKGROUND = '#dfe6e2';
const FIELD_OF_VIEW = 60;
const NEAREST = 1;
const FARTHEST = 1000;
const SHARPEST_PIXEL_RATIO = 2;

export class Stage {
  readonly scene = new Scene();
  readonly camera = new PerspectiveCamera(FIELD_OF_VIEW, 1, NEAREST, FARTHEST);
  readonly controls: CameraControls;
  private readonly renderer = new WebGLRenderer({ antialias: true });
  private readonly drawing = new RenderWindow();
  private readonly resizing = new ResizeObserver(() => this.resize());
  private frame = 0;
  private drawnAt = 0;

  constructor(
    private readonly container: HTMLElement,
    private readonly onViewChange: () => void,
  ) {
    this.renderer.localClippingEnabled = true;
    this.renderer.setPixelRatio(Math.min(devicePixelRatio, SHARPEST_PIXEL_RATIO));
    container.append(this.canvas);
    this.controls = this.createControls();
    this.scene.background = new Color(BACKGROUND);
    this.scene.add(sunlight(), new AmbientLight('white', 1));
    this.controls.addEventListener('update', onViewChange);
    this.fit();
    this.resizing.observe(container);
    this.canvas.addEventListener('webglcontextrestored', this.redraw);
    this.frame = requestAnimationFrame(this.tick);
  }

  get canvas(): HTMLCanvasElement {
    return this.renderer.domElement;
  }

  get clippingPlanes(): Plane[] {
    return this.renderer.clippingPlanes as Plane[];
  }

  clip(plane: Plane | null): void {
    this.clippingPlanes.splice(0, Infinity, ...(plane ? [plane] : []));
    this.redraw();
  }

  readonly redraw = (): void => this.drawing.extend(performance.now());

  async redrawWhile(change: Promise<void>): Promise<void> {
    const finish = this.drawing.hold();
    try {
      await change;
    } finally {
      finish();
      this.redraw();
    }
  }

  dispose(): void {
    cancelAnimationFrame(this.frame);
    this.resizing.disconnect();
    this.canvas.removeEventListener('webglcontextrestored', this.redraw);
    this.controls.dispose();
    this.canvas.remove();
    this.renderer.forceContextLoss();
    this.renderer.dispose();
  }

  private readonly tick = (now: number): void => {
    this.frame = requestAnimationFrame(this.tick);
    if (this.controls.update((now - this.drawnAt) / 1000)) this.redraw();
    this.drawnAt = now;
    if (this.drawing.isOpen(now)) this.renderer.render(this.scene, this.camera);
  };

  private createControls(): CameraControls {
    const controls = new CameraControls(this.camera, this.canvas);
    controls.smoothTime = 0.2;
    controls.dollyToCursor = true;
    controls.infinityDolly = true;
    controls.minDistance = 6;
    return controls;
  }

  private resize(): void {
    this.fit();
    this.renderer.render(this.scene, this.camera);
    this.onViewChange();
    this.redraw();
  }

  private fit(): void {
    const { clientWidth, clientHeight } = this.container;
    if (!clientWidth || !clientHeight) return;
    this.renderer.setSize(clientWidth, clientHeight);
    this.camera.aspect = clientWidth / clientHeight;
    this.camera.updateProjectionMatrix();
  }
}

function sunlight(): DirectionalLight {
  const light = new DirectionalLight('white', 1.5);
  light.position.set(5, 10, 3);
  return light;
}
