import type { SimpleRenderer } from '@thatopen/components';
import { Box3, Plane } from 'three';
import { Section, sectionPlane } from '../tools/section';

export class SectionCut {
  private readonly plane = new Plane();

  constructor(private readonly renderer: SimpleRenderer) {}

  apply(bounds: Box3, section: Section | null): void {
    if (section) this.plane.copy(sectionPlane(bounds, section));
    this.renderer.setPlane(section !== null, this.plane);
  }

  dispose(): void {
    this.renderer.setPlane(false, this.plane);
  }
}
