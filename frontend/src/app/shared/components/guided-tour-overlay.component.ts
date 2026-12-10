import { DOCUMENT } from '@angular/common';
import {
  ChangeDetectionStrategy,
  Component,
  HostListener,
  computed,
  effect,
  inject,
  signal
} from '@angular/core';
import { GuidedTourService } from '../../core/services/guided-tour.service';
import { I18nService } from '../../core/services/i18n.service';

interface SpotlightRect {
  top: number;
  left: number;
  width: number;
  height: number;
}

@Component({
  selector: 'app-guided-tour-overlay',
  standalone: true,
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    @if (tour.isTourOpen() && tour.currentStep(); as step) {
      <div class="tour-layer no-print" (click)="tour.endTour()">
        @if (spotlightRect(); as rect) {
          <div
            class="tour-spotlight"
            [style.top.px]="rect.top"
            [style.left.px]="rect.left"
            [style.width.px]="rect.width"
            [style.height.px]="rect.height"
            (click)="$event.stopPropagation()">
          </div>
        } @else {
          <div class="tour-backdrop-fallback"></div>
        }

        <section
          class="tour-popover"
          role="dialog"
          aria-modal="true"
          [style.top.px]="popoverPosition().top"
          [style.left.px]="popoverPosition().left"
          (click)="$event.stopPropagation()">
          <h3 class="tour-popover__title">{{ stepTitle() }}</h3>
          <p class="tour-popover__desc">{{ stepDescription() }}</p>

          <div class="tour-popover__progress">
            <span class="tour-popover__counter">
              {{ i18n.t('guide.stepOf', { current: tour.currentIndex() + 1, total: tour.totalSteps() }) }}
            </span>
            <div class="tour-dots" aria-hidden="true">
              @for (s of tour.steps(); track s.targetId) {
                <span
                  class="tour-dots__item"
                  [class.tour-dots__item--active]="$index === tour.currentIndex()">
                </span>
              }
            </div>
          </div>

          <footer class="tour-popover__footer">
            <button type="button" class="tour-link-btn" (click)="tour.endTour()">
              {{ i18n.t('guide.endTour') }}
            </button>

            <div class="tour-popover__nav">
              @if (tour.currentIndex() > 0) {
                <button type="button" class="btn btn--ghost btn--sm" (click)="tour.prevStep()">
                  {{ i18n.t('common.back') }}
                </button>
              }
              <button type="button" class="tour-next-btn" (click)="tour.nextStep()">
                @if (tour.currentIndex() + 1 >= tour.totalSteps()) {
                  {{ i18n.t('common.finish') }}
                } @else {
                  {{ i18n.t('common.next') }}
                }
              </button>
            </div>
          </footer>
        </section>
      </div>
    }

    @if (tour.helpTopic(); as topic) {
      <div class="modal-backdrop no-print" (click)="tour.closeHelp()">
        <div class="modal modal--help" role="dialog" aria-modal="true" (click)="$event.stopPropagation()">
          <header class="modal__header">
            <h2>{{ topic.title }}</h2>
            <button type="button" class="btn-icon" (click)="tour.closeHelp()" aria-label="Close help">&times;</button>
          </header>
          <div class="modal__body">
            <ul class="help-tips">
              @for (tip of topic.tips; track tip) {
                <li>{{ tip }}</li>
              }
            </ul>
          </div>
          <footer class="modal__footer">
            <button type="button" class="btn btn--primary btn--sm" (click)="tour.closeHelp()">
              {{ i18n.t('common.close') }}
            </button>
          </footer>
        </div>
      </div>
    }
  `,
  styles: [`
    .tour-layer {
      position: fixed;
      inset: 0;
      z-index: 1500;
    }

    .tour-backdrop-fallback {
      position: fixed;
      inset: 0;
      background: rgba(15, 23, 42, 0.55);
    }

    .tour-spotlight {
      position: fixed;
      border-radius: 0.5rem;
      border: 2px solid #2563eb;
      box-shadow: 0 0 0 9999px rgba(15, 23, 42, 0.55), 0 0 0 4px rgba(37, 99, 235, 0.25);
      pointer-events: none;
      transition: all 0.22s ease;
    }

    .tour-popover {
      position: fixed;
      width: min(25rem, calc(100vw - 2rem));
      background: #ffffff;
      border-radius: 0.75rem;
      padding: 1.125rem 1.25rem;
      box-shadow: 0 18px 40px rgba(15, 23, 42, 0.24);
      border: 1px solid #e2e8f0;
      z-index: 1510;
      transition: top 0.2s ease, left 0.2s ease;

      &__title {
        margin: 0 0 0.45rem;
        font-size: 1rem;
        font-weight: 700;
        color: #0f172a;
      }

      &__desc {
        margin: 0 0 1rem;
        font-size: 0.85rem;
        color: #475569;
        line-height: 1.55;
      }

      &__progress {
        display: flex;
        align-items: center;
        justify-content: space-between;
        gap: 0.75rem;
        margin-bottom: 1rem;
      }

      &__counter {
        font-size: 0.75rem;
        color: #64748b;
        font-weight: 600;
      }

      &__footer {
        display: flex;
        align-items: center;
        justify-content: space-between;
        gap: 0.75rem;
      }

      &__nav {
        display: flex;
        align-items: center;
        gap: 0.5rem;
      }
    }

    .tour-dots {
      display: flex;
      align-items: center;
      gap: 0.3rem;

      &__item {
        width: 0.4rem;
        height: 0.4rem;
        border-radius: 9999px;
        background: #cbd5e1;
        transition: all 0.2s ease;

        &--active {
          width: 1.15rem;
          background: #2563eb;
        }
      }
    }

    .tour-link-btn {
      border: none;
      background: transparent;
      color: #475569;
      font: inherit;
      font-size: 0.8125rem;
      font-weight: 600;
      cursor: pointer;
      padding: 0.25rem 0;

      &:hover { color: #0f172a; }
    }

    .tour-next-btn {
      background: #142447;
      color: #ffffff;
      border: none;
      border-radius: 0.375rem;
      padding: 0.45rem 0.95rem;
      font: inherit;
      font-size: 0.8125rem;
      font-weight: 600;
      cursor: pointer;

      &:hover { background: #1e3566; }
    }

    .modal--help {
      width: min(36rem, calc(100vw - 2rem));
    }

    .help-tips {
      margin: 0;
      padding-inline-start: 1.25rem;
      display: flex;
      flex-direction: column;
      gap: 0.75rem;
      color: var(--text-secondary);
      font-size: 0.875rem;
      line-height: 1.6;
    }
  `]
})
export class GuidedTourOverlayComponent {
  readonly tour = inject(GuidedTourService);
  readonly i18n = inject(I18nService);
  private readonly doc = inject(DOCUMENT);

  readonly spotlightRect = signal<SpotlightRect | null>(null);

  readonly stepTitle = computed(() => {
    const step = this.tour.currentStep();
    if (!step) return '';
    const translated = this.i18n.t(step.titleKey);
    return translated === step.titleKey ? step.fallbackTitle : translated;
  });

  readonly stepDescription = computed(() => {
    const step = this.tour.currentStep();
    if (!step) return '';
    const translated = this.i18n.t(step.descriptionKey);
    return translated === step.descriptionKey ? step.fallbackDescription : translated;
  });

  readonly popoverPosition = computed(() => {
    const rect = this.spotlightRect();
    const vw = typeof window !== 'undefined' ? window.innerWidth : 1200;
    const vh = typeof window !== 'undefined' ? window.innerHeight : 800;
    const popWidth = Math.min(400, vw - 32);

    if (!rect) {
      return {
        top: Math.max(24, vh / 2 - 110),
        left: Math.max(16, (vw - popWidth) / 2)
      };
    }

    const preferBelow = rect.top + rect.height + 240 < vh;
    const top = preferBelow
      ? rect.top + rect.height + 14
      : Math.max(16, rect.top - 220);

    const rawLeft = this.i18n.isRtl()
      ? rect.left
      : rect.left + rect.width - popWidth;

    const left = Math.max(16, Math.min(vw - popWidth - 16, rawLeft));
    return { top, left };
  });

  constructor() {
    effect(() => {
      const open = this.tour.isTourOpen();
      const step = this.tour.currentStep();
      if (!open || !step) {
        this.spotlightRect.set(null);
        return;
      }

      setTimeout(() => this.measureTarget(step.targetId), 40);
    });
  }

  @HostListener('window:resize')
  @HostListener('window:scroll')
  onViewportChange(): void {
    const step = this.tour.currentStep();
    if (this.tour.isTourOpen() && step) {
      this.measureTarget(step.targetId);
    }
  }

  private measureTarget(targetId: string): void {
    const el = this.doc.querySelector(`[data-tour-id="${targetId}"]`) as HTMLElement | null;
    if (!el) {
      this.spotlightRect.set(null);
      return;
    }

    el.scrollIntoView({ behavior: 'smooth', block: 'nearest' });
    const r = el.getBoundingClientRect();
    const pad = 6;
    this.spotlightRect.set({
      top: Math.max(4, r.top - pad),
      left: Math.max(4, r.left - pad),
      width: r.width + pad * 2,
      height: r.height + pad * 2
    });
  }
}

