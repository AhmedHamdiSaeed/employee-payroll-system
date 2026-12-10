import { ChangeDetectionStrategy, Component, input, output } from '@angular/core';

@Component({
  selector: 'app-confirm-dialog',
  standalone: true,
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div class="modal-backdrop" (click)="cancelled.emit()">
      <div
        class="modal modal--sm"
        role="alertdialog"
        aria-modal="true"
        [attr.aria-labelledby]="'confirm-title'"
        (click)="$event.stopPropagation()">
        <div class="modal__header">
          <h2 id="confirm-title">{{ title() }}</h2>
        </div>
        <div class="modal__body">
          <p class="confirm-text">{{ message() }}</p>
        </div>
        <div class="modal__footer">
          <button type="button" class="btn btn--ghost" [disabled]="busy()" (click)="cancelled.emit()">
            Cancel
          </button>
          <button type="button" class="btn btn--danger" [disabled]="busy()" (click)="confirmed.emit()">
            @if (busy()) { Processing... } @else { {{ confirmLabel() }} }
          </button>
        </div>
      </div>
    </div>
  `,
  styles: [`
    .confirm-text {
      margin: 0;
      color: var(--text-secondary);
      line-height: 1.55;
    }
  `]
})
export class ConfirmDialogComponent {
  readonly title = input.required<string>();
  readonly message = input.required<string>();
  readonly confirmLabel = input('Confirm');
  readonly busy = input(false);

  readonly confirmed = output<void>();
  readonly cancelled = output<void>();
}

