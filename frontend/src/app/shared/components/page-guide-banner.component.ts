import { ChangeDetectionStrategy, Component, inject, input } from '@angular/core';
import {
  GuidedTourService,
  PageHelpTopic,
  TourStep
} from '../../core/services/guided-tour.service';
import { I18nService } from '../../core/services/i18n.service';

@Component({
  selector: 'app-page-guide-banner',
  standalone: true,
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    @if (!tour.isBannerDismissed(pageKey())) {
      <section class="guide-banner no-print" [attr.aria-label]="title()">
        <div class="guide-banner__content">
          <div class="guide-banner__icon" aria-hidden="true">
            <svg width="20" height="20" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2">
              <path d="M14 2H6a2 2 0 0 0-2 2v16a2 2 0 0 0 2 2h12a2 2 0 0 0 2-2V8z"/>
              <polyline points="14 2 14 8 20 8"/>
              <line x1="16" y1="13" x2="8" y2="13"/>
              <line x1="16" y1="17" x2="8" y2="17"/>
            </svg>
          </div>
          <div class="guide-banner__text">
            <strong>{{ title() }}</strong>
            <p>{{ description() }}</p>
          </div>
        </div>

        <div class="guide-banner__actions">
          <button
            type="button"
            class="guide-btn guide-btn--navy"
            (click)="tour.startTour(tourSteps())">
            <svg width="15" height="15" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" aria-hidden="true">
              <circle cx="6" cy="19" r="3"/><path d="M9 19h8.5a3.5 3.5 0 0 0 0-7h-11a3.5 3.5 0 0 1 0-7H15"/><circle cx="18" cy="5" r="3"/>
            </svg>
            {{ i18n.t('guide.explainPage') }}
          </button>

          <button
            type="button"
            class="guide-btn guide-btn--outline"
            (click)="tour.openHelp(helpTopic())">
            <svg width="15" height="15" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" aria-hidden="true">
              <circle cx="12" cy="12" r="10"/><path d="M9.09 9a3 3 0 0 1 5.83 1c0 2-3 3-3 3"/><line x1="12" y1="17" x2="12.01" y2="17"/>
            </svg>
            {{ i18n.t('guide.help') }}
          </button>

          <button
            type="button"
            class="guide-banner__dismiss"
            (click)="tour.dismissBanner(pageKey())"
            aria-label="Dismiss guide banner">
            &times;
          </button>
        </div>
      </section>
    }
  `,
  styles: [`
    .guide-banner {
      display: flex;
      align-items: center;
      justify-content: space-between;
      flex-wrap: wrap;
      gap: 1rem;
      padding: 0.85rem 1.125rem;
      margin-bottom: 1.25rem;
      background: #f0f7ff;
      border: 1px solid #cfe2ff;
      border-radius: var(--radius-md);

      &__content {
        display: flex;
        align-items: center;
        gap: 0.875rem;
        flex: 1;
        min-width: 16rem;
      }

      &__icon {
        width: 2.5rem;
        height: 2.5rem;
        border-radius: 50%;
        background: #ffffff;
        border: 1px solid #dbeafe;
        color: #1e3a8a;
        display: grid;
        place-items: center;
        flex-shrink: 0;
      }

      &__text {
        strong {
          display: block;
          font-size: 0.9rem;
          color: #0f172a;
          margin-bottom: 0.125rem;
        }

        p {
          margin: 0;
          font-size: 0.8125rem;
          color: #475569;
          line-height: 1.45;
        }
      }

      &__actions {
        display: flex;
        align-items: center;
        gap: 0.55rem;
      }

      &__dismiss {
        border: none;
        background: transparent;
        color: #64748b;
        font-size: 1.25rem;
        line-height: 1;
        cursor: pointer;
        padding: 0.25rem 0.35rem;

        &:hover { color: #0f172a; }
      }
    }

    .guide-btn {
      display: inline-flex;
      align-items: center;
      gap: 0.4rem;
      padding: 0.48rem 0.85rem;
      border-radius: var(--radius-sm);
      font: inherit;
      font-size: 0.8125rem;
      font-weight: 600;
      cursor: pointer;
      white-space: nowrap;
      transition: transform 0.1s ease, background-color 0.15s ease;

      &--navy {
        background: #142447;
        border: 1px solid #142447;
        color: #ffffff;

        &:hover { background: #1e3566; }
      }

      &--outline {
        background: #ffffff;
        border: 1px solid #93c5fd;
        color: #1d4ed8;

        &:hover { background: #eff6ff; }
      }
    }
  `]
})
export class PageGuideBannerComponent {
  readonly tour = inject(GuidedTourService);
  readonly i18n = inject(I18nService);

  readonly pageKey = input.required<string>();
  readonly title = input.required<string>();
  readonly description = input.required<string>();
  readonly tourSteps = input.required<TourStep[]>();
  readonly helpTopic = input.required<PageHelpTopic>();
}

