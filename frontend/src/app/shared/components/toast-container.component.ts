import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { ToastService } from '../../core/services/toast.service';

@Component({
  selector: 'app-toast-container',
  standalone: true,
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div class="toast-region" aria-live="polite" aria-atomic="true">
      @for (toast of toastService.toasts(); track toast.id) {
        <div class="toast" [class]="'toast toast--' + toast.variant" role="status">
          <div class="toast__body">
            <strong class="toast__title">{{ toast.title }}</strong>
            <p class="toast__message">{{ toast.message }}</p>
          </div>
          <button
            type="button"
            class="toast__close"
            (click)="toastService.dismiss(toast.id)"
            aria-label="Dismiss notification">
            &times;
          </button>
        </div>
      }
    </div>
  `,
  styles: [`
    .toast-region {
      position: fixed;
      top: 1.25rem;
      right: 1.25rem;
      z-index: 1200;
      display: flex;
      flex-direction: column;
      gap: 0.75rem;
      max-width: min(24rem, calc(100vw - 2rem));
    }

    .toast {
      display: flex;
      align-items: flex-start;
      justify-content: space-between;
      gap: 0.75rem;
      padding: 0.875rem 1rem;
      border-radius: var(--radius-md);
      background: var(--bg-surface);
      border: 1px solid var(--border-subtle);
      border-left-width: 4px;
      box-shadow: var(--shadow-lg);
      animation: toastSlideIn 0.2s ease-out;

      &--success { border-left-color: var(--color-success); }
      &--error { border-left-color: var(--color-danger); }
      &--warning { border-left-color: var(--color-warning); }
      &--info { border-left-color: var(--accent-primary); }

      &__title {
        display: block;
        font-size: 0.875rem;
        color: var(--text-primary);
        margin-bottom: 0.125rem;
      }

      &__message {
        margin: 0;
        font-size: 0.8125rem;
        color: var(--text-secondary);
        line-height: 1.4;
      }

      &__close {
        border: none;
        background: transparent;
        color: var(--text-muted);
        font-size: 1.25rem;
        line-height: 1;
        cursor: pointer;
        padding: 0 0.25rem;

        &:hover { color: var(--text-primary); }
      }
    }

    @keyframes toastSlideIn {
      from { opacity: 0; transform: translateX(12px); }
      to { opacity: 1; transform: translateX(0); }
    }

    @media print {
      .toast-region { display: none; }
    }
  `]
})
export class ToastContainerComponent {
  readonly toastService = inject(ToastService);
}

