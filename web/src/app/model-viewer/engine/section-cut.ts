import { Box3, Plane } from 'three';
import { Section, sectionPlane } from '../tools/section';
import type { Stage } from './stage';

export class SectionCut {
  private readonly plane = new Plane();

  constructor(private readonly stage: Stage) {}

  apply(bounds: Box3, section: Section | null): void {
    this.stage.clip(section && this.plane.copy(sectionPlane(bounds, section)));
  }
}
