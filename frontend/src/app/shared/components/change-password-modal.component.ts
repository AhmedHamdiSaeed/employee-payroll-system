import { ChangeDetectionStrategy, Component, inject, output, signal } from '@angular/core';
import { FormControl, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import { finalize } from 'rxjs';
import { ApiProblemError } from '../../core/models/problem-details.models';
import { AuthService } from '../../core/services/auth.service';
import { I18nService } from '../../core/services/i18n.service';
import { ToastService } from '../../core/services/toast.service';

@Component({
  selector: 'app-change-password-modal',
  standalone: true,
  imports: [ReactiveFormsModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div class="modal-backdrop" (click)="closed.emit()">
      <div class="modal modal--sm" role="dialog" aria-modal="true" (click)="$event.stopPropagation()">
        <header class="modal__header">
          <h2>{{ i18n.t('password.title') }}</h2>
          <button type="button" class="btn-icon" (click)="closed.emit()" aria-label="Close">&times;</button>
        </header>

        <form [formGroup]="form" (ngSubmit)="submit()" class="modal__body pw-form">
          @if (errorMessage(); as msg) {
            <div class="alert alert--danger" role="alert">{{ msg }}</div>
          }

          <div class="field">
            <label for="pw-current">{{ i18n.t('password.current') }}</label>
            <input id="pw-current" type="password" formControlName="currentPassword" />
          </div>

          <div class="field">
            <label for="pw-new">{{ i18n.t('password.new') }}</label>
            <input id="pw-new" type="password" formControlName="newPassword" />
          </div>

          <footer class="modal__footer modal__footer--sticky">
            <button type="button" class="btn btn--ghost" [disabled]="saving()" (click)="closed.emit()">
              {{ i18n.t('common.cancel') }}
            </button>
            <button type="submit" class="btn btn--primary" [disabled]="saving() || form.invalid">
              @if (saving()) { {{ i18n.t('common.saving') }} } @else { {{ i18n.t('password.update') }} }
            </button>
          </footer>
        </form>
      </div>
    </div>
  `,
  styles: [`
    .pw-form {
      display: flex;
      flex-direction: column;
      gap: 1rem;
    }
  `]
})
export class ChangePasswordModalComponent {
  private readonly authService = inject(AuthService);
  private readonly toast = inject(ToastService);
  readonly i18n = inject(I18nService);

  readonly closed = output<void>();
  readonly saving = signal(false);
  readonly errorMessage = signal<string | null>(null);

  readonly form = new FormGroup({
    currentPassword: new FormControl('', { nonNullable: true, validators: [Validators.required] }),
    newPassword: new FormControl('', {
      nonNullable: true,
      validators: [Validators.required, Validators.minLength(8)]
    })
  });

  submit(): void {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }
    this.saving.set(true);
    this.errorMessage.set(null);

    this.authService
      .changePassword(this.form.getRawValue())
      .pipe(finalize(() => this.saving.set(false)))
      .subscribe({
        next: () => {
          this.toast.success(this.i18n.t('password.title'), this.i18n.t('password.update'));
          this.closed.emit();
        },
        error: (err: unknown) => {
          this.errorMessage.set(err instanceof ApiProblemError ? err.detail : 'Failed to update password.');
        }
      });
  }
}

