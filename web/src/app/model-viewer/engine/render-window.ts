const SETTLING_MS = 500;

export class RenderWindow {
  private openUntil = 0;
  private holds = 0;

  extend(now: number): void {
    this.openUntil = now + SETTLING_MS;
  }

  hold(): () => void {
    this.holds++;
    let released = false;
    return () => {
      if (!released) this.holds--;
      released = true;
    };
  }

  isOpen(now: number): boolean {
    return this.holds > 0 || now < this.openUntil;
  }
}
