import { Injectable, computed, signal } from '@angular/core';
import type { Point } from '../viewer-model';
import { Measurement } from './measurement';
import { Section } from './section';

const FIRST_SECTION: Section = { axis: 'y', position: 0.5, flipped: false };

@Injectable()
export class ViewerTools {
  private readonly currentSection = signal<Section | null>(null);
  private readonly finished = signal<readonly Measurement[]>([]);
  private readonly firstPoint = signal<Point | null>(null);
  private readonly isMeasuring = signal(false);
  private readonly fadePinned = signal(false);
  private readonly fadeSuggested = signal(false);

  readonly section = this.currentSection.asReadonly();
  readonly measurements = this.finished.asReadonly();
  readonly pendingPoint = this.firstPoint.asReadonly();
  readonly measuring = this.isMeasuring.asReadonly();
  readonly fading = computed(() => this.fadePinned() || this.fadeSuggested());

  toggleSection(): void {
    this.currentSection.update((section) => (section ? null : FIRST_SECTION));
  }

  changeSection(change: Partial<Section>): void {
    this.currentSection.update((section) => section && { ...section, ...change });
  }

  toggleMeasuring(): void {
    this.isMeasuring.update((measuring) => !measuring);
    this.firstPoint.set(null);
  }

  addPoint(point: Point): void {
    const start = this.firstPoint();
    this.firstPoint.set(start ? null : point);
    if (start) this.finished.update((measurements) => [...measurements, { start, end: point }]);
  }

  cancel(): void {
    if (this.firstPoint()) this.firstPoint.set(null);
    else this.isMeasuring.set(false);
  }

  clearMeasurements(): void {
    this.finished.set([]);
    this.firstPoint.set(null);
  }

  toggleFade(): void {
    this.fadePinned.set(!this.fading());
    this.fadeSuggested.set(false);
  }

  suggestFade(suggested: boolean): void {
    this.fadeSuggested.set(suggested);
  }

  reset(): void {
    this.currentSection.set(null);
    this.clearMeasurements();
    this.isMeasuring.set(false);
    this.fadePinned.set(false);
    this.fadeSuggested.set(false);
  }
}
