import { Injectable, computed, signal } from '@angular/core';

export interface TourStep {
  targetId: string;
  titleKey: string;
  descriptionKey: string;
  fallbackTitle: string;
  fallbackDescription: string;
}

export interface PageHelpTopic {
  title: string;
  tips: string[];
}

@Injectable({ providedIn: 'root' })
export class GuidedTourService {
  readonly steps = signal<TourStep[]>([]);
  readonly currentIndex = signal(0);
  readonly isTourOpen = signal(false);
  readonly helpTopic = signal<PageHelpTopic | null>(null);
  private readonly dismissedPages = signal<Set<string>>(new Set());

  readonly currentStep = computed(() => {
    const list = this.steps();
    const idx = this.currentIndex();
    return list[idx] ?? null;
  });

  readonly totalSteps = computed(() => this.steps().length);

  isBannerDismissed(pageKey: string): boolean {
    return this.dismissedPages().has(pageKey);
  }

  dismissBanner(pageKey: string): void {
    this.dismissedPages.update((prev) => {
      const next = new Set(prev);
      next.add(pageKey);
      return next;
    });
  }

  startTour(steps: TourStep[]): void {
    if (steps.length === 0) {
      return;
    }
    this.steps.set(steps);
    this.currentIndex.set(0);
    this.isTourOpen.set(true);
  }

  nextStep(): void {
    const next = this.currentIndex() + 1;
    if (next >= this.steps().length) {
      this.endTour();
      return;
    }
    this.currentIndex.set(next);
  }

  prevStep(): void {
    const prev = this.currentIndex() - 1;
    if (prev >= 0) {
      this.currentIndex.set(prev);
    }
  }

  endTour(): void {
    this.isTourOpen.set(false);
    this.steps.set([]);
    this.currentIndex.set(0);
  }

  openHelp(topic: PageHelpTopic): void {
    this.helpTopic.set(topic);
  }

  closeHelp(): void {
    this.helpTopic.set(null);
  }
}

